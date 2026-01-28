using System;
using System.IO;
using Ghostscript.NET;
using Ghostscript.NET.Rasterizer;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Vinyl.Maker.Tools.PdfToImageTools
{
    public class PdfToImageTool
    {
        /// <summary>
        /// Génère une miniature PNG (première page) à partir d'un flux PDF.
        /// maxWidth: largeur max en pixels (l'image est redimensionnée si nécessaire).
        /// </summary>
        public Stream PdfToThumbnail(Stream pdfInputStream, int maxWidth = 512, int dpi = 144, int pageNumber = 1)
        {
            if (pdfInputStream == null) throw new ArgumentNullException(nameof(pdfInputStream));
            if (!pdfInputStream.CanRead) throw new ArgumentException("Le stream d'entrée doit être lisible.", nameof(pdfInputStream));
            if (maxWidth <= 0) throw new ArgumentOutOfRangeException(nameof(maxWidth));
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));

            string? inputPath = null;
            try
            {
                inputPath = Path.Combine(Path.GetTempPath(), $"pdfthumb-{Guid.NewGuid():N}.pdf");
                using (var fs = new FileStream(inputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (pdfInputStream.CanSeek) pdfInputStream.Position = 0;
                    pdfInputStream.CopyTo(fs);
                }

                var version = GhostscriptVersionInfo.GetLastInstalledVersion();
                if (version == null)
                    throw new InvalidOperationException("Ghostscript n'est pas installé ou introuvable sur ce système.");

                using (var rasterizer = new GhostscriptRasterizer())
                {
                    rasterizer.Open(inputPath, version, false);
                    using (var img = rasterizer.GetPage(dpi, pageNumber))
                    {
                        var final = EnsureMaxWidth(img, maxWidth);
                        try
                        {
                            var ms = new MemoryStream();
                            final.Save(ms, ImageFormat.Png);
                            ms.Position = 0;
                            return ms;
                        }
                        finally
                        {
                            if (!ReferenceEquals(final, img)) final.Dispose();
                        }
                    }
                }
            }
            finally
            {
                try { if (!string.IsNullOrEmpty(inputPath) && File.Exists(inputPath)) File.Delete(inputPath); } catch { }
            }
        }

        private static Bitmap EnsureMaxWidth(Image source, int maxWidth)
        {
            if (source.Width <= maxWidth) return new Bitmap(source);
            float scale = (float)maxWidth / source.Width;
            int w = maxWidth;
            int h = Math.Max(1, (int)Math.Round(source.Height * scale));
            var bmp = new Bitmap(w, h);
            bmp.SetResolution(source.HorizontalResolution, source.VerticalResolution);
            using (var g = Graphics.FromImage(bmp))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.CompositingQuality = CompositingQuality.HighSpeed;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
                g.DrawImage(source, 0, 0, w, h);
            }
            return bmp;
        }
    }
}



