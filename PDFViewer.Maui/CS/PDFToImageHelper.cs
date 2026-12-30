
using System.Diagnostics;

namespace ZPF.PDFViewer.Maui;

/// <summary>Provides helper methods for converting PDF pages to image files or image sources.</summary>
public static class PDFToImageHelper
{
   /// <summary>
   /// Saves the first page of a PDF document as a PNG file at the specified location.
   /// </summary>
   /// <remarks>Call on the UI thread because this helper creates a MAUI control. Native rendering may run synchronously.</remarks>
   /// <param name="pdfPath">The file path of the PDF document from which the first page will be extracted.</param>
   /// <param name="outputImagePath">The file path where the image of the first page will be saved.</param>
   /// <returns>A task that represents the asynchronous save operation.</returns>
   public static async System.Threading.Tasks.Task SaveFirstPageAsImageAsync(string pdfPath, string outputImagePath)
   {
      await SavePageAsImageAsync(pdfPath, outputImagePath);
   }

   /// <summary>
   /// Saves a specified page of a PDF document as a PNG file.
   /// </summary>
   /// <remarks>Call on the UI thread because this helper creates a MAUI control. Native rendering may run synchronously.
   /// The input must be loadable without a password. Use a valid writable output path and a zero-based page index.
   /// Error reporting varies by platform; verify the output file rather than assuming task completion proves success.</remarks>
   /// <param name="pdfPath">The file path of the PDF document to process. This path must refer to an existing and accessible PDF file.</param>
   /// <param name="outputImagePath">The destination path for PNG data, regardless of its filename extension.</param>
   /// <param name="pageNumber">The zero-based index of the page to save as an image. Defaults to 0, which represents the first page.</param>
   /// <returns>A task that represents the asynchronous operation of saving the specified PDF page as an image.</returns>
   public static async System.Threading.Tasks.Task SavePageAsImageAsync(string pdfPath, string outputImagePath, uint pageNumber = 0)
   {
      Debug.WriteLine($"PDFToImageHelper.SavePageAsImageAsync {pageNumber} {pdfPath} {outputImagePath}");

      var PDFViewer = new PDFViewer();

      await PDFViewer.LoadPDF(pdfPath, false);
      await PDFViewer.SavePageAsImageAsync(outputImagePath, pageNumber);
      PDFViewer.UnloadPDF();
   }


   /// <summary>Experimentally renders the first page of a local PDF as an image source.</summary>
   /// <remarks>Call on the UI thread. The PDF must be loadable without a password.</remarks>
   /// <param name="pdfPath">The local PDF file to open.</param>
   /// <returns>The rendered first-page image source.</returns>
   public static async System.Threading.Tasks.Task<ImageSource> GetFirstPageAsImageSourceAsync(string pdfPath)
   {
      return await GetPageAsImageSourceAsync(pdfPath, 1);
   }


   /// <summary>Experimentally renders a page of a local PDF as an image source.</summary>
   /// <remarks>Call on the UI thread. Unlike file-export methods, this method uses one-based page numbers.</remarks>
   /// <param name="pdfPath">The local PDF file to open without a password.</param>
   /// <param name="pageNumber">The one-based page number; defaults to the first page.</param>
   /// <returns>The rendered page image source.</returns>
   public static async System.Threading.Tasks.Task<ImageSource> GetPageAsImageSourceAsync(string pdfPath, int pageNumber = 1)
   {
      Debug.WriteLine($"PDFToImageHelper.GetPageAsImageSourceAsync {pdfPath} {pageNumber}");

      var PDFViewer = new PDFViewer();

      await PDFViewer.LoadPDF(pdfPath, false);
      var imageSource = await PDFViewer.RenderPageToImageSource(pageNumber);
      PDFViewer.UnloadPDF();

      return imageSource;
   }
}
