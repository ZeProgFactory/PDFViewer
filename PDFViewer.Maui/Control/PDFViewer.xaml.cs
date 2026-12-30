using ZPF.PDFViewer.DataSources;

namespace ZPF.PDFViewer.Maui;

/// <summary>A cross-platform control for viewing PDF documents.</summary>
public partial class PDFViewer : ContentView
{
   /// <summary>Creates a PDF viewer and initializes its page-loading behavior.</summary>
   public PDFViewer()
   {
      BindingContext = this;

      InitializeComponent();

      zoomStack.IsVisible = false;
      navStack.IsVisible = false;

      lbZoom.Text = "";
   }

   private readonly HashSet<PDFPageInfo> _pagesBeingRendered = new();
   private int _documentGeneration;

   private async void PDFPageInfo_OnNeedData(PDFPageInfo page)
   {
      if (!_pagesBeingRendered.Add(page))
         return;

      var generation = _documentGeneration;
      try
      {
         var renderRequest = new PDFPageInfo { PageNumber = page.PageNumber };
         var result = await UpdatePageInfo(renderRequest, "");
         if (generation == _documentGeneration && result != null)
         {
            page.ApplyRenderedData(result);
            UpdatePageScale(page);
         }
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine(ex);
         if (generation == _documentGeneration)
            LastMessage = $"Could not render page {page.PageNumber}: {ex.Message}";
      }
      finally
      {
         _pagesBeingRendered.Remove(page);
      }
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /// <summary>Occurs when a page in the document is clicked.</summary>
   public event EventHandler<SelectedItemChangedEventArgs>? ClickOnPage;
   /// <summary>Occurs when a page in the document is double-clicked.</summary>
   public event EventHandler<SelectedItemChangedEventArgs>? DoubleClickOnPage;
   //public event EventHandler<SelectedItemChangedEventArgs> RightClickOnPage;

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   private void scrollView_Scrolled(object? sender, ScrolledEventArgs e)
   {
      double scrollY = e.ScrollY;

      for (int i = 0; i < stack.Children.Count; i++)
      {
         if (stack.Children[i] is VisualElement child && child.Y + child.Height > scrollY)
         {
            CurrentPageNumber = i + 1;
            break;
         }
      }
   }

   private async void btnFirst_Clicked(object? sender, EventArgs e)
   {
      await ScrollToFirstAsync();
   }

   private async void btnLast_Clicked(object? sender, EventArgs e)
   {
      await ScrollToLastAsync();
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   private void Entry_TextChanged(object? sender, TextChangedEventArgs e)
   {
      if (sender is not Entry entry)
         return;

      if (!string.IsNullOrEmpty(e.NewTextValue))
      {
         bool isWholeNumber = int.TryParse(e.NewTextValue, out int value) && value > 0;
         if (!isWholeNumber)
         {
            entry.Text = e.OldTextValue;
         }
      }
      else
      {
         entry.Text = null;
      }
   }

   private async void Entry_Completed(object? sender, EventArgs e)
   {
      if (sender is Entry entry && uint.TryParse(entry.Text, out var pageNumber) && pageNumber > 0)
      {
         await ScrollToAsync(pageNumber);
      }
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -
}
