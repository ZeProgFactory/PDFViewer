using System;

namespace ZPF.PDFViewer.DataSources;

/// <summary>
/// Represents a PDF source that provides access to PDF files via a specified file path.
/// </summary>
/// <remarks>Use this class to retrieve the file path of a PDF document asynchronously and to load PDF files from
/// disk. If the specified file path does not exist, the LastMessage property will contain an error message indicating the
/// issue. This class is suitable for scenarios where PDF files are accessed from the local file system.</remarks>
public class FilePdfSource : IPdfSource
{
   string _filePath;


   /// <summary>Creates a source without a selected file path.</summary>
   public FilePdfSource()
   {
      _filePath = string.Empty;
   }


   /// <summary>Creates a source for a local PDF file.</summary>
   /// <param name="filePath">The path of the PDF file.</param>
   public FilePdfSource(string filePath)
   {
      _filePath = filePath;
   }


   /// <summary>Gets the last file-loading error, or an empty string when no error occurred.</summary>
   public string LastMessage { get; private set; } = "";


   /// <summary>Gets the configured PDF path if the file exists.</summary>
   /// <returns>The PDF path, or an empty string when the file is missing.</returns>
   public Task<string> GetFilePathAsync()
   {
      LastMessage = "";

      if (!File.Exists(_filePath))
      {
         LastMessage = "File not found: " + _filePath;
         return Task.FromResult("");
      }

      return Task.FromResult(_filePath);
   }


   /// <summary>Selects a local PDF file and validates its path.</summary>
   /// <param name="filePath">The path of the PDF file.</param>
   /// <returns>The configured path, or an empty string when the file is missing.</returns>
   public Task<string> LoadPDF(string filePath )
   {
      _filePath = filePath;

      return GetFilePathAsync();
   }
}
