#if WINDOWS

using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Controls;
using Windows.Data.Pdf;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using ZPF.PDFViewer.DataSources;
using static ZPF.PDFViewer.PDFHelper;

namespace ZPF.PDFViewer.Maui;

// Windows-specific implementation 
/// <summary>Platform-specific PDF rendering implementation for Windows.</summary>
partial class PDFViewer
{
   PdfDocument? _PdfDocument;

   async Task LoadPDF_Platforme(string pdfPath, string password = "")
   {
      // Open the PDF file
      if (!System.IO.File.Exists(pdfPath))
      {
         Debugger.Break();
      }

      StorageFile pdfFile = await StorageFile.GetFileFromPathAsync(pdfPath);

      using (IRandomAccessStream pdfStream = await pdfFile.OpenAsync(FileAccessMode.Read))
      {
         try
         {
            // Load the PDF document

            if (string.IsNullOrEmpty(password))
            {
               _PdfDocument = await PdfDocument.LoadFromStreamAsync(pdfStream);
            }
            else
            {
               _PdfDocument = await PdfDocument.LoadFromStreamAsync(pdfStream, password);
            }
         }
         catch (Exception ex)
         {
            _PdfDocument = null;
            LastMessage = ex.Message.ToString();

            if (string.IsNullOrEmpty(LastMessage))
            {
               LastMessage = $"Error loading PDF\n{pdfPath}";
            }
         }
      }
   }


   /// <summary>Unloads the current PDF document and clears rendered pages.</summary>
   public void UnloadPDF()
   {
      CancelPendingLoad();
      ClearPages();
      CloseNativeDocument();
      ReleaseOwnedFile();
   }

   private void CloseNativeDocument()
   {
      _PdfDocument = null;
      _PDFInfos = new PDFInfos();
   }


   private async Task<PDFInfos> NewPDFInfos(string pdfPath, string url, string password = "")
   {
      if (_PdfDocument == null)
      {
         await LoadPDF_Platforme(pdfPath, password);
      }

      if (_PdfDocument != null)
      {
         _PDFInfos = new PDFInfos()
         {
            PageCount = (int)_PdfDocument.PageCount,
            IsPasswordProtected = _PdfDocument.IsPasswordProtected,
            FileName = url,
            FileSizeInBytes = new System.IO.FileInfo(pdfPath).Length,
         };
      }
      else
      {
         _PDFInfos = new PDFInfos();
      }

      return _PDFInfos;
   }


   /// <summary>Saves a page from the current PDF document as a PNG image.</summary>
   /// <param name="outputImagePath">The destination path for the image.</param>
   /// <param name="pageNumber">The zero-based page index to save.</param>
   public async System.Threading.Tasks.Task SavePageAsImageAsync(string outputImagePath, uint pageNumber = 0)
   {
      if (_PdfDocument == null)
      {
         return;
      }

      Debug.WriteLine($"In {pageNumber} {outputImagePath} \n");

      using (PdfPage page = _PdfDocument.GetPage(pageNumber))
      {
         await RenderPageToFile(page, outputImagePath);
      }

      Debug.WriteLine($"Out {pageNumber} {outputImagePath} \n");
   }


