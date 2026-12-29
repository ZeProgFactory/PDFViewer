namespace ZPF.PDFViewer;


// All the code in this file is included in all platforms.
/// <summary>Provides PDF page measurement conversion helpers.</summary>
public static class PDFHelper
{
   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /// <summary>Converts a measurement in centimeters to points.</summary>
   /// <param name="cm">The measurement in centimeters.</param>
   /// <returns>The equivalent measurement in points.</returns>
   public static float ToPT(float cm)
   {
#if WINDOWS
      return (float)(cm * 37.79736534);
#else
      // ANDROID || IOS || MACCATALYST
      return cm / 0.03527731092f;
#endif
   }
   /// <summary>Converts a measurement in centimeters to points.</summary>
   /// <param name="cm">The measurement in centimeters.</param>
   /// <returns>The equivalent measurement in points.</returns>
   public static float ToPT(double cm)
   {
      return ToPT((float)cm);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /// <summary>Converts a measurement in points to centimeters.</summary>
   /// <param name="pt">The measurement in points.</param>
   /// <returns>The equivalent measurement in centimeters.</returns>
   public static float ToCM(float pt)
   {
#if WINDOWS
      return (float)(pt / 37.79736534);
#else
      // ANDROID || IOS || MACCATALYST 
      return pt * 0.03527731092f;
#endif
   }
   /// <summary>Converts a measurement in points to centimeters.</summary>
   /// <param name="pt">The measurement in points.</param>
   /// <returns>The equivalent measurement in centimeters.</returns>
   public static float ToCM(double pt)
   {
      return ToCM((float)pt);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /// <summary>Defines the orientation of a PDF page in degrees.</summary>
   public enum PDFPageOrientations
   {
      /// <summary>Portrait orientation.</summary>
      Portrait = 0,
      /// <summary>Landscape orientation.</summary>
      Landscape = 90,
      /// <summary>Portrait orientation flipped by 180 degrees.</summary>
      FlippedPortrait = 180,
      /// <summary>Landscape orientation flipped by 180 degrees.</summary>
      FlippedLandscape = 270
   }

   //public static System.Drawing.Rectangle GetPageSizeWithRotation(PDFPageInfo pageInfo)
   //{
   //   //ToDo: calc size based on orientation

   //   var pageSize = new System.Drawing.Rectangle(0, 0, (int)ToPT(pageInfo.Width), (int)ToPT(pageInfo.Height));

   //   return pageSize;
   //}

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -
}
