using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using Vinyl.Maker.Tools.PdfCuts;
using Vinyl.Maker.Tools.PdfTools;
using Vinyl.Maker.Tools.PngTools;
using Vinyl.Maker.Tools.VectorFileCreator.Models;
using Vinyl.Maker.Tools.VectorFileCreator.Renderers;
using Vinyl.Maker.Tools.VectorFileCreator.Utils;

namespace Vinyl.Maker.Tests
{
    public class UnitTest1
    {
        [Fact]
        public void Test10()
        {
            SimpleLayoutMaker simpleLayoutMaker = new SimpleLayoutMaker();

            string filePath = @"X:\0_Travaux en cours\N\Nantel Promotionnel\Dossier 2026\Soudure Imperial\logo-print-cut-3in.pdf";

            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            var document = simpleLayoutMaker.Build(
                new[]
                {
                   LayoutItem.FromPdf(fileStream, 100)
                }, new LayoutOptions { SheetWidthMm = UnitsUtil.InchesToMm(52), SpacingMm = UnitsUtil.InchesToMm(.5f), EnableCutLines = true, CutLineOverhangMm = 2 }
             );

            var itext7 = new PdfRenderer()
            {
                SheetColor = null
            };

            var skia = new SkiaRenderer();

            //var pngStream = skia.ToImageStream(document, dpi: 96);
            var pdfStream = itext7.ToPdfStream(document);


            //using var outFs = new FileStream(@"C:\Users\Jonathan\Pictures\Screenshots\layout-test.png", FileMode.Create, FileAccess.Write, FileShare.None);
            //pngStream.CopyTo(outFs);

            using var outFs2 = new FileStream(@"C:\Users\Jonathan\Pictures\Screenshots\layout-test.pdf", FileMode.Create, FileAccess.Write, FileShare.None);
            pdfStream.CopyTo(outFs2);


        }

        //[Fact]
        //public void Test5()
        //{
        //    SimpleLayoutMaker simpleLayoutMaker = new SimpleLayoutMaker();

        //    string filePath = @"C:\Users\Jonathan\Pictures\Screenshots\image-test.png";

        //    var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        //    var document = simpleLayoutMaker.Build(
        //        new[]
        //        {
        //            new LayoutItem(fileStream, 50, 50, 20)
        //        }, new LayoutOptions { SheetWidthMm = 1000, MarginMm = 0, SpacingMm = 0, EnableCutLines = true, CutLineOverhangMm = 2 }
        //        );

        //    var itext7 = new PdfRenderer();
        //    var skia = new SkiaRenderer();

        //    var pngStream = skia.ToImageStream(document, dpi: 96);
        //    var pdfStream = itext7.ToPdfStream(document);


        //    using var outFs = new FileStream(@"C:\Users\Jonathan\Pictures\Screenshots\layout-test.png", FileMode.Create, FileAccess.Write, FileShare.None);
        //    pngStream.CopyTo(outFs);

        //    using var outFs2 = new FileStream(@"C:\Users\Jonathan\Pictures\Screenshots\layout-test.pdf", FileMode.Create, FileAccess.Write, FileShare.None);
        //    pdfStream.CopyTo(outFs2);
        //}


        //[Fact]
        //public void Test6()
        //{
        //    SimpleLayoutMaker simpleLayoutMaker = new SimpleLayoutMaker();

        //    string filePath = @"C:\Users\Jonathan\Pictures\Screenshots\layout-test.pdf";

        //    var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        //    var newPdf = OposUtils.CreateFromPdf(fileStream);

        //    var itext7 = new PdfRenderer();
        //    var pdfStream = itext7.ToPdfStream(newPdf);

        //    using var outFs2 = new FileStream(@"C:\Users\Jonathan\Pictures\Screenshots\layout-test-opos.pdf", FileMode.Create, FileAccess.Write, FileShare.None);
        //    pdfStream.CopyTo(outFs2);
        //}

        //[Fact]
        //public void Test4()
        //{
        //    string imagePath = @"C:\temp\PDF\Fichier 1.pdf";
        //    string outDir = @"C:\\temp";


        //    using var fs = new FileStream(Path.Combine(outDir, "test-layout-1.pdf"), FileMode.Create, FileAccess.Write, FileShare.None);

        //    PdfTools.AutoLayout(new[] { new PdfTools.LayoutItem(imagePath, 10), new PdfTools.LayoutItem(imagePath, 40) }, fs, 52 + 6, PdfTools.RotationMode.Deg90);
        //}

