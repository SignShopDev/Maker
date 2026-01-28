using iText.Kernel.Colors;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Layer;

namespace Vinyl.Maker.Tools.PdfTools
{
    public static partial class PdfTools
    {
        public static void CalqueTool(string srcPath, string destPath)
        {
            using var pdf = new PdfDocument(new PdfReader(srcPath), new PdfWriter(destPath));
            var page = pdf.GetPage(1);
            var pageSize = page.GetPageSize();
            var canvas = new PdfCanvas(page);

            // Remplacez l'ordre des arguments pour PdfLayer.CreateTitle
            var rootTitle = PdfLayer.CreateTitle("Calque", pdf);
            var routeTitle = PdfLayer.CreateTitle("route", pdf);
            var bleuTitle = PdfLayer.CreateTitle("bleu", pdf);

            // Remplacez l'initialisation des calques "dessinables" par l'utilisation de la méthode SetOn(bool)
            // car la propriété 'On' n'existe pas sur PdfLayer.

            var routePath = new PdfLayer("path (route)", pdf);
            routePath.SetOn(true);

            var bleuPath = new PdfLayer("path (bleu)", pdf);
            bleuPath.SetOn(true);

            // 3) Construire l'arborescence (peuple l'Order de l'OCProperties)
            rootTitle.AddChild(routeTitle);
            rootTitle.AddChild(bleuTitle);
            routeTitle.AddChild(routePath);
            bleuTitle.AddChild(bleuPath);

            // 4) Dessiner dans chaque OCG
            // Rouge dans "route/path"
            canvas.BeginLayer(routePath);
            canvas.SetFillColor(ColorConstants.RED);
            canvas.Rectangle(pageSize.GetLeft() + 50, pageSize.GetBottom() + 60, 180, 100);
            canvas.Fill();
            canvas.EndLayer();

            // Bleu dans "bleu/path"
            canvas.BeginLayer(bleuPath);
            canvas.SetFillColor(ColorConstants.BLUE);
            canvas.Rectangle(pageSize.GetLeft() + 120, pageSize.GetBottom() + 120, 180, 100);
            canvas.Fill();
            canvas.EndLayer();

            pdf.Close();
        }
    }
}
