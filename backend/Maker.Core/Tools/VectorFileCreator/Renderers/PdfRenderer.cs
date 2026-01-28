using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using SkiaSharp;
using Vinyl.Maker.Tools.PdfCuts;
using Vinyl.Maker.Tools.PdfTools;
using Vinyl.Maker.Tools.VectorFileCreator.Models;
using Vinyl.Maker.Tools.VectorFileCreator.Utils;

namespace Vinyl.Maker.Tools.VectorFileCreator.Renderers
{
    /// <summary>
    /// Renderer PDF vectoriel avec iText7.
    /// Produit le même résultat que SkiaRenderer mais en vectoriel.
    /// Toutes les dimensions du Document sont en mm → converties en points PDF (1 pt = 1/72 inch).
    /// </summary>
    public class PdfRenderer
    {
        /// <summary>Couleur de fond de la feuille (null = pas de fond)</summary>
        public SKColor? SheetColor { get; set; } = new SKColor(255, 255, 255);

        /// <summary>
        /// Génère un PDF et retourne un MemoryStream (Position=0).
        /// </summary>
        /// <param name="doc">Document à rendre (dimensions en mm)</param>
        public MemoryStream ToPdfStream(Document doc)
        {
            ArgumentNullException.ThrowIfNull(doc);

            var ms = new MemoryStream();

            using (var writer = new PdfWriter(ms, new WriterProperties().SetFullCompressionMode(true)))
            {
                writer.SetCloseStream(false); // Ne pas fermer le MemoryStream

                using var pdfDoc = new PdfDocument(writer);

                // Taille page en points (mm → points)
                float pageWidthPt = MmToPoints(doc.Width);
                float pageHeightPt = MmToPoints(doc.Height);
                var pageSize = new PageSize(pageWidthPt, pageHeightPt);

                var page = pdfDoc.AddNewPage(pageSize);
                var canvas = new PdfCanvas(page);

                Render(canvas, doc, pageWidthPt, pageHeightPt);
            }

            ms.Position = 0;
            return ms;
        }

