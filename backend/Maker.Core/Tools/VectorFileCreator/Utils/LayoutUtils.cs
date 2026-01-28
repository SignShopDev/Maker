using SkiaSharp;
using Vinyl.Maker.Tools.VectorFileCreator.Models;

namespace Vinyl.Maker.Tools.VectorFileCreator.Utils
{
    /// <summary>
    /// Type de contenu d'un LayoutItem.
    /// </summary>
    public enum LayoutItemType
    {
        /// <summary>Image PNG (thumbnail/preview)</summary>
        Png,
        /// <summary>Document PDF vectoriel</summary>
        Pdf
    }

    /// <summary>
    /// Représente un item à placer dans le layout.
    /// Peut être soit un PNG (thumbnail) soit un PDF (vectoriel).
    /// </summary>
    public sealed record LayoutItem
    {
        /// <summary>Type de contenu (PNG ou PDF)</summary>
        public LayoutItemType ItemType { get; init; }

        /// <summary>Stream du contenu (PNG ou PDF selon ItemType)</summary>
        public Stream ContentStream { get; init; } = null!;

        /// <summary>Largeur de l'item en mm</summary>
        public float WidthMm { get; init; }

        /// <summary>Hauteur de l'item en mm</summary>
        public float HeightMm { get; init; }

        /// <summary>Nombre d'instances à placer</summary>
        public int Quantity { get; init; }

        /// <summary>Nom de l'item (optionnel, pour identification)</summary>
        public string Name { get; init; } = "";

        /// <summary>ID source (ex: chemin du fichier original)</summary>
        public string SourceId { get; init; } = "";

        /// <summary>
        /// Crée un LayoutItem à partir d'un PNG thumbnail.
        /// </summary>
        public static LayoutItem FromPng(Stream pngStream, float widthMm, float heightMm, int quantity, string name = "", string sourceId = "")
        {
            return new LayoutItem
            {
                ItemType = LayoutItemType.Png,
                ContentStream = pngStream,
                WidthMm = widthMm,
                HeightMm = heightMm,
                Quantity = quantity,
                Name = name,
                SourceId = sourceId
            };
        }

        /// <summary>
        /// Crée un LayoutItem à partir d'un PDF.
        /// Les dimensions sont extraites automatiquement du PDF.
        /// </summary>
        public static LayoutItem FromPdf(Stream pdfStream, int quantity, string name = "", string sourceId = "")
        {
            // Extraire les dimensions du PDF
            var (widthMm, heightMm) = GetPdfDimensions(pdfStream);

            return new LayoutItem
            {
                ItemType = LayoutItemType.Pdf,
                ContentStream = pdfStream,
                WidthMm = widthMm,
                HeightMm = heightMm,
                Quantity = quantity,
                Name = name,
                SourceId = sourceId
            };
        }

        /// <summary>
        /// Crée un LayoutItem à partir d'un PDF avec dimensions spécifiées manuellement.
        /// </summary>
        public static LayoutItem FromPdf(Stream pdfStream, float widthMm, float heightMm, int quantity, string name = "", string sourceId = "")
        {
            return new LayoutItem
            {
                ItemType = LayoutItemType.Pdf,
                ContentStream = pdfStream,
                WidthMm = widthMm,
                HeightMm = heightMm,
                Quantity = quantity,
                Name = name,
                SourceId = sourceId
            };
        }

        private static (float widthMm, float heightMm) GetPdfDimensions(Stream pdfStream)
        {
            if (pdfStream.CanSeek)
                pdfStream.Position = 0;

            using var reader = new iText.Kernel.Pdf.PdfReader(pdfStream);
            reader.SetCloseStream(false);

            using var pdfDoc = new iText.Kernel.Pdf.PdfDocument(reader);
            var page = pdfDoc.GetFirstPage();
            var pageSize = page.GetPageSize();

            // Points to mm: 1 pt = 1/72 inch, 1 inch = 25.4 mm
            float widthMm = pageSize.GetWidth() * 25.4f / 72f;
            float heightMm = pageSize.GetHeight() * 25.4f / 72f;

            return (widthMm, heightMm);
        }
    }

    /// <summary>
    /// Options pour le layout maker.
    /// </summary>
    public sealed class LayoutOptions
    {
        /// <summary>Largeur de la feuille en mm</summary>
        public float SheetWidthMm { get; init; } = 300f;

