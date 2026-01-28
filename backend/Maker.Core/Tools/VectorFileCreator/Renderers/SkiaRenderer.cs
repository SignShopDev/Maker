using SkiaSharp;
using Vinyl.Maker.Tools.VectorFileCreator.Models;
using Vinyl.Maker.Tools.VectorFileCreator.Utils;

namespace Vinyl.Maker.Tools.VectorFileCreator.Renderers
{
    public enum ImageFormat
    {
        Png,
        Jpeg
    }

    /// <summary>
    /// Renderer Skia pour les Documents.
    /// Toutes les dimensions du Document sont en mm.
    /// Le DPI détermine la conversion mm → pixels.
    /// </summary>
    public class SkiaRenderer
    {
        /// <summary>Couleur de fond (derrière la feuille)</summary>
        public SKColor Background { get; set; } = new SKColor(30, 30, 30);

        /// <summary>Couleur de la feuille</summary>
        public SKColor SheetColor { get; set; } = new SKColor(240, 240, 240);

        /// <summary>
        /// Render le document en image et retourne un MemoryStream (Position=0).
        /// </summary>
        /// <param name="doc">Document à rendre (dimensions en mm)</param>
        /// <param name="dpi">DPI de sortie (mm → pixels)</param>
        /// <param name="format">Format d'image</param>
        /// <param name="jpegQuality">Qualité JPEG (1-100), ignoré pour PNG</param>
        public MemoryStream ToImageStream(Document doc, float dpi, ImageFormat format = ImageFormat.Png, int jpegQuality = 90)
        {
            ArgumentNullException.ThrowIfNull(doc);
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi), "DPI doit être > 0");
            if (format == ImageFormat.Jpeg && (jpegQuality < 1 || jpegQuality > 100))
                throw new ArgumentOutOfRangeException(nameof(jpegQuality), "jpegQuality doit être entre 1 et 100");

            // Calcul taille image en pixels = mm * (dpi / 25.4)
            int widthPx = Math.Max(1, (int)MathF.Ceiling(UnitsUtil.MmToPixels(doc.Width, dpi)));
            int heightPx = Math.Max(1, (int)MathF.Ceiling(UnitsUtil.MmToPixels(doc.Height, dpi)));

            var info = new SKImageInfo(widthPx, heightPx, SKColorType.Bgra8888, SKAlphaType.Premul);

            using var surface = SKSurface.Create(info);
            var canvas = surface.Canvas;

            // Render avec le même DPI
            Render(canvas, doc, dpi);

            using var image = surface.Snapshot();
            var skFormat = format == ImageFormat.Png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
            int quality = format == ImageFormat.Png ? 100 : jpegQuality;

            using var data = image.Encode(skFormat, quality);

            var ms = new MemoryStream(data.ToArray());
            ms.Position = 0;
            return ms;
        }

        /// <summary>
        /// Render le document sur un canvas existant.
        /// </summary>
        /// <param name="canvas">Canvas Skia</param>
        /// <param name="doc">Document (mm)</param>
        /// <param name="dpi">DPI pour conversion mm → pixels</param>
        public void Render(SKCanvas canvas, Document doc, float dpi)
        {
            ArgumentNullException.ThrowIfNull(canvas);
            ArgumentNullException.ThrowIfNull(doc);
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));

            canvas.Clear(Background);

            // Dimensions feuille en pixels
            float sheetWpx = UnitsUtil.MmToPixels(doc.Width, dpi);
            float sheetHpx = UnitsUtil.MmToPixels(doc.Height, dpi);
            var sheetRect = new SKRect(0, 0, sheetWpx, sheetHpx);

            // Dessine la feuille
            using (var paint = new SKPaint { Color = SheetColor, IsAntialias = true })
                canvas.DrawRect(sheetRect, paint);

            // Bordure de la feuille
            using (var border = new SKPaint
            {
                Color = new SKColor(120, 120, 120),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1,
                IsAntialias = true
            })
                canvas.DrawRect(sheetRect, border);

            // Dessine les layers
            foreach (var layer in doc.Layers)
            {
                if (!layer.Visible) continue;

                foreach (var item in layer.Items)
                {
                    if (!item.Visible) continue;

                    switch (item)
                    {
                        case ArtworkItem art:
                            DrawArtwork(canvas, art, dpi);
                            break;

                        case CutLineItem cut:
                            DrawCutLines(canvas, cut, dpi);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Dessine un ArtworkItem avec toutes ses instances.
        /// </summary>
        private static void DrawArtwork(SKCanvas canvas, ArtworkItem art, float dpi)
        {
            if (art.Preview?.Bitmap == null) return;

            // LocalBounds en mm → pixels
            var destRectPx = UnitsUtil.MmRectToPixelRect(art.LocalBounds, dpi);

            // Transform de l'item (mm → pixels pour les translations)
            var transformPx = ConvertMatrixMmToPx(art.Transform, dpi);

            using var _ = new SKAutoCanvasRestore(canvas, true);
            canvas.Concat(ref transformPx);

            if (art.Instances.Count == 0)
            {
                // Pas d'instances → dessine une seule fois
                canvas.DrawBitmap(art.Preview.Bitmap, destRectPx);
            }
            else
            {
                // Dessine chaque instance
                foreach (var instanceMatrix in art.Instances)
                {
                    using var __ = new SKAutoCanvasRestore(canvas, true);
                    var instancePx = ConvertMatrixMmToPx(instanceMatrix, dpi);
                    canvas.Concat(ref instancePx);
                    canvas.DrawBitmap(art.Preview.Bitmap, destRectPx);
                }
            }
        }

        /// <summary>
        /// Dessine un CutLineItem.
        /// </summary>
        private static void DrawCutLines(SKCanvas canvas, CutLineItem cut, float dpi)
        {
            using var _ = new SKAutoCanvasRestore(canvas, true);

            var transformPx = ConvertMatrixMmToPx(cut.Transform, dpi);
            canvas.Concat(ref transformPx);

            using var paint = new SKPaint
            {
                Color = cut.Style.Color,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = UnitsUtil.MmToPixels(cut.Style.StrokeWidth, dpi),
                IsAntialias = true,
            };

            if (cut.Style.Dashed)
                paint.PathEffect = SKPathEffect.CreateDash(cut.Style.DashPattern, 0);

            // Path est en mm → on doit le convertir en pixels
            var pathPx = ScalePathMmToPx(cut.Path, dpi);
            canvas.DrawPath(pathPx, paint);
        }

        /// <summary>
        /// Convertit une matrice mm → pixels (translations seulement).
        /// Les scales/rotations restent inchangées (unitless).
        /// </summary>
        private static SKMatrix ConvertMatrixMmToPx(SKMatrix mmMatrix, float dpi)
        {
            var m = mmMatrix;
            m.TransX = UnitsUtil.MmToPixels(m.TransX, dpi);
            m.TransY = UnitsUtil.MmToPixels(m.TransY, dpi);
            return m;
        }

        /// <summary>
        /// Scale un SKPath de mm vers pixels.
        /// </summary>
        private static SKPath ScalePathMmToPx(SKPath mmPath, float dpi)
        {
            float scale = dpi / UnitsUtil.MmPerInch;
            var result = new SKPath(mmPath);
            result.Transform(SKMatrix.CreateScale(scale, scale));
            return result;
        }
    }
}
