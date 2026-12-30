using System.Text.Json.Serialization;
using ZPF.PDFViewer.Events;

namespace ZPF.PDFViewer;

//ToDo: observeableobject

/// <summary>
/// Represents information about a single page in a PDF document, including its dimensions, image source, and display
/// status.
/// </summary>
/// <remarks>This class provides properties for managing the page number, width and height in centimeters, image
/// file name, and image source for rendering. It also tracks whether the page is currently selected and supports
/// updating its values from another instance. The class is designed for use in PDF viewing scenarios where page
/// metadata and visual representation are required.</remarks>
public class PDFPageInfo : BaseViewModel<PDFPageInfo>
{
   /// <summary>Gets or sets the one-based page number in the PDF document.</summary>
   public int PageNumber
   {
      get => _PageNumber;
      set => _PageNumber = value;
   }
   int _PageNumber = -1;

   /// <summary>
   /// Width in cm
   /// </summary>
   public double Width { get; set; } = -1;

   /// <summary>
   /// Height in cm
   /// </summary>
   public double Height { get; set; } = -1;


   /// <summary>Gets or sets the rendered page image, which may be unavailable until page data is loaded.</summary>
   [JsonIgnore]
   public ImageSource? ImageSource
   {
      get
      {
         if (_ImageSource == null)
         {
            NeedData?.Invoke(this);
            OnNeedData?.Invoke(this);
         }

         return _ImageSource;
      }
      set => SetField(ref _ImageSource, value);
   }
   ImageSource? _ImageSource;

   internal event Action<PDFPageInfo>? NeedData;
   internal bool HasImage => _ImageSource != null;

   /// <summary>Gets the search highlight overlay for this page.</summary>
   [JsonIgnore]
   public Microsoft.Maui.Graphics.IDrawable? SearchHighlights
   {
      get => _searchHighlights;
      internal set => SetField(ref _searchHighlights, value);
   }
   private Microsoft.Maui.Graphics.IDrawable? _searchHighlights;

   /// <summary>Gets or sets whether this page is the current page in the viewer.</summary>
   [JsonIgnore]
   public bool IsCurrentPage
   {
      get => _IsCurrentPage;
      set
      {
         if (SetField(ref _IsCurrentPage, value))
         {
            OnPropertyChanged("SelectedColor");
         }
      }
   }
   bool _IsCurrentPage = false;


   /// <summary>Gets the color used to highlight this page when it is current.</summary>
   [JsonIgnore]
   public Color SelectedColor { get => (IsCurrentPage ? Colors.Red : Colors.Transparent); }


   /// <summary>Gets the rendered page width in pixels.</summary>
   [JsonIgnore]
   public int RealWidth { get; internal set; }
   /// <summary>Gets the rendered page height in pixels.</summary>
   [JsonIgnore]
   public int RealHeight { get; internal set; }

   /// <summary>Gets the scaled width requested for the page view.</summary>
   [JsonIgnore]
   public double WidthRequest => (RealWidth * Scale) + 20;
   /// <summary>Gets the scaled height requested for the page view.</summary>
   [JsonIgnore]
   public double HeightRequest => (RealHeight * Scale) + 20;


   /// <summary>Gets the page orientation.</summary>
   public PDFHelper.PDFPageOrientations Rotation { get; internal set; }


   /// <summary>
   /// Rotation (in degrees: 0, 90, 180, 270) applied to the displayed page image.
   /// </summary>
   [JsonIgnore]
   public double DisplayRotation
   {
      get => _DisplayRotation;
      set
      {
         if (SetField(ref _DisplayRotation, value))
         {
            OnPropertyChanged(nameof(BoxWidthRequest));
            OnPropertyChanged(nameof(BoxHeightRequest));
         }
      }
   }
   double _DisplayRotation = 0;

   /// <summary>
   /// True when the page is rotated by 90° or 270°, so width and height are swapped.
   /// </summary>
   [JsonIgnore]
   public bool IsSideways => (((int)DisplayRotation % 360) + 360) % 180 != 0;

   /// <summary>
   /// Width of the layout box hosting the (possibly rotated) page image.
   /// </summary>
   [JsonIgnore]
   public double BoxWidthRequest => IsSideways ? HeightRequest : WidthRequest;

   /// <summary>
   /// Height of the layout box hosting the (possibly rotated) page image.
   /// </summary>
   [JsonIgnore]
   public double BoxHeightRequest => IsSideways ? WidthRequest : HeightRequest;


   /// <summary>
   /// Gets or sets the scale factor applied to the element. 
   /// 
   /// Remarks:
   ///    Default value is 1.0.
   /// </summary>
   [JsonIgnore]

   public double Scale
   {
      get => _Scale;
      set
      {
         if (SetField(ref _Scale, value))
         {
            OnPropertyChanged("WidthRequest");
            OnPropertyChanged("HeightRequest");
            OnPropertyChanged(nameof(BoxWidthRequest));
            OnPropertyChanged(nameof(BoxHeightRequest));
         }
      }
   }
   double _Scale = 1.0;

   // - - -  - - - 

   internal void ApplyRenderedData(PDFPageInfo renderedPage)
   {
      Width = renderedPage.Width;
      Height = renderedPage.Height;
      RealWidth = renderedPage.RealWidth;
      RealHeight = renderedPage.RealHeight;
      Rotation = renderedPage.Rotation;
      OnPropertyChanged(nameof(WidthRequest));
      OnPropertyChanged(nameof(HeightRequest));
      OnPropertyChanged(nameof(BoxWidthRequest));
      OnPropertyChanged(nameof(BoxHeightRequest));
      ImageSource = renderedPage._ImageSource;
   }

   /// <summary>Copies page metadata and image data from another page instance.</summary>
   /// <param name="pDFPageInfo">The source page, or <see langword="null"/> when no update is available.</param>
   public void SetValues(PDFPageInfo? pDFPageInfo)
   {
      if( pDFPageInfo == null)
      {
         return;
      }

      this._PageNumber = pDFPageInfo.PageNumber;
      this._IsCurrentPage = pDFPageInfo.IsCurrentPage;

      this.Width = pDFPageInfo.Width;
      this.Height = pDFPageInfo.Height;

      this.RealWidth = pDFPageInfo.RealWidth;
      this.RealHeight = pDFPageInfo.RealHeight;

      this.Scale = pDFPageInfo.Scale;

      this.DisplayRotation = pDFPageInfo.DisplayRotation;

      this.ImageSource = pDFPageInfo.ImageSource;  
   }

   // - - -  - - - 

   /// <summary>Occurs when a page image is requested before its data has been loaded.</summary>
   public static event OnNeedDataEventHandler? OnNeedData;

   // - - -  - - - 

   /// <summary>Returns the page number, prefixed with a marker when this is the current page.</summary>
   public override string ToString()
   {
      return $"{(IsCurrentPage ? "¤" : " ")}{PageNumber}";
   }

}
