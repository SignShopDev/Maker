using SkiaSharp;
using Vinyl.Maker.Tools.VectorFileCreator.Models;

namespace Vinyl.Maker.Tools.VectorFileCreator.Utils
{
    /// <summary>
    /// Options pour la génération des OPOS registration marks.
    /// </summary>
    public sealed class OposOptions
    {
        /// <summary>Taille des carrés OPOS en mm (recommandé: 3mm)</summary>
        public float MarkSizeMm { get; init; } = 3f;

        /// <summary>Espace entre le contenu et les marques OPOS en mm (recommandé: >= 3mm)</summary>
        public float GapMm { get; init; } = 3f;

        /// <summary>
        /// Espacement vertical entre les marqueurs intermédiaires en mm.
        /// Si 0 ou négatif, pas de marqueurs intermédiaires.
        /// </summary>
        public float IntermediateSpacingMm { get; init; } = 200f;

        /// <summary>Inclure la barre horizontale en bas</summary>
        public bool IncludeBottomBar { get; init; } = true;

        /// <summary>Couleur des marks (noir CMYK 100% par défaut)</summary>
        public SKColor MarkColor { get; init; } = SKColors.Black;
    }

    /// <summary>
    /// Utilitaire pour créer des documents avec OPOS registration marks.
    /// </summary>
    public static class OposUtils
    {
        /// <summary>
        /// Crée un Document à partir d'un PDF avec des OPOS registration marks.
        /// La taille du document = taille PDF + (gap + markSize) * 2 de chaque côté.
        /// </summary>
        /// <param name="pdfStream">Stream du PDF source</param>
        /// <param name="options">Options OPOS (null = options par défaut)</param>
        /// <returns>Document avec layer CONTENT (PDF) et layer OPOS (marks)</returns>
        public static Document CreateFromPdf(Stream pdfStream, OposOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(pdfStream);
            options ??= new OposOptions();

            // Créer le PdfItem via la factory (extrait automatiquement les dimensions)
            var pdfItem = PdfItemFactory.FromStream(pdfStream, "PDF_Content");
            float pdfWidthMm = pdfItem.LocalBounds.Width;
            float pdfHeightMm = pdfItem.LocalBounds.Height;

            // Calculer la taille totale du document
            // Document = PDF + gap + markSize de chaque côté
            float borderSize = options.GapMm + options.MarkSizeMm;
            float docWidth = pdfWidthMm + 2 * borderSize;
            float docHeight = pdfHeightMm + 2 * borderSize;

            // Créer le document
            var doc = new Document
            {
                Width = docWidth,
                Height = docHeight,
                Units = Unit.Mm,
                PreviewDpi = 300
            };

            // Layer pour le contenu PDF (centré)
            var contentLayer = new Layer { Name = "CONTENT", Visible = true };
            // Une seule instance positionnée au centre (décalée de borderSize)
            pdfItem.Instances.Add(SKMatrix.CreateTranslation(borderSize, borderSize));
            contentLayer.Items.Add(pdfItem);
            doc.Layers.Add(contentLayer);

            // Layer pour les OPOS marks
            var oposLayer = new Layer { Name = "OPOS", Visible = true };
            GenerateOposMarks(oposLayer, docWidth, docHeight, pdfWidthMm, pdfHeightMm, options);
            doc.Layers.Add(oposLayer);

            return doc;
        }

        /// <summary>
        /// Ajoute des OPOS marks à un Document existant.
        /// Agrandit le document pour inclure les marks.
        /// </summary>
        /// <param name="doc">Document existant</param>
        /// <param name="options">Options OPOS</param>
        /// <returns>Le document modifié</returns>
        public static Document AddOposToDocument(Document doc, OposOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(doc);
            options ??= new OposOptions();

            float originalWidth = doc.Width;
            float originalHeight = doc.Height;

            // Calculer la nouvelle taille
            float borderSize = options.GapMm + options.MarkSizeMm;
            doc.Width = originalWidth + 2 * borderSize;
            doc.Height = originalHeight + 2 * borderSize;

            // Décaler tous les layers existants
            foreach (var layer in doc.Layers)
            {
                OffsetLayerItems(layer, borderSize, borderSize);
            }

            // Ajouter le layer OPOS
            var oposLayer = new Layer { Name = "OPOS", Visible = true };
            GenerateOposMarks(oposLayer, doc.Width, doc.Height, originalWidth, originalHeight, options);
            doc.Layers.Add(oposLayer);

            return doc;
        }