        /// <summary>Marge autour de la feuille en mm</summary>
        public float MarginMm { get; init; } = 10f;

        /// <summary>
        /// Marge autour de chaque item en mm (espace entre l'item et sa cut line).
        /// L'espacement réel entre deux items sera 2 × cette valeur.
        /// </summary>
        public float SpacingMm { get; init; } = 5f;

        /// <summary>DPI pour les previews</summary>
        public float PreviewDpi { get; init; } = 96f;

        /// <summary>
        /// Activer les lignes de coupe.
        /// PRÉCONDITION: Tous les items doivent avoir les mêmes dimensions.
        /// </summary>
        public bool EnableCutLines { get; init; } = false;

        /// <summary>
        /// Dépassement des lignes de coupe sur les côtés (en mm).
        /// Les lignes dépasseront de cette valeur à gauche/droite (horizontales) 
        /// et en haut/bas (verticales).
        /// </summary>
        public float CutLineOverhangMm { get; init; } = 2f;

        /// <summary>Style des lignes de coupe</summary>
        public CutStyle CutLineStyle { get; init; } = new CutStyle
        {
            StrokeWidth = 0.1f,
            Color = SKColors.Red,
            Dashed = false
        };
    }

    /// <summary>
    /// Représente une row placée dans le layout (pour génération des cut lines).
    /// </summary>
    internal sealed record PlacedRow(
        float StartY,
        float EndY,
        float StartX,
        float EndX,
        List<float> ColumnXPositions);

    /// <summary>
    /// Crée un layout simple en grille (gauche->droite, puis nouvelle row).
    /// Hauteur infinie: le document s'étend verticalement autant que nécessaire.
    /// </summary>
    public sealed class SimpleLayoutMaker
    {
        /// <summary>
        /// Construit un Document avec tous les items placés en grille.
        /// </summary>
        /// <param name="items">Items à placer</param>
        /// <param name="options">Options du layout</param>
        /// <returns>Document avec le layer ARTWORK contenant tous les items</returns>
        public Document Build(IReadOnlyList<LayoutItem> items, LayoutOptions options)
        {
            ArgumentNullException.ThrowIfNull(items);
            ArgumentNullException.ThrowIfNull(options);

            if (options.SheetWidthMm <= 0)
                throw new ArgumentException("SheetWidthMm doit être > 0", nameof(options));

            // Validation précondition pour cut lines
            if (options.EnableCutLines)
                ValidateCutLinesPrecondition(items);

            var artworkLayer = new Layer { Name = "ARTWORK", Visible = true };
            var placedRows = new List<PlacedRow>();

            // Calcule les positions et la hauteur totale
            float totalHeight = PlaceItems(items, options, artworkLayer, placedRows);

            // Dimensions finales du document
            float docWidth = options.SheetWidthMm;
            float docHeight = totalHeight;

            // Si cut lines activées, redimensionner le document au contenu réel + spacing + overhangs + marges
            if (options.EnableCutLines && placedRows.Count > 0)
            {
                float overhang = options.CutLineOverhangMm;
                float margin = options.MarginMm;
                float spacing = options.SpacingMm; // Marge autour de chaque item

                // Calcule la largeur réelle utilisée par le contenu (items uniquement)
                float minX = placedRows.Min(r => r.StartX);
                float maxX = placedRows.Max(r => r.EndX);
                float contentWidth = maxX - minX;

                // Calcule la hauteur réelle utilisée par le contenu (items uniquement)
                float minY = placedRows.Min(r => r.StartY);
                float maxY = placedRows.Max(r => r.EndY);
                float contentHeight = maxY - minY;

                // Nouvelle taille du document = 2*margin + 2*overhang + 2*spacing + contenu
                // Layout: | margin | overhang | spacing | item | spacing | overhang | margin |
                docWidth = 2 * margin + 2 * overhang + 2 * spacing + contentWidth;
                docHeight = 2 * margin + 2 * overhang + 2 * spacing + contentHeight;

                // Décaler le contenu pour le positionner à margin + overhang + spacing
                float offsetX = margin + overhang + spacing - minX;
                float offsetY = margin + overhang + spacing - minY;

                // Décaler tous les artworks
                OffsetLayerItems(artworkLayer, offsetX, offsetY);

                // Décaler les infos des rows pour les cut lines
                OffsetPlacedRows(placedRows, offsetX, offsetY);
            }

            // Crée le document avec les dimensions calculées
            var doc = new Document
            {
                Width = docWidth,
                Height = docHeight,
                Units = Unit.Mm,
                PreviewDpi = options.PreviewDpi,
                
            };

            doc.Layers.Add(artworkLayer);

            // Génère les lignes de coupe si activées
            if (options.EnableCutLines && placedRows.Count > 0)
            {
                var cutLayer = new Layer { Name = "CUT_LINES", Visible = true };
                GenerateCutLines(placedRows, options, cutLayer);
                doc.Layers.Add(cutLayer);
            }

            return doc;
        }

