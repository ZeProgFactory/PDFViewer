namespace ZPF.PDFViewer.DataSources;


/// <summary>Defines a source that supplies a local file path for a PDF document.</summary>
public interface IPdfSource
{
   /// <summary>Gets the last source-loading error, or an empty string when no error occurred.</summary>
   string LastMessage { get; }

   /// <summary>Gets or creates the local file path for the configured PDF.</summary>
   /// <returns>The local PDF file path, or an empty string on failure.</returns>
   Task<string> GetFilePathAsync();

   /// <summary>Loads a PDF from a source-specific location.</summary>
   /// <param name="url">The source-specific location or identifier.</param>
   /// <returns>The local PDF file path, or an empty string on failure.</returns>
   Task<string> LoadPDF(string url);
}