        //[Fact]
        //public void Test4()
        //{
        //    string imagePath = @"C:\Users\Jonathan\Desktop\068-99-051620.pdf";

        //    using var fs = new FileStream(imagePath, FileMode.Create, FileAccess.Write, FileShare.None);
        //    fs.Close();


        //    var writerProps = new WriterProperties()
        //        .SetPdfVersion(PdfVersion.PDF_1_7)
        //        .SetFullCompressionMode(false);

        //    var pdf = new PdfDocument(new PdfWriter(imagePath, writerProps));
        //    var page = pdf.AddNewPage(new PageSize(1920, 1080));
        //    var canvas = new PdfCanvas(page);


        //    MimakiCutContours.AddKissAndFlex(canvas);
        //    MimakiCutContours.TrimPageToVisible(pdf, 1, extraMarginPt: 0);
        //    MimakiCutContours.DrawStandardOposVertical(canvas);

        //    pdf.Close();
        //}


        //[Fact]
        //public void SetCalque()
        //{
        //    string imagePath = @"C:\temp\PDF\Fichier 1.pdf";
        //    string outDir = @"C:\\temp";
        //    PdfTools.CalqueTool(imagePath, Path.Combine(outDir, "test-calque-1.pdf"));
        //}


        //[Fact]
        //public void Test3()
        //{
        //    string imagePath = @"C:\Users\Jonathan\Downloads\—Pngtree—cool paste paper tiger vector_2467051.png";
        //    string outDir = @"C:\\temp";

        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-1.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 300f,
        //            OffsetOutsideMm = 1.0,
        //            BlurSigmaPx = 0.6,
        //            SimplifyEpsilonPx = 0.8,
        //            ArcTolerancePx = 0.8,
        //            CleanTolerancePx = 0.8,
        //            StrokeWidthPts = 0.25
        //        });

        //    // 2
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-2.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 300f,
        //            OffsetOutsideMm = 1.5,
        //            BlurSigmaPx = 1.0,
        //            SimplifyEpsilonPx = 1.2,
        //            ArcTolerancePx = 1.2,
        //            CleanTolerancePx = 1.0,
        //            StrokeWidthPts = 0.25
        //        });

        //    // 3
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-3.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 300f,
        //            OffsetOutsideMm = 2.0,
        //            BlurSigmaPx = 1.2,
        //            SimplifyEpsilonPx = 1.6,
        //            ArcTolerancePx = 1.6,
        //            CleanTolerancePx = 1.2,
        //            StrokeWidthPts = 0.25
        //        });

        //    // 4
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-4.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 400f,
        //            OffsetOutsideMm = 2.5,
        //            BlurSigmaPx = 1.6,
        //            SimplifyEpsilonPx = 2.0,
        //            ArcTolerancePx = 2.0,
        //            CleanTolerancePx = 1.5,
        //            StrokeWidthPts = 0.35
        //        });

        //    // 5 (tolérances très lissées)
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-5.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 300f,
        //            OffsetOutsideMm = 3.0,
        //            BlurSigmaPx = 2.0,
        //            SimplifyEpsilonPx = 2.4,
        //            ArcTolerancePx = 2.4,
        //            CleanTolerancePx = 1.8,
        //            StrokeWidthPts = 0.5
        //        });

        //    // 6 (très grand)
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-6.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 500f,
        //            OffsetOutsideMm = 4.0,
        //            BlurSigmaPx = 2.5,
        //            SimplifyEpsilonPx = 3.0,
        //            ArcTolerancePx = 3.0,
        //            CleanTolerancePx = 2.0,
        //            StrokeWidthPts = 0.5
        //        });

        //    // 7 (très grand, tolérances très lissées)
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-7.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 500f,
        //            OffsetOutsideMm = 5.0,
        //            BlurSigmaPx = 3.0,
        //            SimplifyEpsilonPx = 4.0,
        //            ArcTolerancePx = 4.0,
        //            CleanTolerancePx = 2.5,
        //            StrokeWidthPts = 0.75
        //        });

        //    // 8 (énorme, tolérances très lissées)
        //    PngTools.AddRoundedContourCut(
        //        imagePath,
        //        System.IO.Path.Combine(outDir, "test-8.pdf"),
        //        new AddRoundedContourCutParams
        //        {
        //            TargetWidthPts = 400f,
        //            OffsetOutsideMm = 6.0,
        //            BlurSigmaPx = 4.0,
        //            SimplifyEpsilonPx = 5.0,
        //            ArcTolerancePx = 5.0,
        //            CleanTolerancePx = 3.0,
        //            StrokeWidthPts = .25
        //        });
        //}
    }
}