using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Colorspace;
using iText.Kernel.Pdf.Function;
using iText.Kernel.Pdf.Layer;
using iText.Kernel.Pdf.Xobject;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using System.IO;
using System;
using System.Linq;

namespace Vinyl.Maker.Tools.PdfTools
{
    /// <summary>
    /// Service pour la création de PDF vectoriels avec images et contours de découpe
    /// </summary>
    public static partial class PdfTools
    {
        /// <summary>
        /// Génère un PDF où le visuel de la première page du PDF source est répété en grille,
        /// collé-collé (sans marges), selon la largeur cible en pouces. Les items/quantités
        /// déterminent le nombre total de répétitions. Toutes les sources doivent avoir le même format.
        /// </summary>
        public static void AutoLayout(IEnumerable<LayoutItem> items, string outputPath, int pdfWidthInInch)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var list = items.ToList();
            if (list.Count == 0) throw new ArgumentException("Aucun item fourni.", nameof(items));

            int totalCopies = list.Sum(i => Math.Max(0, i.Quantity));
            if (totalCopies <= 0)
                throw new ArgumentException("La somme des quantités est 0.", nameof(items));

            var suffixedOutputPath = AppendQuantitySuffix(outputPath, totalCopies);
            using var fs = new FileStream(suffixedOutputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            AutoLayout(list, fs, pdfWidthInInch);
        }
        /// <summary>
        /// Aggrandit le PDF en ajoutant des marges blanches (padding) autour de chaque page.
        /// Le padding est en points PDF (1 pt = 1/72 po).
        /// </summary>
        /// <param name="pdfPath">Chemin du PDF source</param>
        /// <param name="outputPath">Chemin du PDF de sortie</param>
        /// <param name="padding">Padding uniforme (points) ajouté sur chaque côté</param>
        public static void AddPadding(string pdfPath, string outputPath, int padding)
        {
            if (string.IsNullOrWhiteSpace(pdfPath))
                throw new ArgumentNullException(nameof(pdfPath));
            if (!File.Exists(pdfPath))
                throw new FileNotFoundException($"Le PDF source n'a pas été trouvé : {pdfPath}");
            if (string.IsNullOrWhiteSpace(outputPath))
                throw new ArgumentNullException(nameof(outputPath));
            if (padding < 0)
                throw new ArgumentOutOfRangeException(nameof(padding), "Le padding doit être >= 0.");

            using var reader = new PdfReader(pdfPath);
            using var srcDoc = new PdfDocument(reader);

            // Écrit toujours dans un nouveau fichier
            using var writer = new PdfWriter(outputPath);
            using var dstDoc = new PdfDocument(writer);

            // Copier quelques métadonnées de base (facultatif)
            var srcInfo = srcDoc.GetDocumentInfo();
            var dstInfo = dstDoc.GetDocumentInfo();
            if (!string.IsNullOrEmpty(srcInfo.GetTitle())) dstInfo.SetTitle(srcInfo.GetTitle());
            if (!string.IsNullOrEmpty(srcInfo.GetAuthor())) dstInfo.SetAuthor(srcInfo.GetAuthor());
            if (!string.IsNullOrEmpty(srcInfo.GetSubject())) dstInfo.SetSubject(srcInfo.GetSubject());
            if (!string.IsNullOrEmpty(srcInfo.GetKeywords())) dstInfo.SetKeywords(srcInfo.GetKeywords());
            if (!string.IsNullOrEmpty(srcInfo.GetCreator())) dstInfo.SetCreator(srcInfo.GetCreator());

            int pageCount = srcDoc.GetNumberOfPages();

            for (int i = 1; i <= pageCount; i++)
            {
                var srcPage = srcDoc.GetPage(i);

                // Taille de page source (sans rotation) — si vous devez honorer la rotation,
                // utilisez GetPageSizeWithRotation(). Ici on place le contenu tel quel.
                var srcSize = srcPage.GetPageSize();
                float newW = srcSize.GetWidth() + 2 * padding;
                float newH = srcSize.GetHeight() + 2 * padding;

                // Nouvelle page avec la taille agrandie
                var dstPage = dstDoc.AddNewPage(new PageSize(newW, newH));
                var canvas = new PdfCanvas(dstPage);

                // Fond blanc (les pages PDF sont transparentes par défaut)
                var white = new DeviceRgb(1f, 1f, 1f);
                canvas.SaveState();
                canvas.SetFillColor(white);
                canvas.Rectangle(0, 0, newW, newH);
                canvas.Fill();
                canvas.RestoreState();

                // Copier la page source comme XObject et la placer avec un offset = padding
                var xobj = srcPage.CopyAsFormXObject(dstDoc);
                canvas.AddXObjectAt(xobj, padding, padding);

                // Libérer le canvas de la page courante
                canvas.Release();

                // Trace console non bloquant
                try
                {
                    Console.Write("\r" + new string(' ', Math.Max(0, Console.WindowWidth - 1)) + "\r");
                    Console.WriteLine($"Page {i}/{pageCount} traitée (padding {padding} pt).");
                }
                catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Crée un layout en grille 5×2 à partir d'un PDF existant (sans contour de découpe)
        /// </summary>
        /// <param name="sourcePdfPath">Chemin vers le PDF source</param>
        /// <param name="outputPath">Chemin de sortie du PDF layout</param>
        /// <param name="columns">Nombre de colonnes (défaut: 5)</param>
        /// <param name="rows">Nombre de lignes (défaut: 2)</param>
        public enum RotationMode { None, Deg90 }

        public static void AutoLayout(IEnumerable<LayoutItem> items, Stream outputStream, int pdfWidthInInch, RotationMode rotation = RotationMode.None)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var list = items.ToList();
            if (list.Count == 0) throw new ArgumentException("Aucun item fourni.", nameof(items));

            var sourcePdfPath = list.First().Source;
            if (string.IsNullOrWhiteSpace(sourcePdfPath))
                throw new ArgumentException("Le chemin du PDF source est vide.");
            if (!File.Exists(sourcePdfPath))
                throw new FileNotFoundException($"Le PDF source n'a pas été trouvé : {sourcePdfPath}");

            using var srcReader = new PdfReader(sourcePdfPath);
            using var sourcePdf = new PdfDocument(srcReader);
            var sourcePage = sourcePdf.GetPage(1);
            var sourcePageSize = sourcePage.GetPageSize();

            // Dimensions de la première page source (points et pouces)
            float srcWpt = sourcePageSize.GetWidth();
            float srcHpt = sourcePageSize.GetHeight();
            float srcWin = srcWpt / 72f;
            float srcHin = srcHpt / 72f;

            if (srcWin <= 0 || srcHin <= 0)
                throw new InvalidOperationException("La taille de la page source est invalide.");

            bool mode90 = rotation == RotationMode.Deg90;

            // === Dimensions EFFECTIVES d'un item après rotation ===
            // En pouces (pour déterminer combien entrent sur la largeur cible)
            float effItemWin = mode90 ? srcHin : srcWin;   // largeur utile = hauteur si 90°
            float effItemHin = mode90 ? srcWin : srcHin;   // hauteur utile = largeur si 90°
                                                           // En points (pour la grille et la mise à l’échelle)
            float cellWpt = mode90 ? srcHpt : srcWpt;
            float cellHpt = mode90 ? srcWpt : srcHpt;

            // === Colonnes en fonction de la largeur cible (en pouces) ===
            int columns = Math.Max(1, pdfWidthInInch / (int)Math.Ceiling(effItemWin)); // collé-collé
            int totalCopies = list.Sum(i => Math.Max(0, i.Quantity));
            if (totalCopies <= 0)
                throw new ArgumentException("La somme des quantités est 0.", nameof(items));

            int rows = Math.Max(1, (int)Math.Ceiling((double)totalCopies / columns));

            // === Marge fixe 2" tout autour ===
            float marginPt = 2f * 72f;

            // Zone utile (grille, sans marges)
            float gridW = cellWpt * columns;
            float gridH = cellHpt * rows;

            // Taille de page = grille + marges
            float pageW = gridW + 2 * marginPt;
            float pageH = gridH + 2 * marginPt;

            // Ne pas fermer le stream fourni par l'appelant
            using var writer = new PdfWriter(outputStream, new WriterProperties());
            using var outputPdf = new PdfDocument(writer);

            var outputPage = outputPdf.AddNewPage(new PageSize(pageW, pageH));
            var canvas = new PdfCanvas(outputPage);

            // Cache des XObjects par source
            var xobjectCache = new Dictionary<string, (PdfFormXObject XObj, float SrcW, float SrcH)>(StringComparer.OrdinalIgnoreCase);

            int placed = 0;
            using var enumerator = ExpandByQuantity(list).GetEnumerator();

            for (int row = 0; row < rows && placed < totalCopies; row++)
            {
                // Combien d'items dans cette rangée (pour centrer la dernière si incomplète)
                int remaining = totalCopies - row * columns;
                int countThisRow = Math.Min(columns, Math.Max(0, remaining));

                // Offset horizontal pour centrer la rangée si incomplète
                float rowOffsetX = (countThisRow < columns)
                    ? ((columns - countThisRow) * cellWpt) / 2f
                    : 0f;

                for (int col = 0; col < columns && placed < totalCopies; col++)
                {
                    if (!enumerator.MoveNext()) break;

                    var srcPath = enumerator.Current.Source;
                    if (!xobjectCache.TryGetValue(srcPath, out var cached))
                    {
                        using var r = new PdfReader(srcPath);
                        using var srcDoc = new PdfDocument(r);
                        var pg = srcDoc.GetPage(1);
                        var sz = pg.GetPageSize();
                        var xo = ExtractFormObjectFromPage(pg, outputPdf);
                        cached = (xo, sz.GetWidth(), sz.GetHeight());
                        xobjectCache[srcPath] = cached;
                    }

                    // Position dans la zone utile + marge + centrage éventuel
                    float x = marginPt + rowOffsetX + col * cellWpt;
                    float y = marginPt + (rows - 1 - row) * cellHpt;

                    // Échelle pour faire entrer la page source dans la cellule
                    // (collé-collé : 1:1 si même format; sinon ajustement)
                    float effW = mode90 ? cached.SrcH : cached.SrcW; // largeur utile à remplir (en points)
                    float effH = mode90 ? cached.SrcW : cached.SrcH; // hauteur utile à remplir (en points)
                    float scaleX = cellWpt / effW;
                    float scaleY = cellHpt / effH;

                    canvas.SaveState();

                    if (!mode90)
                    {
                        // Pas de rotation
                        canvas.ConcatMatrix(scaleX, 0, 0, scaleY, x, y);
                    }
                    else
                    {
                        // Rotation 90° anti-horaire + translation
                        // Matrice:
                        // [ a  c  e ] = [ 0  -scaleX  x + cellWpt ]
                        // [ b  d  f ]   [ scaleY  0    y          ]
                        canvas.ConcatMatrix(
                            0,             // a
                            scaleY,        // b
                            -scaleX,       // c
                            0,             // d
                            x + cellWpt,   // e
                            y              // f
                        );
                    }

                    canvas.AddXObjectAt(cached.XObj, 0, 0);
                    canvas.RestoreState();

                    placed++;

                    try
                    {
                        Console.Write("\r" + new string(' ', Math.Max(0, Console.WindowWidth - 1)) + "\r");
                        Console.WriteLine($"Placed {placed}/{totalCopies} - {System.IO.Path.GetFileName(srcPath)}");
                    }
                    catch { }
                }
            }

            // Lignes de coupe à l'INTÉRIEUR de la zone utile
            AddCutLinesBetweenRows_WithMargin(canvas, gridW, gridH, rows, cellHpt, marginPt);
            AddCutLinesBetweenColumns_WithMargin(canvas, gridW, gridH, columns, cellWpt, marginPt);
            AddOuterCutLines_WithMargin(canvas, gridW, gridH, marginPt);
        }

        private static void AddCutLinesBetweenRows_WithMargin(PdfCanvas canvas, float gridWidth, float gridHeight, int rows, float cellHeight, float marginPt)
        {
            if (rows <= 1) return;
            var red = new DeviceRgb(1f, 0f, 0f);
            canvas.SetStrokeColor(red);
            canvas.SetLineWidth(0.1f);
            float overflow = 5f;

            for (int i = 1; i < rows; i++)
            {
                float y = marginPt + i * cellHeight;
                canvas.MoveTo(marginPt - overflow, y);
                canvas.LineTo(marginPt + gridWidth + overflow, y);
                canvas.Stroke();
            }
        }

        private static void AddOuterCutLines_WithMargin(PdfCanvas canvas, float gridWidth, float gridHeight, float marginPt)
        {
            var red = new DeviceRgb(1f, 0f, 0f);
            canvas.SetStrokeColor(red);
            canvas.SetLineWidth(0.1f);

            float overflow = 5f;

            // Bas
            float yBottom = marginPt;
            canvas.MoveTo(marginPt - overflow, yBottom);
            canvas.LineTo(marginPt + gridWidth + overflow, yBottom);
            canvas.Stroke();

            // Haut
            float yTop = marginPt + gridHeight;
            canvas.MoveTo(marginPt - overflow, yTop);
            canvas.LineTo(marginPt + gridWidth + overflow, yTop);
            canvas.Stroke();

            // Gauche
            float xLeft = marginPt;
            canvas.MoveTo(xLeft, marginPt - overflow);
            canvas.LineTo(xLeft, marginPt + gridHeight + overflow);
            canvas.Stroke();

            // Droite
            float xRight = marginPt + gridWidth;
            canvas.MoveTo(xRight, marginPt - overflow);
            canvas.LineTo(xRight, marginPt + gridHeight + overflow);
            canvas.Stroke();
        }


        private static void AddCutLinesBetweenColumns_WithMargin(PdfCanvas canvas, float gridWidth, float gridHeight, int columns, float cellWidth, float marginPt)
        {
            if (columns <= 1) return;
            var red = new DeviceRgb(1f, 0f, 0f);
            canvas.SetStrokeColor(red);
            canvas.SetLineWidth(0.1f);
            float overflow = 5f;

            for (int i = 1; i < columns; i++)
            {
                float x = marginPt + i * cellWidth;
                canvas.MoveTo(x, marginPt - overflow);
                canvas.LineTo(x, marginPt + gridHeight + overflow);
                canvas.Stroke();
            }
        }


        public record struct LayoutItem(string Source, int Quantity);

        /// <summary>
        /// Déplie les items selon leur quantité, sans charger les PDF (seulement des placeholders).
        /// </summary>
        private static IEnumerable<LayoutItem> ExpandByQuantity(IEnumerable<LayoutItem> items)
        {
            foreach (var it in items)
            {
                int q = Math.Max(0, it.Quantity);
                for (int i = 0; i < q; i++)
                    yield return it;
            }
        }
        private static void AddCutLinesBetweenRows(PdfCanvas canvas, float gridWidth, float gridHeight, int rows, float cellHeight, float marginPt)
        {
            if (rows <= 1) return;
            var red = new DeviceRgb(1f, 0f, 0f);
            canvas.SetStrokeColor(red);
            canvas.SetLineWidth(0.1f);

            float overflowOffset = 5f;

            for (int i = 1; i < rows; i++)
            {
                float y = marginPt + i * cellHeight;
                canvas.MoveTo(marginPt - overflowOffset, y);
                canvas.LineTo(marginPt + gridWidth + overflowOffset, y);
                canvas.Stroke();
            }
        }

        private static void AddCutLinesBetweenColumns(PdfCanvas canvas, float gridWidth, float gridHeight, int columns, float cellWidth, float marginPt)
        {
            if (columns <= 1) return;
            var red = new DeviceRgb(1f, 0f, 0f);
            canvas.SetStrokeColor(red);
            canvas.SetLineWidth(0.1f);

            float overflowOffset = 5f;

            for (int i = 1; i < columns; i++)
            {
                float x = marginPt + i * cellWidth;
                canvas.MoveTo(x, marginPt - overflowOffset);
                canvas.LineTo(x, marginPt + gridHeight + overflowOffset);
                canvas.Stroke();
            }
        }


        /// <summary>
        /// Extrait seulement le contenu du calque (sans le contour de découpe) d'une page PDF
        /// </summary>
        private static PdfFormXObject ExtractFormObjectFromPage(PdfPage sourcePage, PdfDocument targetDocument)
        {
            // Créer un XObject temporaire pour extraire le contenu
            var tempXObject = sourcePage.CopyAsFormXObject(targetDocument);

            // Créer une page temporaire pour filtrer le contenu
            var tempPageSize = sourcePage.GetPageSize();
            var tempPage = targetDocument.AddNewPage(new PageSize(tempPageSize));
            var tempCanvas = new PdfCanvas(tempPage);

            // Copier le contenu en filtrant les calques
            tempCanvas.AddXObjectAt(tempXObject, 0, 0);

            // Créer un nouveau XObject à partir de la page filtrée
            var contentXObject = tempPage.CopyAsFormXObject(targetDocument);

            // Supprimer la page temporaire
            targetDocument.RemovePage(targetDocument.GetNumberOfPages());

            return contentXObject;
        }

        private static string AppendQuantitySuffix(string outputPath, int totalCopies)
        {
            var dir = System.IO.Path.GetDirectoryName(outputPath);
            var name = System.IO.Path.GetFileNameWithoutExtension(outputPath);
            var ext = System.IO.Path.GetExtension(outputPath);
            var suffixed = string.IsNullOrWhiteSpace(name) ? $"x{totalCopies}" : $"{name}-x{totalCopies}";
            return string.IsNullOrEmpty(dir)
                ? suffixed + ext
                : System.IO.Path.Combine(dir, suffixed + ext);
        }
    }
}