        /// <summary>
        /// Décale tous les items d'un layer.
        /// </summary>
        private static void OffsetLayerItems(Layer layer, float offsetX, float offsetY)
        {
            var offsetMatrix = SKMatrix.CreateTranslation(offsetX, offsetY);

            foreach (var item in layer.Items)
            {
                if (item is ArtworkItem artwork)
                {
                    // Décaler chaque instance
                    for (int i = 0; i < artwork.Instances.Count; i++)
                    {
                        var original = artwork.Instances[i];
                        artwork.Instances[i] = SKMatrix.CreateTranslation(
                            original.TransX + offsetX,
                            original.TransY + offsetY
                        );
                    }
                }
            }
        }

        /// <summary>
        /// Décale les informations des rows placées.
        /// </summary>
        private static void OffsetPlacedRows(List<PlacedRow> rows, float offsetX, float offsetY)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var offsetColumns = row.ColumnXPositions.Select(x => x + offsetX).ToList();

                rows[i] = new PlacedRow(
                    StartY: row.StartY + offsetY,
                    EndY: row.EndY + offsetY,
                    StartX: row.StartX + offsetX,
                    EndX: row.EndX + offsetX,
                    ColumnXPositions: offsetColumns
                );
            }
        }

        /// <summary>
        /// Valide que tous les items ont les mêmes dimensions (précondition pour cut lines).
        /// </summary>
        private static void ValidateCutLinesPrecondition(IReadOnlyList<LayoutItem> items)
        {
            var validItems = items
                .Where(i => i != null && i.Quantity > 0 && i.WidthMm > 0 && i.HeightMm > 0)
                .ToList();

            if (validItems.Count == 0)
                return;

            var firstSize = (validItems[0].WidthMm, validItems[0].HeightMm);
            var differentSizes = validItems
                .Where(i => Math.Abs(i.WidthMm - firstSize.WidthMm) > 0.001f || 
                           Math.Abs(i.HeightMm - firstSize.HeightMm) > 0.001f)
                .Select(i => (i.WidthMm, i.HeightMm))
                .Distinct()
                .ToList();

            if (differentSizes.Count > 0)
            {
                var allSizes = new[] { firstSize }.Concat(differentSizes);
                throw new ArgumentException(
                    "Les lignes de coupe nécessitent que tous les items aient les mêmes dimensions. " +
                    $"Dimensions trouvées: {string.Join(", ", allSizes.Select(s => $"{s.Item1}x{s.Item2}mm"))}");
            }
        }

        /// <summary>
        /// Place tous les items dans le layer et retourne la hauteur totale utilisée.
        /// Collecte aussi les informations de placement pour les lignes de coupe.
        /// </summary>
        private float PlaceItems(IReadOnlyList<LayoutItem> items, LayoutOptions options, Layer layer, List<PlacedRow> placedRows)
        {
            float currentX = options.MarginMm;
            float currentY = options.MarginMm;
            float rowMaxHeight = 0f;
            float maxUsedY = options.MarginMm;

            float maxX = options.SheetWidthMm - options.MarginMm;

            // Tracking pour les cut lines
            float rowStartX = options.MarginMm;
            var currentRowColumns = new List<float>();

            foreach (var item in items)
            {
                if (item == null) continue;
                if (item.Quantity <= 0) continue;
                if (item.WidthMm <= 0 || item.HeightMm <= 0) continue;

                // Crée l'item approprié selon le type (PNG ou PDF)
                ArtworkItem artwork = CreateArtworkItem(item, options.PreviewDpi);

                // SpacingMm = marge autour de chaque item
                // L'espacement réel entre items = 2 * spacing (marge item1 + marge item2)
                float itemSpacing = 2 * options.SpacingMm;

                // Place les instances
                for (int i = 0; i < item.Quantity; i++)
                {
                    // Check si on dépasse la largeur -> nouvelle row
                    if (currentX + item.WidthMm > maxX && currentX > options.MarginMm)
                    {
                        // Sauvegarde la row précédente pour les cut lines
                        if (currentRowColumns.Count > 0)
                        {
                            float rowEndX = currentX - itemSpacing; // Dernière position X utilisée
                            placedRows.Add(new PlacedRow(
                                StartY: currentY,
                                EndY: currentY + rowMaxHeight,
                                StartX: rowStartX,
                                EndX: rowEndX,
                                ColumnXPositions: new List<float>(currentRowColumns)
                            ));
                        }

                        // Reset pour nouvelle row
                        currentX = options.MarginMm;
                        currentY += rowMaxHeight + itemSpacing;
                        rowMaxHeight = 0f;
                        rowStartX = options.MarginMm;
                        currentRowColumns.Clear();
                    }

                    // Enregistre la position X de cette colonne
                    currentRowColumns.Add(currentX);

                    // Place l'instance
                    artwork.Instances.Add(SKMatrix.CreateTranslation(currentX, currentY));

                    // Met à jour la position (espacement = 2 * marge)
                    currentX += item.WidthMm + itemSpacing;
                    rowMaxHeight = Math.Max(rowMaxHeight, item.HeightMm);
                    maxUsedY = Math.Max(maxUsedY, currentY + item.HeightMm);
                }

                layer.Items.Add(artwork);
            }

            // Sauvegarde la dernière row
            if (currentRowColumns.Count > 0)
            {
                float itemSpacing = 2 * options.SpacingMm;
                float rowEndX = currentX - itemSpacing;
                placedRows.Add(new PlacedRow(
                    StartY: currentY,
                    EndY: currentY + rowMaxHeight,
                    StartX: rowStartX,
                    EndX: rowEndX,
                    ColumnXPositions: new List<float>(currentRowColumns)
                ));
            }

            // Hauteur totale = dernière position Y + marge
            return maxUsedY + options.MarginMm;
        }

        /// <summary>
        /// Crée un ArtworkItem approprié selon le type de LayoutItem (PNG ou PDF).
        /// </summary>
        private static ArtworkItem CreateArtworkItem(LayoutItem item, float dpi)
        {
            string name = string.IsNullOrEmpty(item.Name) ? $"Item_{Guid.NewGuid():N}" : item.Name;

            if (item.ItemType == LayoutItemType.Pdf)
            {
                // Créer un PdfItem via la factory
                var pdfItem = PdfItemFactory.FromStream(item.ContentStream, name);
                pdfItem.SourceId = item.SourceId;
                // Mettre à jour LocalBounds avec les dimensions spécifiées (peut différer du PDF original)
                pdfItem.LocalBounds = new SKRect(0, 0, item.WidthMm, item.HeightMm);
                return pdfItem;
            }
            else
            {
                // Créer un ArtworkItem avec preview PNG
                PreviewBitmap? preview = LoadPngPreview(item.ContentStream, dpi, item.WidthMm, item.HeightMm);

                return new ArtworkItem
                {
                    Name = name,
                    SourceId = item.SourceId,
                    Visible = true,
                    LocalBounds = new SKRect(0, 0, item.WidthMm, item.HeightMm),
                    Transform = SKMatrix.CreateIdentity(),
                    Preview = preview
                };
            }
        }

        /// <summary>
        /// Charge le PreviewBitmap depuis un stream PNG.
        /// </summary>
        private static PreviewBitmap? LoadPngPreview(Stream? stream, float dpi, float widthMm, float heightMm)
        {
            if (stream == null || !stream.CanRead)
                return null;

            try
            {
                // Reset stream position si possible
                if (stream.CanSeek)
                    stream.Position = 0;

                return PreviewBitmap.FromPNG(
                    stream: stream,
                    dpi: dpi,
                    localBounds: new SKRect(0, 0, widthMm, heightMm)
                );
            }
            catch
            {
                // Si le décodage échoue, retourne null (l'item sera sans preview)
                return null;
            }
        }

        /// <summary>
        /// Génère les lignes de coupe avec dépassement (overhang) sur les côtés.
        /// Les cut lines passent à SpacingMm du bord de chaque item (marge autour de l'item).
        /// Les lignes sont partagées entre items adjacents.
        /// </summary>
        /// <param name="placedRows">Informations sur les rows placées (déjà décalées)</param>
        /// <param name="options">Options du layout</param>
        /// <param name="cutLayer">Layer où ajouter les lignes de coupe</param>
        private static void GenerateCutLines(List<PlacedRow> placedRows, LayoutOptions options, Layer cutLayer)
        {
            if (placedRows.Count == 0)
                return;

            float overhang = options.CutLineOverhangMm;
            float margin = options.SpacingMm; // Marge autour de chaque item

            // Calcule la largeur d'un item (tous identiques grâce à la précondition)
            float itemWidth = 0f;
            float itemSpacing = 2 * margin; // Espacement réel entre items
            if (placedRows[0].ColumnXPositions.Count >= 2)
            {
                itemWidth = placedRows[0].ColumnXPositions[1] - placedRows[0].ColumnXPositions[0] - itemSpacing;
            }
            else if (placedRows[0].ColumnXPositions.Count == 1)
            {
                itemWidth = placedRows[0].EndX - placedRows[0].StartX;
            }

            // === LIGNES HORIZONTALES ===
            // Les lignes passent à 'margin' du bord de chaque item
            var horizontalPath = new SKPath();
            var processedHorizontalY = new HashSet<float>();

            foreach (var row in placedRows)
            {
                // Cut lines décalées de 'margin' par rapport aux items
                // + overhang pour dépasser sur les côtés
                float lineStartX = row.StartX - margin - overhang;
                float lineEndX = row.EndX + margin + overhang;

                // Position Y des cut lines (avec marge autour des items)
                float topCutY = row.StartY - margin;
                float bottomCutY = row.EndY + margin;

                // Ligne du haut de la row (si pas déjà tracée)
                if (!processedHorizontalY.Contains(topCutY))
                {
                    horizontalPath.MoveTo(lineStartX, topCutY);
                    horizontalPath.LineTo(lineEndX, topCutY);
                    processedHorizontalY.Add(topCutY);
                }

                // Ligne du bas de la row
                if (!processedHorizontalY.Contains(bottomCutY))
                {
                    horizontalPath.MoveTo(lineStartX, bottomCutY);
                    horizontalPath.LineTo(lineEndX, bottomCutY);
                    processedHorizontalY.Add(bottomCutY);
                }
            }

            // === LIGNES VERTICALES ===
            // Les lignes passent à 'margin' du bord de chaque item (partagées entre items adjacents)
            // On collecte toutes les positions X uniques, puis on dessine des lignes sur toute la hauteur
            var verticalPath = new SKPath();
            var allVerticalX = new HashSet<float>();

            // Collecter toutes les positions X des cut lines
            foreach (var row in placedRows)
            {
                // Ligne avant le premier item de cette row
                allVerticalX.Add(row.StartX - margin);

                // Lignes après chaque item
                foreach (var colX in row.ColumnXPositions)
                {
                    allVerticalX.Add(colX + itemWidth + margin);
                }
            }

            // Calculer la hauteur totale (du haut de la première row au bas de la dernière)
            float topY = placedRows.Min(r => r.StartY) - margin - overhang;
            float bottomY = placedRows.Max(r => r.EndY) + margin + overhang;

            // Dessiner une ligne verticale pour chaque position X
            foreach (var x in allVerticalX)
            {
                verticalPath.MoveTo(x, topY);
                verticalPath.LineTo(x, bottomY);
            }

            // Crée les CutLineItems
            if (!horizontalPath.IsEmpty)
            {
                cutLayer.Items.Add(new CutLineItem
                {
                    Name = "HorizontalCutLines",
                    Visible = true,
                    Path = horizontalPath,
                    Style = options.CutLineStyle,
                    Transform = SKMatrix.CreateIdentity()
                });
            }

            if (!verticalPath.IsEmpty)
            {
                cutLayer.Items.Add(new CutLineItem
                {
                    Name = "VerticalCutLines",
                    Visible = true,
                    Path = verticalPath,
                    Style = options.CutLineStyle,
                    Transform = SKMatrix.CreateIdentity()
                });
            }
        }
    }
}