   private async Task<bool> RenderPageToFile(PdfPage page, string outputImagePath)
   {
      // Render page to an in-memory stream
      InMemoryRandomAccessStream imageStream = new InMemoryRandomAccessStream();

      PdfPageRenderOptions options = new PdfPageRenderOptions
      {
         // You can set options like DestinationWidth, DestinationHeight, etc.
         // BackgroundColor = Windows.UI.Color.White,
         DestinationHeight = (uint)page.Size.Height * 2,
         DestinationWidth = (uint)page.Size.Width * 2,
      };
      await page.RenderToStreamAsync(imageStream, options);

      // Create a BitmapDecoder from the rendered stream
      imageStream.Seek(0);
      BitmapDecoder decoder = await BitmapDecoder.CreateAsync(imageStream);

      try
      {
         // Create output file
         // StorageFile outputFile = await StorageFile.GetFileFromPathAsync(outputImagePath);
         // If you want to create/overwrite instead:
         StorageFolder outputFolder = await StorageFolder.GetFolderFromPathAsync(System.IO.Path.GetDirectoryName(outputImagePath));
         StorageFile outputFile = await outputFolder.CreateFileAsync(
            System.IO.Path.GetFileName(outputImagePath),
            CreationCollisionOption.ReplaceExisting);

         using (IRandomAccessStream fileStream =
                await outputFile.OpenAsync(FileAccessMode.ReadWrite))
         {
            // Encode as PNG (you can choose JPEG or others)
            BitmapEncoder encoder = await BitmapEncoder.CreateAsync(
                BitmapEncoder.PngEncoderId,
                fileStream);

            // Copy pixel data from decoder to encoder
            PixelDataProvider pixelData = await decoder.GetPixelDataAsync();
            byte[] pixels = pixelData.DetachPixelData();

            encoder.SetPixelData(
                decoder.BitmapPixelFormat,
                decoder.BitmapAlphaMode,
                decoder.PixelWidth,
                decoder.PixelHeight,
                decoder.DpiX,
                decoder.DpiY,
                pixels);

            await encoder.FlushAsync();
         }
      }
      catch (Exception ex)
      {
         Debug.WriteLine($"{page.Index + 1} {outputImagePath} \n" + ex.ToString());
         return false;
      }

      return true;
   }


   /// <summary>Renders a page of the loaded PDF as a MAUI image source.</summary>
   /// <param name="pageNumber">The one-based page number to render.</param>
   /// <returns>The rendered page image.</returns>
   public async Task<ImageSource> RenderPageToImageSource(int pageNumber)
   {
      var document = _PdfDocument ?? throw new InvalidOperationException("No PDF document is loaded.");
      var pageInfo = new PDFPageInfo() { PageNumber = pageNumber };
      using (PdfPage page = document.GetPage((uint)pageInfo.PageNumber -1))
      {
         //ToDo: write converter
         pageInfo.Rotation = (page.Rotation == PdfPageRotation.Normal ? PDFPageOrientations.Portrait : PDFPageOrientations.Landscape);

         pageInfo.Width = PDFHelper.ToCM(page.Size.Width);
         pageInfo.Height = PDFHelper.ToCM(page.Size.Height);

         pageInfo.RealWidth = (int)page.Size.Width;
         pageInfo.RealHeight = (int)page.Size.Height;

         pageInfo.ImageSource = await RenderPageToImageSource(page);
      }

      return pageInfo.ImageSource ?? throw new InvalidOperationException(LastMessage ?? "The PDF page could not be rendered.");
   }


   private async Task<ImageSource> RenderPageToImageSource(PdfPage page)
   {
      using var ras = new InMemoryRandomAccessStream();
      await page.RenderToStreamAsync(ras);

      // Convert to a byte[] so MAUI can reopen it safely
      ras.Seek(0);
      var buffer = new byte[ras.Size];
      await ras.ReadAsync(buffer.AsBuffer(), (uint)ras.Size, InputStreamOptions.None);

      return ImageSource.FromStream(() => new MemoryStream(buffer));
   }


   async System.Threading.Tasks.Task<PDFPageInfo?> UpdatePageInfo(PDFPageInfo pageInfo, string outputImagePath)
   {
      if (_PdfDocument == null || pageInfo == null)
      {
         return null;
      }

      Debug.WriteLine($"UpdatePageInfo {pageInfo.PageNumber} {outputImagePath} \n");

      using (PdfPage page = _PdfDocument.GetPage((uint)pageInfo.PageNumber - 1))
      {
         //ToDo: write converter
         pageInfo.Rotation = (page.Rotation == PdfPageRotation.Normal ? PDFPageOrientations.Portrait : PDFPageOrientations.Landscape);

         pageInfo.Width = PDFHelper.ToCM(page.Size.Width);
         pageInfo.Height = PDFHelper.ToCM(page.Size.Height);

         pageInfo.RealWidth = (int)page.Size.Width;
         pageInfo.RealHeight = (int)page.Size.Height;

         pageInfo.ImageSource = await RenderPageToImageSource(page);
      }

      Debug.WriteLine($"Out {pageInfo.PageNumber} {outputImagePath} \n");

      return pageInfo;
   }
}

#endif
