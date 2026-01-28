using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vinyl.Maker.Tools.VectorFileCreator.Utils
{
    public static class UnitsUtil
    {
        public const float MmPerInch = 25.4f;

        public static float MmToPixels(float mm, float dpi) => (mm / MmPerInch) * dpi;
        public static float PixelsToMm(float px, float dpi) => (px / dpi) * MmPerInch;

        // PDF “points” = 1/72 inch
        public static float MmToPoints(float mm) => (mm / MmPerInch) * 72f;

        public static SKRect MmRectToPixelRect(SKRect mmRect, float dpi)
            => new SKRect(
                MmToPixels(mmRect.Left, dpi),
                MmToPixels(mmRect.Top, dpi),
                MmToPixels(mmRect.Right, dpi),
                MmToPixels(mmRect.Bottom, dpi)
            );

        public static float InchesToMm(float inches) => inches * MmPerInch;

        public static float MmToInches(float mm) => mm / MmPerInch;
    }

}
