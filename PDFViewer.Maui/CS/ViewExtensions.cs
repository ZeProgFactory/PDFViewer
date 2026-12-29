using System;
using System.Collections.Generic;
using System.Text;

namespace ZPF.PDFViewer.Maui;

/// <summary>Provides geometry helpers for MAUI visual elements.</summary>
public static class ViewExtensions
{
   /// <summary>Gets the bounding rectangle of a visual element.</summary>
   /// <param name="view">The element whose bounds are requested.</param>
   /// <returns>The element's position and size as a rectangle.</returns>
   public static Rect GetBoundingBox(this VisualElement view)
   {
      var x = view.X;
      var y = view.Y;
      var width = view.Width;
      var height = view.Height;

      return new Rect(x, y, width, height);
   }
}