        /// <summary>
        /// Render le document sur un PdfCanvas existant.
        /// </summary>
        /// <param name="canvas">Canvas PDF</param>
        /// <param name="doc">Document (mm)</param>
        /// <param name="pageWidthPt">Largeur page en points</param>
        /// <param name="pageHeightPt">Hauteur page en points</param>
        public void Render(PdfCanvas canvas, Document doc, float pageWidthPt, float pageHeightPt)
        {
            ArgumentNullException.ThrowIfNull(canvas);
            ArgumentNullException.ThrowIfNull(doc);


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
                            DrawArtwork(canvas, art, pageHeightPt);
                            break;

                        case CutLineItem cut:
                            DrawCutLines(canvas, cut, pageHeightPt);
                            break;

                        case OposMarkItem oposMark:
                            DrawOposMark(canvas, oposMark, pageHeightPt);
                            break;

                        case OposBarItem oposBar:
                            DrawOposBar(canvas, oposBar, pageHeightPt);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Dessine un ArtworkItem avec toutes ses instances.
        /// </summary>
        private static void DrawArtwork(PdfCanvas canvas, ArtworkItem art, float pageHeightPt)
        {
            // Si c'est un PdfItem, dessiner le contenu vectoriel du PDF
            if (art is PdfItem pdfItem && pdfItem.PdfDocument != null)
            {
                DrawPdfContent(canvas, pdfItem, pageHeightPt);
                return;
            }

            if (art.Preview?.Bitmap == null) return;

            // Encode le bitmap en PNG pour iText
            using var pngStream = new MemoryStream();
            art.Preview.Bitmap.Encode(pngStream, SKEncodedImageFormat.Png, 100);
            pngStream.Position = 0;

            var imageData = ImageDataFactory.Create(pngStream.ToArray());

            // Taille de l'image source en pixels (= points dans iText, 1px = 1pt)
            float imageWidthPx = imageData.GetWidth();
            float imageHeightPx = imageData.GetHeight();

            // Dimensions cibles en points (mm → points)
            float targetWidthPt = MmToPoints(art.LocalBounds.Width);
            float targetHeightPt = MmToPoints(art.LocalBounds.Height);

            // Scale pour redimensionner l'image à la taille cible
            float scaleX = targetWidthPt / imageWidthPx;
            float scaleY = targetHeightPt / imageHeightPx;

            if (art.Instances.Count == 0)
            {
                // Pas d'instances → dessine une seule fois avec la transform de l'item
                var (x, y) = GetPositionFromMatrix(art.Transform, pageHeightPt, targetHeightPt);
                DrawImage(canvas, imageData, x, y, scaleX, scaleY);
            }
            else
            {
                // Dessine chaque instance
                foreach (var instanceMatrix in art.Instances)
                {
                    // Combine les transforms: item.Transform * instanceMatrix
                    var combined = CombineMatrices(art.Transform, instanceMatrix);
                    var (x, y) = GetPositionFromMatrix(combined, pageHeightPt, targetHeightPt);
                    DrawImage(canvas, imageData, x, y, scaleX, scaleY);
                }
            }
        }

        /// <summary>
        /// Crée un FormXObject à partir d'une page source en utilisant une page temporaire.
        /// Cela garantit que toutes les ressources sont correctement copiées sans références croisées.
        /// </summary>
        private static iText.Kernel.Pdf.Xobject.PdfFormXObject CreateFormXObjectFromPage(PdfPage sourcePage, PdfDocument targetDocument)
        {
            // Créer un XObject temporaire pour extraire le contenu
            var tempXObject = sourcePage.CopyAsFormXObject(targetDocument);

            // Créer une page temporaire dans le document cible
            var tempPageSize = sourcePage.GetPageSize();
            var tempPage = targetDocument.AddNewPage(new PageSize(tempPageSize));
            var tempCanvas = new PdfCanvas(tempPage);

            // Copier le contenu sur la page temporaire
            tempCanvas.AddXObjectAt(tempXObject, 0, 0);
            tempCanvas.Release(); // Libérer le canvas

            // Créer un nouveau XObject à partir de la page temporaire
            // Cela garantit que toutes les ressources sont dans le bon document
            var contentXObject = tempPage.CopyAsFormXObject(targetDocument);

            // Supprimer la page temporaire
            targetDocument.RemovePage(targetDocument.GetNumberOfPages());

            return contentXObject;
        }

        /// <summary>
        /// Dessine le contenu vectoriel d'un PdfItem.
        /// </summary>
        private static void DrawPdfContent(PdfCanvas canvas, PdfItem pdfItem, float pageHeightPt)
        {
            var srcPdf = pdfItem.PdfDocument;
            var srcPage = srcPdf.GetFirstPage();
            var srcPageSize = srcPage.GetPageSize();
            var targetDoc = canvas.GetDocument();

            // Dimensions source en points
            float srcWidthPt = srcPageSize.GetWidth();
            float srcHeightPt = srcPageSize.GetHeight();

            // Dimensions cibles en points (depuis LocalBounds en mm)
            float targetWidthPt = MmToPoints(pdfItem.LocalBounds.Width);
            float targetHeightPt = MmToPoints(pdfItem.LocalBounds.Height);

            // Scale pour adapter le PDF source à la taille cible
            float scaleX = targetWidthPt / srcWidthPt;
            float scaleY = targetHeightPt / srcHeightPt;

            // Créer un FormXObject en utilisant la méthode qui évite les références croisées
            var formXObject = CreateFormXObjectFromPage(srcPage, targetDoc);

            if (pdfItem.Instances.Count == 0)
            {
                // Pas d'instances → dessine une seule fois avec la transform de l'item
                var (x, y) = GetPositionFromMatrix(pdfItem.Transform, pageHeightPt, targetHeightPt);
                DrawFormXObject(canvas, formXObject, x, y, scaleX, scaleY);
            }
            else
            {
                // Dessine chaque instance en réutilisant le même FormXObject
                // (il est déjà complètement copié dans le document cible)
                foreach (var instanceMatrix in pdfItem.Instances)
                {
                    var combined = CombineMatrices(pdfItem.Transform, instanceMatrix);
                    var (x, y) = GetPositionFromMatrix(combined, pageHeightPt, targetHeightPt);
                    DrawFormXObject(canvas, formXObject, x, y, scaleX, scaleY);
                }
            }
        }

        /// <summary>
        /// Dessine un FormXObject (page PDF importée) à la position spécifiée.
        /// </summary>
        private static void DrawFormXObject(PdfCanvas canvas, iText.Kernel.Pdf.Xobject.PdfFormXObject formXObject, float x, float y, float scaleX, float scaleY)
        {
            canvas.SaveState();

            // Matrice de transformation: scale + translation
            canvas.ConcatMatrix(scaleX, 0, 0, scaleY, x, y);
            canvas.AddXObjectAt(formXObject, 0, 0);

            canvas.RestoreState();
        }

        /// <summary>
        /// Dessine une image à la position spécifiée avec le scale donné.
        /// </summary>
        /// <param name="canvas">Canvas PDF</param>
        /// <param name="imageData">Données de l'image</param>
        /// <param name="x">Position X en points (coin bas-gauche)</param>
        /// <param name="y">Position Y en points (coin bas-gauche)</param>
        /// <param name="scaleX">Scale horizontal (targetWidth / imageWidth)</param>
        /// <param name="scaleY">Scale vertical (targetHeight / imageHeight)</param>
        private static void DrawImage(PdfCanvas canvas, ImageData imageData, float x, float y, float scaleX, float scaleY)
        {
            canvas.SaveState();

            // Matrice de transformation: scale + translation
            // ConcatMatrix(a, b, c, d, e, f) = | a  b  0 |
            //                                  | c  d  0 |
            //                                  | e  f  1 |
            // a = scaleX, d = scaleY, e = translateX, f = translateY
            canvas.ConcatMatrix(scaleX, 0, 0, scaleY, x, y);
            canvas.AddImageAt(imageData, 0, 0, false);

            canvas.RestoreState();
        }

        /// <summary>
        /// Dessine un OposMarkItem (carré noir CMYK 100%).
        /// </summary>
        private static void DrawOposMark(PdfCanvas canvas, OposMarkItem mark, float pageHeightPt)
        {
            canvas.SaveState();

            // OPOS marks sont en noir CMYK 100% (K=100%)
            canvas.SetFillColor(new DeviceCmyk(0, 0, 0, 100));

            // Position en points
            float sizePt = MmToPoints(mark.SizeMm);
            var (x, y) = GetPositionFromMatrix(mark.Transform, pageHeightPt, sizePt);

            canvas.Rectangle(x, y, sizePt, sizePt);
            canvas.Fill();

            canvas.RestoreState();
        }

        /// <summary>
        /// Dessine un OposBarItem (barre horizontale noire CMYK 100%).
        /// </summary>
        private static void DrawOposBar(PdfCanvas canvas, OposBarItem bar, float pageHeightPt)
        {
            canvas.SaveState();

            // OPOS bars sont en noir CMYK 100% (K=100%)
            canvas.SetFillColor(new DeviceCmyk(0, 0, 0, 100));

            // Position et dimensions en points
            float widthPt = MmToPoints(bar.WidthMm);
            float heightPt = MmToPoints(bar.HeightMm);
            var (x, y) = GetPositionFromMatrix(bar.Transform, pageHeightPt, heightPt);

            canvas.Rectangle(x, y, widthPt, heightPt);
            canvas.Fill();

            canvas.RestoreState();
        }

        /// <summary>
        /// Dessine un CutLineItem.
        /// </summary>
        private static void DrawCutLines(PdfCanvas canvas, CutLineItem cut, float pageHeightPt)
        {
            if (cut.Path == null || cut.Path.IsEmpty) return;

            canvas.SaveState();

            // Style
            var c = cut.Style.Color;
            var targetDoc = canvas.GetDocument();

            if (c == SKColors.Magenta)
            {
                // Créer un nouveau Separation pour ce document pour éviter les références croisées
                var separationColorSpace = PdfColorTool.CreateCmykColorSpace(
                    MimakiConstants.CutContourKiss, 0, 1, 0, 0);
                canvas.SetStrokeColor(new Separation(separationColorSpace, 1)); // <-- flex, pas kiss
            }
            else if (c == SKColors.Red)
            {
                // Créer un nouveau Separation pour ce document pour éviter les références croisées
                var separationColorSpace = PdfColorTool.CreateCmykColorSpace(
                    MimakiConstants.CutContourFlex, 0, 1, 1, 0);
                canvas.SetStrokeColor(new Separation(separationColorSpace, 1));
            }
            else
            {
                canvas.SetStrokeColor(new DeviceRgb(c.Red, c.Green, c.Blue));
            }

            canvas.SetLineWidth(MmToPoints(cut.Style.StrokeWidth));

            if (cut.Style.Dashed && cut.Style.DashPattern.Length > 0)
            {
                // Convertit le dash pattern en points
                var dashPt = cut.Style.DashPattern.Select(MmToPoints).ToArray();
                canvas.SetLineDash(dashPt, 0);
            }

            // Parcourt le path et dessine
            DrawSkiaPath(canvas, cut.Path, cut.Transform, pageHeightPt);
            canvas.Stroke();

            canvas.RestoreState();
        }

        /// <summary>
        /// Dessine un SKPath sur le PdfCanvas.
        /// </summary>
        private static void DrawSkiaPath(PdfCanvas canvas, SKPath path, SKMatrix transform, float pageHeightPt)
        {
            using var iterator = path.CreateIterator(false);
            var points = new SKPoint[4];

            SKPathVerb verb;
            while ((verb = iterator.Next(points)) != SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        {
                            var pt = TransformPoint(points[0], transform);
                            var (x, y) = ToPageCoords(pt, pageHeightPt);
                            canvas.MoveTo(x, y);
                        }
                        break;

                    case SKPathVerb.Line:
                        {
                            var pt = TransformPoint(points[1], transform);
                            var (x, y) = ToPageCoords(pt, pageHeightPt);
                            canvas.LineTo(x, y);
                        }
                        break;

                    case SKPathVerb.Quad:
                        {
                            // Quadratic → Cubic (iText n'a pas de quad natif)
                            var p1 = TransformPoint(points[1], transform);
                            var p2 = TransformPoint(points[2], transform);
                            var (x1, y1) = ToPageCoords(p1, pageHeightPt);
                            var (x2, y2) = ToPageCoords(p2, pageHeightPt);
                            // Approximation: utilise p1 comme les deux control points
                            canvas.CurveTo(x1, y1, x1, y1, x2, y2);
                        }
                        break;

                    case SKPathVerb.Cubic:
                        {
                            var p1 = TransformPoint(points[1], transform);
                            var p2 = TransformPoint(points[2], transform);
                            var p3 = TransformPoint(points[3], transform);
                            var (x1, y1) = ToPageCoords(p1, pageHeightPt);
                            var (x2, y2) = ToPageCoords(p2, pageHeightPt);
                            var (x3, y3) = ToPageCoords(p3, pageHeightPt);
                            canvas.CurveTo(x1, y1, x2, y2, x3, y3);
                        }
                        break;

                    case SKPathVerb.Close:
                        canvas.ClosePath();
                        break;
                }
            }
        }

