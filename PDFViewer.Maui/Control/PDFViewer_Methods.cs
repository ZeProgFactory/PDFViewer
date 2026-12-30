using ZPF.PDFViewer.DataSources;

namespace ZPF.PDFViewer.Maui;

public partial class PDFViewer
{
   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 

   /// <summary>Loads a PDF from a file path.</summary>
   /// <param name="filename">The path of the PDF file to load.</param>
   /// <param name="genPages">Whether to generate page views after loading.</param>
   /// <returns><see langword="true"/> when the PDF is loaded successfully.</returns>
   public async Task<bool> LoadPDF(string filename, bool genPages = true)
   {
      return await LoadPDF(filename, "", genPages);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 

   /// <summary>Loads a password-protected or unprotected PDF from a file path.</summary>
   /// <param name="filename">The path of the PDF file to load.</param>
   /// <param name="password">The password used to unlock the PDF, if required.</param>
   /// <param name="genPages">Whether to generate page views after loading.</param>
   /// <returns><see langword="true"/> when the PDF is loaded successfully.</returns>
   public async Task<bool> LoadPDF(string filename, string password, bool genPages = true)
   {
      return await LoadPDF(new FilePdfSource(), filename, password, genPages);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 

   private readonly SemaphoreSlim _loadGate = new(1, 1);
   private CancellationTokenSource? _loadCancellation;
   private string? _ownedPdfFile;

   /// <summary>Loads a PDF from the specified source.</summary>
   /// <remarks>Call on the UI thread. Page images are requested by bindings; successful completion does not mean
   /// the first image has been displayed. A new load replaces the previous document and resets text search.</remarks>
   /// <param name="pdfSource">The source used to retrieve the PDF file.</param>
   /// <param name="url">The source-specific location or identifier of the PDF.</param>
   /// <param name="password">The password used to unlock the PDF, if required.</param>
   /// <param name="genPages">Whether to generate page views after loading; false opens the document without views.</param>
   /// <returns>True when the document is loaded; false on failure, cancellation, or a superseding load.</returns>
   public async Task<bool> LoadPDF(IPdfSource pdfSource, string url, string password = "", bool genPages = true)
   {
      ArgumentNullException.ThrowIfNull(pdfSource);
      UnloadPDF();
      var generation = _documentGeneration;
      var cancellation = new CancellationTokenSource();
      _loadCancellation = cancellation;
      var token = cancellation.Token;
      string? ownedFile = null;
      bool entered = false;
      bool openingNative = false;
      IsBusy = true;
      LastMessage = "";

      try
      {
         await _loadGate.WaitAsync(token);
         entered = true;
         token.ThrowIfCancellationRequested();
         LastMessage = "";

         var path = pdfSource switch
         {
            HttpPdfSource http when pdfSource.GetType() == typeof(HttpPdfSource) => await http.LoadPDF(url, token),
            AssetPdfSource asset when pdfSource.GetType() == typeof(AssetPdfSource) => await asset.LoadPDF(url, token),
            _ => await pdfSource.LoadPDF(url)
         };
         if (pdfSource.GetType() == typeof(HttpPdfSource) || pdfSource.GetType() == typeof(AssetPdfSource))
            ownedFile = path;

         token.ThrowIfCancellationRequested();
         if (generation != _documentGeneration)
            return false;
         if (!string.IsNullOrEmpty(pdfSource.LastMessage))
         {
            LastMessage = pdfSource.LastMessage;
            return false;
         }
         if (!File.Exists(path))
         {
            LastMessage = "File not found: " + path;
            return false;
         }

         openingNative = true;
         var infos = await NewPDFInfos(path, url, password);
         if (token.IsCancellationRequested || generation != _documentGeneration)
         {
            CloseNativeDocument();
            token.ThrowIfCancellationRequested();
            return false;
         }
         if (string.IsNullOrEmpty(infos.FileName))
         {
            CloseNativeDocument();
            if (string.IsNullOrEmpty(LastMessage))
               LastMessage = "Could not open the PDF document.";
            return false;
         }

         _PDFInfos = infos;
         _ownedPdfFile = ownedFile;
         ownedFile = null;
         if (genPages)
         {
            GeneratePages(infos.PageCount);
            await DoZoom(_Scale);
         }
         SetSearchSource(path, password);
         return true;
      }
      catch (OperationCanceledException) when (token.IsCancellationRequested)
      {
         if (openingNative)
            CloseNativeDocument();
         return false;
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine(ex);
         if (generation == _documentGeneration)
         {
            ClearPages();
            CloseNativeDocument();
            ReleaseOwnedFile();
            LastMessage = $"Could not load the PDF: {ex.Message}";
         }
         else if (openingNative)
         {
            CloseNativeDocument();
         }
         return false;
      }
      finally
      {
         DeleteOwnedFile(ownedFile, generation == _documentGeneration);
         if (entered)
            _loadGate.Release();
         if (ReferenceEquals(_loadCancellation, cancellation))
         {
            _loadCancellation = null;
            IsBusy = false;
         }
         cancellation.Dispose();
      }
   }

   private void CancelPendingLoad()
   {
      _loadCancellation?.Cancel();
      _loadCancellation = null;
      IsBusy = false;
   }

   private void ReleaseOwnedFile()
   {
      var path = _ownedPdfFile;
      _ownedPdfFile = null;
      DeleteOwnedFile(path);
   }

   private void DeleteOwnedFile(string? path, bool reportError = true)
   {
      if (string.IsNullOrEmpty(path))
         return;
      try
      {
         File.Delete(path);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         System.Diagnostics.Debug.WriteLine(ex);
         if (reportError)
            LastMessage = $"Could not delete the temporary PDF: {ex.Message}";
      }
   }

   void GeneratePages(int numberOfPages)
   {
      Pages.Clear();

      for (var i = 0; i < numberOfPages; i++)
      {
         var p = new PDFPageInfo() { PageNumber = i + 1 };
         p.NeedData += PDFPageInfo_OnNeedData;
         p.DisplayRotation = PageRotation;
         Pages.Add(p);

         // Retrieve DataTemplate from StaticResource
         if (Resources.TryGetValue("PDFTemplate", out var templateObj) && templateObj is DataTemplate PDFTemplate)
         {
            View view = (View)PDFTemplate.CreateContent();
            view.BindingContext = p;
            stack.Children.Add(view);

            var singleTap = new TapGestureRecognizer { NumberOfTapsRequired = 1 };
            singleTap.Tapped += (s, e) =>
            {
               if (s is BindableObject bindable && bindable.BindingContext is { } item)
               {
                  ClickOnPage?.Invoke(view, new SelectedItemChangedEventArgs(item, -1));
               }
            };

            var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
            doubleTap.Tapped += (s, e) =>
            {
               if (s is BindableObject bindable && bindable.BindingContext is { } item)
               {
                  DoubleClickOnPage?.Invoke(view, new SelectedItemChangedEventArgs(item, -1));
               }
            };

            view.GestureRecognizers.Add(singleTap);
            view.GestureRecognizers.Add(doubleTap);
         }
      }

      CurrentPageNumber = 1;

      OnPropertyChanged("Pages");
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 

   /// <summary>
   /// Asynchronously saves the first page of the document as an image file at the specified path.
   /// </summary>
   /// <remarks>Use this method to capture and export the first page of the document as an image. Ensure that
   /// the output path has the appropriate permissions and file extension for the desired image format.</remarks>
   /// <param name="outputImagePath">The file path where the image of the first page will be saved. The path must be valid and writable, and should
   /// include a supported image file extension.</param>
   /// <returns>A task that represents the asynchronous save operation.</returns>
   public async System.Threading.Tasks.Task SaveFirstPageAsImageAsync(string outputImagePath)
   {
      await SavePageAsImageAsync(outputImagePath, 0);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 

   /// <summary>
   /// Removes all page views, clears search results, and invalidates pending page renders.
   /// </summary>
   /// <remarks>The loaded document remains open until it is unloaded or replaced.</remarks>
   public void ClearPages()
   {
      _documentGeneration++;
      ResetSearch();
      foreach (var page in Pages)
         page.NeedData -= PDFPageInfo_OnNeedData;

      stack.Children.Clear();
      Pages.Clear();
      OnPropertyChanged("Pages");
      CurrentPageNumber = 0;
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /// <summary>
   /// Scrolls to first page
   /// </summary>
   /// <returns></returns>
   public async Task ScrollToFirstAsync()
   {
      await scrollView.ScrollToAsync(0, 0, true);
   }

   /// <summary>
   /// Scrolls to 'pageNumber'
   /// </summary>
   /// <returns></returns>
   public async Task ScrollToAsync(uint pageNumber)
   {
      if (pageNumber == 0)
      {
         await ScrollToFirstAsync();
         return;
      }

      int index = (int)pageNumber - 1;

      if (index >= stack.Children.Count)
      {
         await ScrollToLastAsync();
         return;
      }

      View view = (View)stack.Children[index];

      // The page views are added and measured asynchronously. When this is called right after
      // LoadPDF (e.g. restoring the last read page at startup) the target page is not laid out yet:
      // its Y is still 0 and ScrollToAsync would simply scroll back to the top.
      await WaitForLayoutAsync(view, index > 0);

      await scrollView.ScrollToAsync(view, ScrollToPosition.Start, true);
   }

   /// <summary>
   /// Waits until <paramref name="view"/> has been measured/arranged, or until the timeout elapses.
   /// </summary>
   private static async Task WaitForLayoutAsync(View view, bool requiresOffset, int timeoutMilliseconds = 5000)
   {
      var startedAt = Environment.TickCount64;

      while (Environment.TickCount64 - startedAt < timeoutMilliseconds)
      {
         if (view.Height > 0 && (!requiresOffset || view.Y > 0))
         {
            // give the layout pass a chance to settle before scrolling
            await Task.Delay(50);
            return;
         }

         await Task.Delay(50);
      }
   }

   /// <summary>
   /// Scrolls to last page
   /// </summary>
   /// <returns></returns>
   public async Task ScrollToLastAsync()
   {
      await scrollView.ScrollToAsync(0, scrollView.ContentSize.Height, true);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - 
}
