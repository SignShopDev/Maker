using iText.Kernel.Pdf;
using SkiaSharp;

namespace Vinyl.Maker.Tools.VectorFileCreator.Models
{
    /// <summary>
    /// Factory pour créer des PdfItem à partir de différentes sources.
    /// </summary>
    public static class PdfItemFactory
    {
        /// <summary>
        /// Crée un PdfItem à partir d'un stream PDF.
        /// Les dimensions sont automatiquement extraites de la première page.
        /// </summary>
        /// <param name="pdfStream">Stream du PDF source</param>
        /// <param name="name">Nom de l'item (optionnel)</param>
        /// <returns>PdfItem configuré avec les bonnes dimensions</returns>
        public static PdfItem FromStream(Stream pdfStream, string name = "PDF_Content")
        {
            ArgumentNullException.ThrowIfNull(pdfStream);

            // Reset stream position si possible
            if (pdfStream.CanSeek)
                pdfStream.Position = 0;

            // Créer le reader et le document
            var reader = new PdfReader(pdfStream);
            reader.SetCloseStream(false);

            var pdfDoc = new PdfDocument(reader);

            // Extraire les dimensions de la première page
            var page = pdfDoc.GetFirstPage();
            var pageSize = page.GetPageSize();

            float widthMm = PointsToMm(pageSize.GetWidth());
            float heightMm = PointsToMm(pageSize.GetHeight());

            return new PdfItem
            {
                Name = name,
                Visible = true,
                LocalBounds = new SKRect(0, 0, widthMm, heightMm),
                Transform = SKMatrix.CreateIdentity(),
                PdfDocument = pdfDoc
            };
        }

        /// <summary>
        /// Crée un PdfItem à partir d'un fichier PDF.
        /// </summary>
        /// <param name="filePath">Chemin vers le fichier PDF</param>
        /// <param name="name">Nom de l'item (optionnel, utilise le nom du fichier si non spécifié)</param>
        /// <returns>PdfItem configuré avec les bonnes dimensions</returns>
        public static PdfItem FromFile(string filePath, string? name = null)
        {
            ArgumentNullException.ThrowIfNull(filePath);

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Le fichier PDF n'existe pas.", filePath);

            var reader = new PdfReader(filePath);
            var pdfDoc = new PdfDocument(reader);

            // Extraire les dimensions de la première page
            var page = pdfDoc.GetFirstPage();
            var pageSize = page.GetPageSize();

            float widthMm = PointsToMm(pageSize.GetWidth());
            float heightMm = PointsToMm(pageSize.GetHeight());

            return new PdfItem
            {
                Name = name ?? Path.GetFileNameWithoutExtension(filePath),
                Visible = true,
                SourceId = filePath,
                LocalBounds = new SKRect(0, 0, widthMm, heightMm),
                Transform = SKMatrix.CreateIdentity(),
                PdfDocument = pdfDoc
            };
        }

        /// <summary>
        /// Crée un PdfItem à partir d'un tableau de bytes.
        /// </summary>
        /// <param name="pdfBytes">Bytes du PDF</param>
        /// <param name="name">Nom de l'item (optionnel)</param>
        /// <returns>PdfItem configuré avec les bonnes dimensions</returns>
        public static PdfItem FromBytes(byte[] pdfBytes, string name = "PDF_Content")
        {
            ArgumentNullException.ThrowIfNull(pdfBytes);

            var memStream = new MemoryStream(pdfBytes);
            return FromStream(memStream, name);
        }

        /// <summary>
        /// Convertit des points PDF en mm.
        /// 1 pt = 1/72 inch, 1 inch = 25.4 mm
        /// </summary>
        private static float PointsToMm(float points) => points * 25.4f / 72f;
    }
}
