using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using iText.Kernel.Pdf;
using OpenCvSharp;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Vinyl.Maker.Tools.VectorFileCreator.Models
{
    public enum Unit { Mm, Inch, Point }

    public sealed class Document
    {
        // Taille du “sheet” (ex: planche / panneau)
        public float Width;
        public float Height;
        public Unit Units = Unit.Mm;

        // DPI utilisé pour générer les previews PNG (pas pour le PDF)
        public float PreviewDpi = 300;

        public List<Layer> Layers { get; } = new();
    }

    public sealed class Layer
    {
        public string Name { get; set; } = "Layer";
        public bool Visible { get; set; } = true;

        public List<Item> Items { get; } = new();
    }

    // Base class
    public abstract class Item
    {
        public Guid Id { get; } = Guid.NewGuid();
        public string Name { get; set; } = "";
        public bool Visible { get; set; } = true;

        // Transform dans le document (position/rot/scale)
        public SKMatrix Transform = SKMatrix.CreateIdentity();

        // Bounding box logique en coordonnées locales (utile pour sélection)
        public SKRect LocalBounds;
    }

    // Artwork = l’élément importé (vecteur) + son preview bitmap
    public class ArtworkItem : Item
    {
        // Référence à la source (ex: chemin du SVG/PDF, ou bytes)
        public string SourceId { get; set; } = "";

        // Preview raster (cache)
        public PreviewBitmap? Preview { get; set; }

        // Si tu fais du step&repeat, stocke des instances
        public List<SKMatrix> Instances { get; } = new(); // matrices locales additionnelles
    }

    /// <summary>
    /// Item contenant un document PDF vectoriel (iText7).
    /// Utiliser PdfItemFactory.FromStream() pour créer une instance.
    /// </summary>
    public sealed class PdfItem : ArtworkItem
    {
        /// <summary>Document PDF source (iText7)</summary>
        public PdfDocument PdfDocument { get; set; } = null!;
    }


    // Cut lines = traits que TU génères
    public sealed class CutLineItem : Item
    {
        public SKPath Path { get; set; } = new SKPath();
        public CutStyle Style { get; set; } = new CutStyle();
    }

    // Style de coupe
    public sealed class CutStyle
    {
        public float StrokeWidth = 0.1f; // en mm par ex
        public SKColor Color = SKColors.Magenta;
        public bool Dashed = false;
        public float[] DashPattern = new float[] { 2, 2 };
    }

    /// <summary>
    /// OPOS Registration Mark (carré noir pour calibration machine).
    /// </summary>
    public sealed class OposMarkItem : Item
    {
        /// <summary>Taille du carré en mm</summary>
        public float SizeMm { get; set; } = 3f;

        /// <summary>Couleur du mark (généralement noir CMYK 100%)</summary>
        public SKColor Color { get; set; } = SKColors.Black;
    }

    /// <summary>
    /// OPOS Bar (barre horizontale en bas pour calibration).
    /// </summary>
    public sealed class OposBarItem : Item
    {
        /// <summary>Largeur de la barre en mm</summary>
        public float WidthMm { get; set; }

        /// <summary>Hauteur de la barre en mm</summary>
        public float HeightMm { get; set; }

        /// <summary>Couleur de la barre (généralement noir CMYK 100%)</summary>
        public SKColor Color { get; set; } = SKColors.Black;
    }

    // Preview raster (PNG / bitmap en mémoire)
    public sealed class PreviewBitmap : IDisposable
    {
        public SKBitmap Bitmap { get; }
        public float Dpi { get; }
        public SKRect LocalBounds { get; } // bounds en unités doc (mm), correspond à Bitmap

        public PreviewBitmap(SKBitmap bmp, float dpi, SKRect localBounds)
        {
            Bitmap = bmp;
            Dpi = dpi;
            LocalBounds = localBounds;
        }

        public void Dispose() => Bitmap.Dispose();

        public static PreviewBitmap FromPNG(Stream stream, float dpi, SKRect localBounds)
        {
            var data = SKData.Create(stream);
            var bmp = SKBitmap.Decode(data);
            return new PreviewBitmap(bmp, dpi, localBounds);
        }
    }
}
