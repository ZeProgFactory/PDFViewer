#if MACCATALYST || IOS

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using CoreGraphics;
using Foundation;
using ImageIO;
using MobileCoreServices;
using PdfKit;
using UIKit;
using ZPF.PDFViewer.DataSources;
using static ZPF.PDFViewer.PDFHelper;

namespace ZPF.PDFViewer.Maui;

// iOS-specific implementation 
/// <summary>Platform-specific PDF rendering implementation for Apple platforms.</summary>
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

      try
      {
         _PdfDocument = new PdfDocument(NSUrl.FromFilename(pdfPath));

         if (_PdfDocument.IsLocked)
         {
            Infos.IsPasswordProtected = true;
            if (string.IsNullOrEmpty(password) || !_PdfDocument.Unlock(password))
            {
               _PdfDocument.Dispose();
               _PdfDocument = null;
               LastMessage = "PDF is locked or the password is incorrect.";
            }
         }
      }
      catch (Exception ex)
      {
         _PdfDocument?.Dispose();
         _PdfDocument = null;
         LastMessage = ex.Message;
         Debug.WriteLine(ex);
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
      _PdfDocument?.Dispose();
      _PdfDocument = null;
      _PDFInfos = new PDFInfos();
   }

   private async Task<PDFInfos> NewPDFInfos(string pdfPath, string url, string password = "")
   {
      _PDFInfos = new PDFInfos();

      if (_PdfDocument == null)
      {
         await LoadPDF_Platforme(pdfPath, password);
      }

      if (_PdfDocument != null)
      {
         _PDFInfos.PageCount = (int)_PdfDocument.PageCount;
         _PDFInfos.FileName = url;
         _PDFInfos.FileSizeInBytes = new System.IO.FileInfo(pdfPath).Length;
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
         // ("No PDF loaded.");
         return;
      }

      if (_PdfDocument.PageCount == 0)
         throw new InvalidOperationException("PDF has no pages.");

      // Get page
      var page = _PdfDocument.GetPage((nint)pageNumber)
         ?? throw new InvalidOperationException($"PDF page {pageNumber} could not be loaded.");

      await RenderPageToFile(page, outputImagePath);
   }

   private async Task<bool> RenderPageToFile(PdfPage page, string outputImagePath)
   {
      float scale = 2.0f; // ⭐ scale factor: 1 = native, 2 = 2×, 3 = 3×, etc.

      try
      {
         var bounds = page.GetBoundsForBox(PdfDisplayBox.Media);

         int width = (int)(bounds.Width * scale);
         int height = (int)(bounds.Height * scale);

         using var colorSpace = CGColorSpace.CreateDeviceRGB();
         using var context = new CGBitmapContext(
             IntPtr.Zero,
             width,
             height,
             8,
             width * 4,
             colorSpace,
             CGImageAlphaInfo.PremultipliedLast
         );

         // White background
         context.SetFillColor(1, 1, 1, 1);
         context.FillRect(new CGRect(0, 0, width, height));

         // Flip coordinate system for PDF drawing
         context.TranslateCTM(0, height);
         context.ScaleCTM(1, -1);

         // Apply scale factor to PDF content
         context.ScaleCTM(scale, scale);

         // Apply PDF page rotation
         int rotation = (int)page.Rotation;
         if (rotation != 0)
         {
            context.TranslateCTM(width / 2f, height / 2f);
            context.RotateCTM((float)(rotation * Math.PI / 180));
            context.TranslateCTM(-width / 2f, -height / 2f);
         }

         // Draw PDF page
         page.Draw(PdfDisplayBox.Media, context);

         // Create CGImage from the (flipped) context
         using var cgImage = context.ToImage();

         // ⭐ Flip the final CGImage so the PNG is upright
         using var finalContext = new CGBitmapContext(
             IntPtr.Zero,
             width,
             height,
             8,
             width * 4,
             colorSpace,
             CGImageAlphaInfo.PremultipliedLast
         );

         finalContext.SetFillColor(1, 1, 1, 1);
         finalContext.FillRect(new CGRect(0, 0, width, height));

         // Flip vertically
         finalContext.TranslateCTM(0, height);
         finalContext.ScaleCTM(1, -1);

         finalContext.DrawImage(new CGRect(0, 0, width, height), cgImage);

         using var finalImage = finalContext.ToImage();

         // Save PNG
         using var url = NSUrl.FromFilename(outputImagePath);
         using var dest = CGImageDestination.Create(url, "public.png", 1)
            ?? throw new InvalidOperationException("Could not create the PNG image destination.");

         dest.AddImage(finalImage ?? throw new InvalidOperationException("Could not render the PDF page image."));
         dest.Close();

         return true;
      }
      catch (Exception ex)
      {
         Debug.WriteLine($"RenderPage Error: {ex.Message} \n");
         return false;
      }
   }


   /// <summary>Renders a page of the loaded PDF as a MAUI image source.</summary>
   /// <param name="pageNumber">The one-based page number to render.</param>
   /// <returns>The rendered page image.</returns>
   public async Task<ImageSource> RenderPageToImageSource(int pageNumber)
   {
      var document = _PdfDocument ?? throw new InvalidOperationException("No PDF document is loaded.");
      var pageInfo = new PDFPageInfo() { PageNumber = pageNumber };

      // Get page
      var page = document.GetPage((nint)pageInfo.PageNumber - 1)
         ?? throw new InvalidOperationException($"PDF page {pageNumber} could not be loaded.");

      //ToDo: write converter
      pageInfo.Rotation = (page.Rotation == 0 || page.Rotation == 180) ? PDFHelper.PDFPageOrientations.Portrait : PDFHelper.PDFPageOrientations.Landscape;

      var b = page.GetBoundsForBox(PdfDisplayBox.Media);
      pageInfo.Width = PDFHelper.ToCM(b.Width);
      pageInfo.Height = PDFHelper.ToCM(b.Height);

      pageInfo.RealWidth = (int)b.Width;
      pageInfo.RealHeight = (int)b.Height;

      pageInfo.ImageSource = await RenderPageToImageSource(page);

      return pageInfo.ImageSource ?? throw new InvalidOperationException(LastMessage ?? "The PDF page could not be rendered.");
   }


   private async Task<ImageSource> RenderPageToImageSource(PdfPage page)
   {
      nfloat scale = 2.0f;
      var bounds = page.GetBoundsForBox(PdfDisplayBox.Media);
      var width = (int)Math.Ceiling(bounds.Width * scale);
      var height = (int)Math.Ceiling(bounds.Height * scale);

      using var colorSpace = CGColorSpace.CreateDeviceRGB();
      using var context = new CGBitmapContext(
         IntPtr.Zero,
         width,
         height,
         8,
         width * 4,
         colorSpace,
         CGImageAlphaInfo.PremultipliedLast);

      context.SetFillColor(1, 1, 1, 1);
      context.FillRect(new CGRect(0, 0, width, height));
      context.TranslateCTM(0, height);
      context.ScaleCTM(1, -1);
      context.ScaleCTM(scale, scale);
      page.Draw(PdfDisplayBox.Media, context);

      using var image = context.ToImage()
         ?? throw new InvalidOperationException("Could not render the PDF page image.");
      using var data = new NSMutableData();
      using var destination = CGImageDestination.Create(data, "public.png", 1)
         ?? throw new InvalidOperationException("Could not create the PNG image destination.");
      destination.AddImage(image);
      destination.Close();

      var bytes = data.ToArray();
      return ImageSource.FromStream(() => new MemoryStream(bytes));
   }


   async System.Threading.Tasks.Task<PDFPageInfo?> UpdatePageInfo(PDFPageInfo pageInfo, string outputImagePath, [CallerMemberName] string callerName = "")
   {
      if (_PdfDocument == null || pageInfo == null)
      {
         return null;
      }

      Debug.WriteLine($"UpdatePageInfo In {pageInfo.PageNumber} {callerName} \n");

      // Get page
      var page = _PdfDocument.GetPage((nint)pageInfo.PageNumber - 1)
         ?? throw new InvalidOperationException($"PDF page {pageInfo.PageNumber} could not be loaded.");

      //ToDo: write converter
      pageInfo.Rotation = (page.Rotation == 0 || page.Rotation == 180) ? PDFHelper.PDFPageOrientations.Portrait : PDFHelper.PDFPageOrientations.Landscape;

      var b = page.GetBoundsForBox(PdfDisplayBox.Media);
      pageInfo.Width = PDFHelper.ToCM(b.Width);
      pageInfo.Height = PDFHelper.ToCM(b.Height);

      pageInfo.RealWidth = (int)b.Width;
      pageInfo.RealHeight = (int)b.Height;

      pageInfo.ImageSource = await RenderPageToImageSource(page);

      Debug.WriteLine($"UpdatePageInfo Out {pageInfo.PageNumber} {callerName} \n");

      return pageInfo;
   }
}

#endif