        /// <summary>
        /// Transforme un point avec une matrice SKMatrix.
        /// </summary>
        private static SKPoint TransformPoint(SKPoint pt, SKMatrix matrix)
        {
            return matrix.MapPoint(pt);
        }

        /// <summary>
        /// Convertit les coordonnées mm (origine top-left) → points PDF (origine bottom-left).
        /// </summary>
        private static (float x, float y) ToPageCoords(SKPoint ptMm, float pageHeightPt)
        {
            float x = MmToPoints(ptMm.X);
            float y = pageHeightPt - MmToPoints(ptMm.Y); // Flip Y
            return (x, y);
        }

        /// <summary>
        /// Extrait la position (translation) d'une matrice et convertit en coordonnées PDF.
        /// </summary>
        private static (float x, float y) GetPositionFromMatrix(SKMatrix matrix, float pageHeightPt, float itemHeightPt)
        {
            // La matrice contient TransX/TransY en mm (origine top-left)
            float xPt = MmToPoints(matrix.TransX);
            float yPt = MmToPoints(matrix.TransY);

            // PDF: origine bottom-left, donc on flip Y
            // Position Y = pageHeight - (yMm + itemHeight) en points
            float yFlipped = pageHeightPt - yPt - itemHeightPt;

            return (xPt, yFlipped);
        }

        /// <summary>
        /// Combine deux matrices: result = a * b (b appliqué après a).
        /// </summary>
        private static SKMatrix CombineMatrices(SKMatrix a, SKMatrix b)
        {
            return a.PreConcat(b);
        }

        /// <summary>
        /// Convertit mm en points PDF.
        /// 1 point = 1/72 inch, 1 inch = 25.4 mm
        /// </summary>
        private static float MmToPoints(float mm) => mm * 72f / 25.4f;
    }
}
