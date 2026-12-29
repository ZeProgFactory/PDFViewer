#if ANDROID

using System.Diagnostics;
using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Java.IO;
using Kotlin.Jvm.Functions;
using Microsoft.Maui.Handlers;
using ZPF.PDFViewer.DataSources;
using static Android.Graphics.Pdf.PdfDocument;
using static ZPF.PDFViewer.PDFHelper;

namespace ZPF.PDFViewer.Maui;

// Droid-specific implementation
partial class PDFViewer
{
   PdfRenderer? _PdfRenderer;
   ParcelFileDescriptor? _FileDescriptor;

   async Task LoadPDF_Platforme(string pdfPath, string password = "")
   {
      // Open the PDF file
      if (!System.IO.File.Exists(pdfPath))
      {
         Debugger.Break();
      }

      System.Diagnostics.Debug.WriteLine($"LoadPDF {pdfPath} \n");

      try
      {
         if (string.IsNullOrEmpty(password))
         {
            var fileDescriptor = ParcelFileDescriptor.Open(new Java.IO.File(pdfPath), ParcelFileMode.ReadOnly)
               ?? throw new InvalidOperationException("Could not open the PDF file descriptor.");
            _PdfRenderer = new PdfRenderer(fileDescriptor);
         }
         else
         {
            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            {
               LastMessage = "Opening password-protected PDFs requires Android 15 (API 35) or later.";
               return;
            }

            // Open the file
            _FileDescriptor = ParcelFileDescriptor.Open(new Java.IO.File(pdfPath), ParcelFileMode.ReadOnly)
               ?? throw new InvalidOperationException("Could not open the PDF file descriptor.");

            // Build LoadParams with password
            var loadParams = new Android.Graphics.Pdf.LoadParams.Builder()
                .SetPassword(password)
                .Build();

            // Create renderer with password
            _PdfRenderer = new PdfRenderer(_FileDescriptor, loadParams);
         }
      }
      catch (Exception ex)
      {
         _PdfRenderer = null;
         LastMessage = ex.Message.ToString();
      }
   }


   public void UnloadPDF()
   {
      if (_PdfRenderer != null)
      {
         // close the renderer
         _PdfRenderer.Close();
         _PdfRenderer = null;

         _FileDescriptor?.Close();
         _FileDescriptor = null;

         _PDFInfos = new PDFInfos();
      }

      ClearPages();

      // delete previously created temp files
      PdfTempFileHelper.DeleteTempFiles();
   }


   private async Task<PDFInfos> NewPDFInfos(string pdfPath, string url, string password = "")
   {
      if (_PdfRenderer == null)
      {
         await LoadPDF_Platforme(pdfPath, password);
      }

      if (_PdfRenderer != null)
      {
         _PDFInfos = new PDFInfos()
         {
            PageCount = _PdfRenderer.PageCount,
            // IsPasswordProtected = _PdfRenderer.,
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


   public async System.Threading.Tasks.Task SavePageAsImageAsync(string outputImagePath, uint pageNumber = 0)
   {
      if (_PdfRenderer == null)
      {
         return;
      }

      var page = _PdfRenderer.OpenPage((int)pageNumber);

      await RenderPageToFile(page, outputImagePath);

      // close the page
      page.Close();
   }


   private async Task<string> RenderPageToFile(PdfRenderer.Page page, string outputImagePath)
   {
      try
      {
         // Create bitmap with page size 
         var bitmap = Bitmap.CreateBitmap(page.Width, page.Height, Bitmap.Config.Argb8888!);

         //  If you need to apply a color to the page
         bitmap.EraseColor(Android.Graphics.Color.White);

         // render PDF page to bitmap
         page.Render(bitmap, null, null, PdfRenderMode.ForDisplay);
         //page.Close();

         // Save bitmap to file 
         using (var fs = new FileStream(outputImagePath, FileMode.Create))
         {
            bitmap.Compress(Bitmap.CompressFormat.Png!, 100, fs);
         }
         bitmap.Dispose();
         //renderer.Close(); 
         //fileDescriptor.Close();

         System.Diagnostics.Debug.WriteLine($"LoadPDF {outputImagePath}");

         return outputImagePath;
      }
      catch (Exception ex)
      {
         LastMessage = ex.Message.ToString();
         return "";
      }
   }


   public async Task<ImageSource> RenderPageToImageSource(int pageNumber)
   {
      var renderer = _PdfRenderer ?? throw new InvalidOperationException("No PDF document is loaded.");
      var pageInfo = new PDFPageInfo() { PageNumber = pageNumber };
      var page = renderer.OpenPage((int)pageInfo.PageNumber - 1);

      pageInfo.Rotation = (page.Width > page.Height) ? PDFHelper.PDFPageOrientations.Landscape : PDFHelper.PDFPageOrientations.Portrait;

      pageInfo.Width = PDFHelper.ToCM(page.Width);
      pageInfo.Height = PDFHelper.ToCM(page.Height);

      pageInfo.RealWidth = (int)page.Width;
      pageInfo.RealHeight = (int)page.Height;

      pageInfo.ImageSource = await RenderPageToImageSource(page);

      // close the page
      page.Close();

      return pageInfo.ImageSource ?? throw new InvalidOperationException(LastMessage ?? "The PDF page could not be rendered.");
   }


   private async Task<ImageSource?> RenderPageToImageSource(PdfRenderer.Page page)
   {
      try
      {
         // Create bitmap with page size 
         var bitmap = Bitmap.CreateBitmap(page.Width, page.Height, Bitmap.Config.Argb8888!);

         //  If you need to apply a color to the page
         bitmap.EraseColor(Android.Graphics.Color.White);

         // render PDF page to bitmap
         page.Render(bitmap, null, null, PdfRenderMode.ForDisplay);
         //page.Close();

         // Convert bitmap to stream 
         var ms = new MemoryStream();
         bitmap.Compress(Bitmap.CompressFormat.Png!, 100, ms);
         ms.Position = 0;

         bitmap.Dispose();

         return ImageSource.FromStream(() => ms);
      }
      catch (Exception ex)
      {
         LastMessage = ex.Message.ToString();
         Debugger.Break();
         return null;
      }
   }


   async System.Threading.Tasks.Task<PDFPageInfo?> UpdatePageInfo(PDFPageInfo pageInfo, string outputImagePath)
   {
      if (_PdfRenderer == null || pageInfo == null)
      {
         return null;
      }

      System.Diagnostics.Debug.WriteLine($"UpdatePageInfo {pageInfo.PageNumber} {outputImagePath} \n");


      var page = _PdfRenderer.OpenPage((int)pageInfo.PageNumber - 1);

      #region - - - size, ... - - - 

      pageInfo.Rotation = (page.Width > page.Height) ? PDFHelper.PDFPageOrientations.Landscape : PDFHelper.PDFPageOrientations.Portrait;

      pageInfo.Width = PDFHelper.ToCM(page.Width);
      pageInfo.Height = PDFHelper.ToCM(page.Height);

      pageInfo.RealWidth = (int)page.Width;
      pageInfo.RealHeight = (int)page.Height;

      pageInfo.ImageSource = await RenderPageToImageSource(page);

      System.Diagnostics.Debug.WriteLine($"Out {pageInfo.PageNumber} {outputImagePath} \n");

      #endregion

      // close the page
      page.Close();

      return pageInfo;
   }
}

#endif