        /// <summary>
        /// Génère les OPOS marks dans le layer spécifié.
        /// Note: Système de coordonnées top-left (Y=0 en haut, Y augmente vers le bas)
        /// </summary>
        private static void GenerateOposMarks(
            Layer oposLayer,
            float docWidth,
            float docHeight,
            float contentWidth,
            float contentHeight,
            OposOptions options)
        {
            float s = options.MarkSizeMm;
            float gap = options.GapMm;
            float borderSize = gap + s;

            // Zone de référence (le contenu) - en coordonnées top-left
            float refX = borderSize;
            float refY = borderSize;
            float refWidth = contentWidth;
            float refHeight = contentHeight;

            // Positions des colonnes (X) - à l'extérieur du contenu
            float leftX = refX - gap - s;          // = 0 (bord gauche du doc)
            float rightX = refX + refWidth + gap;  // bord droit

            // Positions des rangées (Y) - en coordonnées top-left
            // topY = petit Y (haut visuel)
            // bottomY = grand Y (bas visuel)
            float topY = refY - gap - s;               // = 0 (haut du doc)
            float bottomY = refY + refHeight + gap;    // bas du doc

            // === 4 COINS ===
            AddOposMark(oposLayer, leftX, topY, s, options.MarkColor, "OPOS_TopLeft");
            AddOposMark(oposLayer, rightX, topY, s, options.MarkColor, "OPOS_TopRight");
            AddOposMark(oposLayer, leftX, bottomY, s, options.MarkColor, "OPOS_BottomLeft");
            AddOposMark(oposLayer, rightX, bottomY, s, options.MarkColor, "OPOS_BottomRight");

            // === MARQUEURS INTERMÉDIAIRES (sur les colonnes verticales) ===
            if (options.IntermediateSpacingMm > 0)
            {
                float span = bottomY - topY;
                int steps = (int)(span / options.IntermediateSpacingMm);

                for (int i = 1; i < steps; i++)
                {
                    float y = topY + i * options.IntermediateSpacingMm;
                    AddOposMark(oposLayer, leftX, y, s, options.MarkColor, $"OPOS_Left_{i}");
                    AddOposMark(oposLayer, rightX, y, s, options.MarkColor, $"OPOS_Right_{i}");
                }
            }

            // === BARRE DU BAS ===
            if (options.IncludeBottomBar)
            {
                // Règles:
                // - hauteur barre = hauteur carrés = s
                // - espace entre barre et chaque carré = s * 2

                float barH = s;
                float sideGap = s * 2;

                // Distance entre le bord droit du carré gauche et le bord gauche du carré droit
                float innerSpan = rightX - (leftX + s);

                // Largeur de barre en retirant 2 gaps
                float barW = innerSpan - 2 * sideGap;
                float barX = leftX + s + sideGap;
                float barY = bottomY;  // En bas (grand Y en top-left)

                if (barW > 0)
                {
                    AddOposBar(oposLayer, barX, barY, barW, barH, options.MarkColor, "OPOS_BottomBar");
                }
            }
        }

        /// <summary>
        /// Ajoute un carré OPOS au layer.
        /// </summary>
        private static void AddOposMark(Layer layer, float x, float y, float size, SKColor color, string name)
        {
            var mark = new OposMarkItem
            {
                Name = name,
                Visible = true,
                SizeMm = size,
                Color = color,
                LocalBounds = new SKRect(0, 0, size, size),
                Transform = SKMatrix.CreateTranslation(x, y)
            };
            layer.Items.Add(mark);
        }

        /// <summary>
        /// Ajoute une barre OPOS au layer.
        /// </summary>
        private static void AddOposBar(Layer layer, float x, float y, float width, float height, SKColor color, string name)
        {
            var bar = new OposBarItem
            {
                Name = name,
                Visible = true,
                WidthMm = width,
                HeightMm = height,
                Color = color,
                LocalBounds = new SKRect(0, 0, width, height),
                Transform = SKMatrix.CreateTranslation(x, y)
            };
            layer.Items.Add(bar);
        }

        /// <summary>
        /// Décale tous les items d'un layer.
        /// </summary>
        private static void OffsetLayerItems(Layer layer, float offsetX, float offsetY)
        {
            foreach (var item in layer.Items)
            {
                // Met à jour la transform de l'item
                item.Transform = SKMatrix.CreateTranslation(
                    item.Transform.TransX + offsetX,
                    item.Transform.TransY + offsetY
                );

                // Si c'est un ArtworkItem avec des instances
                if (item is ArtworkItem artwork)
                {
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
    }
}
