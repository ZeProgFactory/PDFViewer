using Microsoft.Maui.Graphics;

namespace ZPF.PDFViewer.Maui;

public partial class PDFViewer
{
   private sealed record SearchFragment(int PageNumber, double ImageWidth, double ImageHeight, IReadOnlyList<Rect> Bounds);
   private sealed record SearchMatch(SearchFragment First, IReadOnlyList<SearchFragment> Fragments);

   private static Rect GetImageRect(double width, double height, double imageWidth, double imageHeight)
   {
      if (width <= 0 || height <= 0 || imageWidth <= 0 || imageHeight <= 0)
         return Rect.Zero;

      var scale = Math.Min(width / imageWidth, height / imageHeight);
      var fittedWidth = imageWidth * scale;
      var fittedHeight = imageHeight * scale;
      return new Rect((width - fittedWidth) / 2, (height - fittedHeight) / 2, fittedWidth, fittedHeight);
   }

   private sealed class SearchOverlay(double imageWidth, double imageHeight, IReadOnlyList<(Rect Bounds, bool Current)> bounds) : IDrawable
   {
      public void Draw(ICanvas canvas, RectF dirtyRect)
      {
         var image = GetImageRect(dirtyRect.Width, dirtyRect.Height, imageWidth, imageHeight);
         if (image.Width <= 0 || image.Height <= 0)
            return;

         var scale = image.Width / imageWidth;
         foreach (var (rect, current) in bounds)
         {
            canvas.FillColor = current ? Color.FromRgba(255, 128, 0, 110) : Color.FromRgba(255, 230, 0, 100);
            canvas.FillRectangle((float)(dirtyRect.X + image.X + rect.X * scale),
               (float)(dirtyRect.Y + image.Y + rect.Y * scale),
               (float)(rect.Width * scale), (float)(rect.Height * scale));
         }
      }
   }

   private string? _searchSourcePath;
   private string _searchSourcePassword = "";
   private CancellationTokenSource? _searchCancellation;
   private readonly SemaphoreSlim _searchGate = new(1, 1);
   private int _searchVersion;
   private List<SearchMatch> _searchMatches = new();
   private int _searchIndex = -1;

   // Lifecycle hooks: clear before releasing a document, set only after a successful current load.
   private void ResetSearch()
   {
      CancelSearch();
      _searchSourcePath = null;
      _searchSourcePassword = "";
      if (searchEntry != null)
         searchEntry.Text = "";
      if (searchStatus != null)
         searchStatus.Text = "";
   }

   private void SetSearchSource(string? path, string? password)
   {
      ResetSearch();
      _searchSourcePath = path;
      _searchSourcePassword = password ?? "";
   }

   private void CancelSearch()
   {
      _searchVersion++;
      _searchCancellation?.Cancel();
      _searchCancellation = null;
      _searchMatches.Clear();
      _searchIndex = -1;
      foreach (var page in Pages)
         page.SearchHighlights = null;
   }

   private void SearchTextChanged(object? sender, TextChangedEventArgs e)
   {
      CancelSearch();
      if (searchStatus != null)
         searchStatus.Text = "";
   }

   private void ClearSearch(object? sender, EventArgs e)
   {
      CancelSearch();
      searchEntry.Text = "";
      searchStatus.Text = "";
   }

