namespace ZPF.PDFViewer.Events;

/// <summary>Provides the page number associated with a page-changed notification.</summary>
public class PageChangedEventArgs
{
    /// <summary>Creates page-changed event data.</summary>
    /// <param name="currentPage">The new current page number.</param>
    public PageChangedEventArgs(int currentPage)
    {
        CurrentPage = currentPage;
    }

    /// <summary>Gets the new current page number.</summary>
    public int CurrentPage { get; }
}
