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

      PDFPageInfo.OnNeedData += PDFPageInfo_OnNeedData;
   }

   private async void PDFPageInfo_OnNeedData(object sender)
   {
      if (sender is not PDFPageInfo p)
         return;

      p.SetValues(await UpdatePageInfo(p, ""));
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

      // Use visual children API to avoid obsolete ScrollView.Children
      var visualChildren = (scrollView.Content as IVisualTreeElement)?.GetVisualChildren();
      if (visualChildren == null)
         return;

      for (int i = 0; i < visualChildren.Count; i++)
      {
         if (visualChildren[i] is VisualElement child)
         {
            // Get the absolute position of the child
            var location = child.GetBoundingBox();

            // If the bottom of the item is below the scroll offset,
            // it means this is the first visible item.
            if (location.Bottom >= scrollY)
            {
               CurrentPageNumber = i + 1;
               break;
            }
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
