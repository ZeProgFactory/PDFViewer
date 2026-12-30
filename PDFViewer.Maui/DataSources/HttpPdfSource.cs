namespace ZPF.PDFViewer.DataSources;

/// <summary>
/// Provides a PDF source that retrieves PDF files asynchronously from a specified HTTP URL.
/// </summary>
/// <remarks>This class implements the IPdfSource interface and enables downloading PDF files from the internet.
/// It exposes the LastMessage property to allow callers to inspect error details after a failed retrieval attempt. Use
/// LoadPDF to initiate a download from a given URL, or instantiate with a URL and call GetFilePathAsync to retrieve the
/// file path of the downloaded PDF. The class is not thread-safe; concurrent calls may overwrite LastMessage or the
/// internal URL.</remarks>
public class HttpPdfSource : IPdfSource
{
   string _url;


   /// <summary>Creates a source without a selected URL.</summary>
   public HttpPdfSource()
   {
      _url = string.Empty;
   }


   /// <summary>Creates a source for a PDF available at the specified URL.</summary>
   /// <param name="url">The absolute URL of the PDF.</param>
   public HttpPdfSource(string url)
   {
      _url = url;
   }


   /// <summary>Gets the last download error, or an empty string when no error occurred.</summary>
   public string LastMessage { get; private set; } = "";


   /// <summary>Downloads the configured PDF to a temporary file.</summary>
   /// <returns>The temporary file path.</returns>
   public Task<string> GetFilePathAsync() => GetFilePathAsync(CancellationToken.None);

   private async Task<string> GetFilePathAsync(CancellationToken cancellationToken)
   {
      LastMessage = "";
      var tempFile = PdfTempFileHelper.CreateTempPdfFilePath();

      try
      {
         using HttpClient client = new HttpClient();
         client.Timeout = TimeSpan.FromSeconds(15);

         // Add a browser-like User-Agent
         client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) " + "AppleWebKit/537.36 (KHTML, like Gecko) " + "Chrome/120.0.0.0 Safari/537.36");

         using HttpResponseMessage response = await client.GetAsync(_url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
         response.EnsureSuccessStatusCode();
         await using FileStream fs = new FileStream(tempFile, FileMode.Create);
         await response.Content.CopyToAsync(fs, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         PdfTempFileHelper.TryDeleteFile(tempFile);
         throw;
      }
      catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or TaskCanceledException)
      {
         var cleanupError = PdfTempFileHelper.TryDeleteFile(tempFile);
         LastMessage = cleanupError == null ? ex.Message : $"{ex.Message} Temporary file cleanup failed: {cleanupError}";
         System.Diagnostics.Debug.WriteLine(ex);
         return "";
      }

      System.Diagnostics.Debug.WriteLine($"LoadPDF HttpPdfSource {tempFile}");

      return tempFile;
   }


   /// <summary>Selects a PDF URL and downloads its contents.</summary>
   /// <param name="url">The absolute URL of the PDF.</param>
   /// <returns>The temporary file path.</returns>
   public Task<string> LoadPDF(string url ) => LoadPDF(url, CancellationToken.None);

   internal Task<string> LoadPDF(string url, CancellationToken cancellationToken)
   {
      _url = url;
      return GetFilePathAsync(cancellationToken);
   }
}
