using System.Reflection;
using System.Xml.Linq;

namespace ZPF.PDFViewer.DataSources;

/// <summary>
/// Represents a source for PDF files that are embedded as resources within the application.
/// </summary>
/// <remarks>Use this class to access PDF documents that are packaged as embedded resources. It provides methods
/// to retrieve the file path of the embedded PDF, handling extraction and temporary storage as needed. The class also
/// exposes the last error encountered during operations for diagnostic purposes.</remarks>
public class AssetPdfSource : IPdfSource
{
   string _resourceName;

   /// <summary>Creates a source without a selected resource name.</summary>
   public AssetPdfSource()
   {
      _resourceName = string.Empty;
   }


   /// <summary>Creates a source for the named embedded PDF resource.</summary>
   /// <param name="resourceName">The resource name or suffix used to locate the PDF.</param>
   public AssetPdfSource(string resourceName)
   {
      _resourceName = resourceName;
   }


   /// <summary>Gets the last resource-loading error, or an empty string when no error occurred.</summary>
   public string LastMessage { get; private set; } = "";


   /// <summary>Extracts the embedded PDF resource to a temporary file.</summary>
   /// <returns>The temporary file path, or an empty string when extraction fails.</returns>
   public Task<string> GetFilePathAsync() => GetFilePathAsync(CancellationToken.None);

   private async Task<string> GetFilePathAsync(CancellationToken cancellationToken)
   {
      LastMessage = "";
      string? tempFile = null;
      try
      {
#if ANDROID
         // Get the assembly that contains the embedded resource 
         // Assembly assembly = Assembly.GetEntryAssembly(); - Works for Windows App
         Assembly assembly = AppDomain.CurrentDomain.GetAssemblies()
                         .SelectMany(s => s.DefinedTypes
                         .Where(t => t.Name == "App"
                                     && t.BaseType == typeof(Microsoft.Maui.Controls.Application)
                             )
                         ).FirstOrDefault()?.Assembly
                         ?? throw new Exception("Unable to find the Maui App type. This is required to load embedded resources.");

#else
          var assembly = Assembly.GetEntryAssembly()
             ?? throw new InvalidOperationException("Unable to find the entry assembly for embedded resources.");
#endif

          string resourcePath = assembly
              .GetManifestResourceNames()
             .Single(str => str.EndsWith(_resourceName));

         cancellationToken.ThrowIfCancellationRequested();
         using Stream stream = assembly.GetManifestResourceStream(resourcePath)
            ?? throw new InvalidOperationException($"Embedded PDF resource '{resourcePath}' was not found.");
         tempFile = PdfTempFileHelper.CreateTempPdfFilePath();
         await using (var output = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
         {
            await stream.CopyToAsync(output, cancellationToken);
         }
         return tempFile;
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         PdfTempFileHelper.TryDeleteFile(tempFile);
         throw;
      }
      catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
      {
         var cleanupError = PdfTempFileHelper.TryDeleteFile(tempFile);
         LastMessage = cleanupError == null ? ex.Message : $"{ex.Message} Temporary file cleanup failed: {cleanupError}";
         return "";
      }
   }


   /// <summary>Selects and extracts an embedded PDF resource.</summary>
   /// <param name="resourcePath">The embedded resource name or suffix.</param>
   /// <returns>The temporary PDF file path, or an empty string when extraction fails.</returns>
   public Task<string> LoadPDF(string resourcePath) => LoadPDF(resourcePath, CancellationToken.None);

   internal Task<string> LoadPDF(string resourcePath, CancellationToken cancellationToken)
   {
      _resourceName = resourcePath;
      return GetFilePathAsync(cancellationToken);
   }
}