   private async void SearchRequested(object? sender, EventArgs e)
   {
      CancelSearch();
      var query = searchEntry.Text;
      if (string.IsNullOrWhiteSpace(query))
      {
         searchStatus.Text = "Enter text to search.";
         return;
      }
      if (string.IsNullOrEmpty(_searchSourcePath))
      {
         searchStatus.Text = "No searchable document is loaded.";
         return;
      }

      var unavailable = SearchUnavailableReason();
      if (unavailable != null)
      {
         searchStatus.Text = unavailable;
         return;
      }

      var path = _searchSourcePath;
      var password = _searchSourcePassword;
      var version = _searchVersion;
      var generation = _documentGeneration;
      using var cancellation = new CancellationTokenSource();
      _searchCancellation = cancellation;
      searchStatus.Text = "Searching…";
      var entered = false;
      string? searchCopy = null;
      try
      {
         await _searchGate.WaitAsync(cancellation.Token);
         entered = true;
         cancellation.Token.ThrowIfCancellationRequested();
         if (version != _searchVersion || generation != _documentGeneration)
            return;

         var folder = Path.Combine(FileSystem.CacheDirectory, "PDFViewerSearch");
         Directory.CreateDirectory(folder);
         var copyPath = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".pdf");
         await using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true))
         await using (var destination = new FileStream(copyPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
         {
            searchCopy = copyPath;
            await source.CopyToAsync(destination, cancellation.Token);
         }

         var matches = await Task.Run(() => SearchDocument(copyPath, password, query, cancellation.Token), cancellation.Token);
         if (cancellation.IsCancellationRequested || version != _searchVersion || generation != _documentGeneration)
            return;

         _searchMatches = matches;
         if (matches.Count == 0)
         {
            searchStatus.Text = "No matches. Image-only PDFs require OCR.";
            return;
         }
         _searchIndex = 0;
         await ShowSearchMatch();
      }
      catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
      {
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine(ex);
         if (version == _searchVersion && generation == _documentGeneration)
            searchStatus.Text = $"Search failed: {ex.Message}";
      }
      finally
      {
         if (searchCopy != null)
         {
            try
            {
               File.Delete(searchCopy);
            }
            catch (Exception ex)
            {
               System.Diagnostics.Debug.WriteLine($"Could not delete the search copy: {ex}");
               if (version == _searchVersion && generation == _documentGeneration)
                  searchStatus.Text += $" Could not delete the search copy: {ex.Message}";
            }
         }
         if (entered)
            _searchGate.Release();
         if (ReferenceEquals(_searchCancellation, cancellation))
            _searchCancellation = null;
      }
   }

   private async void PreviousSearchMatch(object? sender, EventArgs e)
   {
      if (_searchMatches.Count == 0)
         return;
      _searchIndex = (_searchIndex + _searchMatches.Count - 1) % _searchMatches.Count;
      await ShowSearchMatch();
   }

   private async void NextSearchMatch(object? sender, EventArgs e)
   {
      if (_searchMatches.Count == 0)
         return;
      _searchIndex = (_searchIndex + 1) % _searchMatches.Count;
      await ShowSearchMatch();
   }

   private async Task ShowSearchMatch()
   {
      var selected = _searchMatches[_searchIndex].First;
      searchStatus.Text = $"{_searchIndex + 1} / {_searchMatches.Count}";
      var fragmentsByPage = _searchMatches.SelectMany((match, index) => match.Fragments.Select(fragment => (fragment, index)))
         .ToLookup(item => item.fragment.PageNumber);
      foreach (var page in Pages)
      {
         var matching = fragmentsByPage[page.PageNumber].ToList();
         page.SearchHighlights = matching.Count == 0 ? null : new SearchOverlay(matching[0].fragment.ImageWidth,
            matching[0].fragment.ImageHeight, matching.SelectMany(item => item.fragment.Bounds.Select(b => (b, item.index == _searchIndex))).ToList());
      }
      var version = _searchVersion;
      var selectedIndex = _searchIndex;
      var index = selected.PageNumber - 1;
      if (index < 0 || index >= stack.Children.Count || index >= Pages.Count)
         return;
      var view = (View)stack.Children[index];
      CurrentPageNumber = selected.PageNumber;
      for (var attempts = 0; view.Height <= 0 && attempts < 100; attempts++)
      {
         await Task.Delay(50);
         if (version != _searchVersion || selectedIndex != _searchIndex)
            return;
      }
      if (view.Height <= 0 || selected.Bounds.Count == 0)
         return;
      var pageInfo = Pages[index];
      if (!pageInfo.HasImage)
      {
         await scrollView.ScrollToAsync(Math.Max(0, view.X), Math.Max(0, view.Y), false);
         for (var attempts = 0; !pageInfo.HasImage && attempts < 40; attempts++)
         {
            await Task.Delay(50);
            if (version != _searchVersion || selectedIndex != _searchIndex)
               return;
         }
         await Task.Delay(50);
         if (version != _searchVersion || selectedIndex != _searchIndex || !pageInfo.HasImage)
            return;
      }
      var image = GetImageRect(pageInfo.WidthRequest, pageInfo.HeightRequest, selected.ImageWidth, selected.ImageHeight);
      if (image.Width <= 0 || image.Height <= 0)
         return;

      var scale = image.Width / selected.ImageWidth;
      var rect = selected.Bounds[0];
      var dx = image.X + (rect.X + rect.Width / 2) * scale - pageInfo.WidthRequest / 2;
      var dy = image.Y + (rect.Y + rect.Height / 2) * scale - pageInfo.HeightRequest / 2;
      var radians = pageInfo.DisplayRotation * Math.PI / 180;
      var x = view.X + view.Width / 2 + dx * Math.Cos(radians) - dy * Math.Sin(radians);
      var y = view.Y + view.Height / 2 + dx * Math.Sin(radians) + dy * Math.Cos(radians);
      await scrollView.ScrollToAsync(Math.Max(0, x - scrollView.Width / 2), Math.Max(0, y - scrollView.Height / 2), false);
   }

   private static string? SearchUnavailableReason()
   {
#if WINDOWS
      return "Text search is not supported on Windows.";
#elif ANDROID
      return OperatingSystem.IsAndroidVersionAtLeast(35) ? null : "Text search requires Android 15 (API 35) or later.";
#else
      return null;
#endif
   }

   private static List<SearchMatch> SearchDocument(string path, string password, string query, CancellationToken token)
   {
      token.ThrowIfCancellationRequested();
#if ANDROID
      if (!OperatingSystem.IsAndroidVersionAtLeast(35))
         throw new PlatformNotSupportedException();
      using var file = new Java.IO.File(path);
      using var descriptor = Android.OS.ParcelFileDescriptor.Open(file, Android.OS.ParcelFileMode.ReadOnly)
         ?? throw new InvalidOperationException("Could not open the PDF for search.");
      Android.Graphics.Pdf.PdfRenderer renderer;
      try
      {
         if (string.IsNullOrEmpty(password))
         {
            renderer = new Android.Graphics.Pdf.PdfRenderer(descriptor);
         }
         else
         {
            using var builder = new Android.Graphics.Pdf.LoadParams.Builder();
            using var parameters = builder.SetPassword(password).Build();
            renderer = new Android.Graphics.Pdf.PdfRenderer(descriptor, parameters);
         }
      }
      catch
      {
         try
         {
            descriptor.Close();
         }
         catch (Exception ex)
         {
            System.Diagnostics.Debug.WriteLine($"Could not close the search descriptor: {ex}");
         }
         throw;
      }

      // A successfully constructed PdfRenderer owns the descriptor and closes it.
      using (renderer)
      {
         try
         {
            var results = new List<SearchMatch>();
            for (int i = 0; i < renderer.PageCount; i++)
            {
               token.ThrowIfCancellationRequested();
               using var page = renderer.OpenPage(i);
               try
               {
                  foreach (var match in page.SearchText(query))
                  {
                     token.ThrowIfCancellationRequested();
                     var bounds = match.Bounds.Select(r => new Rect(r.Left, r.Top, r.Width(), r.Height())).ToList();
                     var fragment = new SearchFragment(i + 1, page.Width, page.Height, bounds);
                     results.Add(new SearchMatch(fragment, new[] { fragment }));
                  }
               }
               finally
               {
                  page.Close();
               }
            }
            return results;
         }
         finally
         {
            renderer.Close();
         }
      }
#elif IOS || MACCATALYST
      using var url = Foundation.NSUrl.FromFilename(path);
      using var document = new PdfKit.PdfDocument(url);
      if (document.IsLocked && (string.IsNullOrEmpty(password) || !document.Unlock(password)))
         throw new InvalidOperationException("Could not unlock the PDF for search.");
      token.ThrowIfCancellationRequested();
      var results = new List<SearchMatch>();
      foreach (var selection in document.Find(query, Foundation.NSStringCompareOptions.CaseInsensitiveSearch))
      {
         token.ThrowIfCancellationRequested();
         var pages = selection.Pages;
         if (pages == null || pages.Length == 0)
            continue;
         var lines = selection.SelectionsByLine();
         var fragments = new List<SearchFragment>();
         foreach (var page in pages)
         {
            var pageBounds = page.GetBoundsForBox(PdfKit.PdfDisplayBox.Media);
            var imageWidth = Math.Ceiling(pageBounds.Width * 2);
            var imageHeight = Math.Ceiling(pageBounds.Height * 2);
            if (imageWidth <= 0 || imageHeight <= 0)
               continue;

            // Match RenderPageToImageSource's context, including PDFKit's page rotation and box origin.
            using var colorSpace = CoreGraphics.CGColorSpace.CreateDeviceRGB();
            using var context = new CoreGraphics.CGBitmapContext(IntPtr.Zero, 1, 1, 8, 4, colorSpace,
               CoreGraphics.CGImageAlphaInfo.PremultipliedLast);
            context.TranslateCTM(0, (nfloat)imageHeight);
            context.ScaleCTM(1, -1);
            context.ScaleCTM(2, 2);
            page.TransformContext(context, PdfKit.PdfDisplayBox.Media);
            var transform = context.GetCTM();
            var bounds = new List<Rect>();
            foreach (var line in lines)
            {
               var selectionBounds = line.GetBoundsForPage(page);
               if (selectionBounds.Width <= 0 || selectionBounds.Height <= 0)
                  continue;
               var transformed = transform.TransformRect(selectionBounds);
               bounds.Add(new Rect(transformed.X, transformed.Y, transformed.Width, transformed.Height));
            }
            if (bounds.Count > 0)
               fragments.Add(new SearchFragment((int)document.GetPageIndex(page) + 1, imageWidth, imageHeight, bounds));
         }
         if (fragments.Count > 0)
            results.Add(new SearchMatch(fragments[0], fragments));
      }
      return results;
#else
      throw new PlatformNotSupportedException("Text search is not supported on this platform.");
#endif
   }
}
