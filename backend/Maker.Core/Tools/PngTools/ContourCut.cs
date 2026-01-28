using Clipper2Lib;
using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Extgstate;
using iText.Layout;
using iText.Layout.Element;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vinyl.Maker.Tools.PngTools.Models;

namespace Vinyl.Maker.Tools.PngTools
{
    public partial class PngTools
    {
        public static void AddRoundedContourCut(string pngPath, string outPdf, AddRoundedContourCutParams? options = null)
        {
            using var inputMs = new MemoryStream(File.ReadAllBytes(pngPath));
            using var outputFs = new FileStream(outPdf, FileMode.Create, FileAccess.Write);
            AddRoundedContourCut(inputMs, outputFs, options);
        }

        public static void AddRoundedContourCut(Stream pngStream, Stream outputStream, AddRoundedContourCutParams? options = null)
        {
            var opt = options ?? new AddRoundedContourCutParams();

            // Charger PNG depuis stream
            byte[] pngBytes;
            if (pngStream is MemoryStream m && m.TryGetBuffer(out ArraySegment<byte> seg))
                pngBytes = seg.Array!.AsSpan(seg.Offset, seg.Count).ToArray();
            else
            {
                using var ms = new MemoryStream();
                pngStream.CopyTo(ms);
                pngBytes = ms.ToArray();
            }

            using var src = Cv2.ImDecode(pngBytes, ImreadModes.Unchanged);
            if (src.Empty() || src.Channels() < 4)
                throw new Exception("PNG introuvable ou sans alpha.");

            int imgW = src.Cols, imgH = src.Rows;
            var ch = Cv2.Split(src);
            var alpha = ch[3];
            if (opt.BlurSigmaPx > 0)
                Cv2.GaussianBlur(alpha, alpha, new OpenCvSharp.Size(0, 0), opt.BlurSigmaPx);

            // 2) Masque binaire depuis alpha
            Mat mask = new();
            Cv2.Threshold(alpha, mask, opt.AlphaThreshold, 255, ThresholdTypes.Binary);

            // Optionnel: petit 'close' pour combler les micro-trous
            if (opt.MorphRadiusPx > 0)
            {
                int k = Math.Max(1, (int)Math.Round(opt.MorphRadiusPx));
                var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(2 * k + 1, 2 * k + 1));
                Cv2.MorphologyEx(mask, mask, MorphTypes.Close, kernel);
            }

            // 3) Récupérer contours + trous (hiérarchie)
            Cv2.FindContours(mask, out OpenCvSharp.Point[][] contours, out HierarchyIndex[] hierarchy,
                             RetrievalModes.CComp, ContourApproximationModes.ApproxSimple);
            if (contours == null || contours.Length == 0)
                throw new Exception("Aucun contour détecté.");

            // 4) Convertir en PathsD (pixels) et faire l’union EvenOdd (contours + trous)
            var subjects = new PathsD();
            for (int i = 0; i < contours.Length; i++)
            {
                var c = contours[i];
                if (c.Length < 3) continue;

                // Simplification RDP pour lisser les contours
                var approx = Cv2.ApproxPolyDP(c, opt.SimplifyEpsilonPx, true);
                var pts = (approx != null && approx.Length >= 3) ? approx : c;

                var path = new PathD(pts.Length);
                foreach (var p in pts) path.Add(new PointD(p.X, p.Y));
                if (path.Count > 0 && (path[0].x != path[^1].x || path[0].y != path[^1].y))
                    path.Add(path[0]);
                subjects.Add(path);
            }

            var unified = Clipper2Lib.Clipper.Union(subjects, FillRule.EvenOdd);
            if (unified.Count == 0)
                throw new Exception("Union vide.");

            // Calcul du scale pour centrer et FIT sur A4
            double pageW = PageSize.A4.GetWidth();
            double pageH = PageSize.A4.GetHeight();
            double desiredWidthPts = Math.Max(1, opt.TargetWidthPts);
            double scaleByDesired = desiredWidthPts / imgW;
            double scaleByPageW = pageW / imgW;
            double scaleByPageH = pageH / imgH;
            float scalePtPerPx = (float)Math.Min(scaleByDesired, Math.Min(scaleByPageW, scaleByPageH));
            double placedW = imgW * scalePtPerPx;
            double placedH = imgH * scalePtPerPx;
            float placeX = (float)((pageW - placedW) / 2.0);
            float placeY = (float)((pageH - placedH) / 2.0);

            // Offset: mm explicite sinon % de la largeur placée
            double mmToPt = 72.0 / 25.4;
            double offsetPts = opt.OffsetOutsideMm.HasValue
                ? opt.OffsetOutsideMm.Value * mmToPt
                : ((opt.OffsetOutsidePercent ?? 5.0) / 100.0) * placedW;
            double offsetPx = offsetPts / scalePtPerPx;

            var co = new ClipperOffset();
            co.ArcTolerance = opt.ArcTolerancePx;
            var unified64 = new Paths64();
            foreach (var pathD in unified)
            {
                var path64 = new Path64();
                foreach (var pt in pathD)
                    path64.Add(new Point64((long)Math.Round(pt.x), (long)Math.Round(pt.y)));
                if (path64.Count > 0 && (path64[0].X != path64[^1].X || path64[0].Y != path64[^1].Y))
                    path64.Add(path64[0]);
                unified64.Add(path64);
            }
            co.AddPaths(unified64, JoinType.Round, EndType.Polygon);
            var inflatedPx = new Paths64();
            co.Execute(offsetPx, inflatedPx);
            inflatedPx = RemoveShortAndNearlyColinear(inflatedPx, opt.CleanTolerancePx, 0.995);
            if (inflatedPx.Count > 1)
            {
                var largest = SelectLargestByArea(inflatedPx);
                if (largest != null && largest.Count > 0)
                {
                    var only = new Paths64(1);
                    only.Add(largest);
                    inflatedPx = only;
                }
            }
            if (inflatedPx.Count == 0)
                throw new Exception("Offset vide (rayon trop petit ?)");

            var writerProps = new WriterProperties();
            using var writer = new PdfWriter(outputStream, writerProps);
            using var pdf = new PdfDocument(writer);
            var page = pdf.AddNewPage(PageSize.A4);
            var doc = new Document(pdf);

            var imgData = ImageDataFactory.Create(pngBytes);
            var img = new Image(imgData)
                .ScaleAbsolute((float)placedW, (float)placedH)
                .SetFixedPosition(placeX, placeY);
            doc.Add(img);

            var alt = new DeviceCmyk(0, 100, 0, 0);
            var gs = new PdfExtGState().SetOverprintMode(1);
            var canvas = new PdfCanvas(page);
            canvas.SetExtGState(gs);
            canvas.SetStrokeColor(alt);
            canvas.SetLineWidth((float)opt.StrokeWidthPts);
            canvas.SetLineJoinStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineJoinStyle.ROUND);
            canvas.SetLineCapStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineCapStyle.ROUND);

            foreach (var pathPx in inflatedPx)
            {
                if (pathPx.Count < 2) continue;
                var pts = MapPathToPdfPoints(pathPx, imgH, scalePtPerPx, placeX, placeY);
                if (pts.Count < 2) continue;
                if (opt.UseBezierSmoothing && pts.Count >= 3)
                {
                    var start = pts[0];
                    canvas.MoveTo((float)start.X, (float)start.Y);
                    int n = pts.Count; double k = opt.BezierTension / 6.0;
                    for (int i = 0; i < n; i++)
                    {
                        var p0 = pts[(i - 1 + n) % n]; var p1 = pts[i]; var p2 = pts[(i + 1) % n]; var p3 = pts[(i + 2) % n];
                        double d12x = p2.X - p1.X, d12y = p2.Y - p1.Y;
                        double d23x = p3.X - p2.X, d23y = p3.Y - p2.Y;
                        double len12 = Math.Sqrt(d12x * d12x + d12y * d12y);
                        double len23 = Math.Sqrt(d23x * d23x + d23y * d23y);
                        double ulen = Math.Sqrt(d12x * d12x + d12y * d12y);
                        double vlen = Math.Sqrt(d23x * d23x + d23y * d23y);
                        if (ulen > 0 && vlen > 0)
                        {
                            double cos = (d12x * d23x + d12y * d23y) / (ulen * vlen);
                            if (Math.Abs(cos) > opt.BezierColinearCosThreshold)
                            { canvas.LineTo((float)p2.X, (float)p2.Y); continue; }
                        }
                        double h1x = (p2.X - p0.X) * k, h1y = (p2.Y - p0.Y) * k;
                        double h2x = (p3.X - p1.X) * k, h2y = (p3.Y - p1.Y) * k;
                        double maxHandle = opt.BezierMaxHandleScale * Math.Max(1e-6, Math.Min(len12, len23));
                        double h1len = Math.Sqrt(h1x * h1x + h1y * h1y), h2len = Math.Sqrt(h2x * h2x + h2y * h2y);
                        if (h1len > maxHandle) { double s = maxHandle / h1len; h1x *= s; h1y *= s; }
                        if (h2len > maxHandle) { double s = maxHandle / h2len; h2x *= s; h2y *= s; }
                        double c1x = p1.X + h1x, c1y = p1.Y + h1y;
                        double c2x = p2.X - h2x, c2y = p2.Y - h2y;
                        if (double.IsNaN(c1x) || double.IsNaN(c1y) || double.IsNaN(c2x) || double.IsNaN(c2y))
                            canvas.LineTo((float)p2.X, (float)p2.Y);
                        else
                            canvas.CurveTo((float)c1x, (float)c1y, (float)c2x, (float)c2y, (float)p2.X, (float)p2.Y);
                    }
                    canvas.ClosePathStroke();
                }
                else
                {
                    canvas.MoveTo((float)pts[0].X, (float)pts[0].Y);
                    for (int i = 1; i < pts.Count; i++) canvas.LineTo((float)pts[i].X, (float)pts[i].Y);
                    canvas.ClosePathStroke();
                }
            }

            doc.Close();
        }


        // Nettoyage local: supprime segments trop courts et sommets quasi colinéaires
        private static Paths64 RemoveShortAndNearlyColinear(Paths64 input, double minSegmentLenPx, double maxCosForColinear)
        {
            var result = new Paths64(input.Count);
            double minLen2 = minSegmentLenPx * minSegmentLenPx;

            foreach (var path in input)
            {
                if (path == null || path.Count < 3) continue;

                var outPath = new Path64(path.Count);
                var prev = path[0];
                outPath.Add(prev);
                for (int i = 1; i < path.Count; i++)
                {
                    var pt = path[i];
                    long dx = pt.X - prev.X;
                    long dy = pt.Y - prev.Y;
                    double d2 = (double)dx * dx + (double)dy * dy;
                    if (d2 >= minLen2)
                    {
                        outPath.Add(pt);
                        prev = pt;
                    }
                }

                if (outPath.Count < 3) continue;
                if (outPath[0].X != outPath[^1].X || outPath[0].Y != outPath[^1].Y) outPath.Add(outPath[0]);

                int n = outPath.Count;
                if (n < 4)
                {
                    result.Add(outPath);
                    continue;
                }

                var cleaned = new Path64(n);
                cleaned.Add(outPath[0]);
                for (int j = 1; j < n - 1; j++)
                {
                    var a = cleaned[^1];
                    var b = outPath[j];
                    var c = outPath[j + 1];

                    long ux = b.X - a.X;
                    long uy = b.Y - a.Y;
                    long vx = c.X - b.X;
                    long vy = c.Y - b.Y;

                    double ulen = Math.Sqrt((double)ux * ux + (double)uy * uy);
                    double vlen = Math.Sqrt((double)vx * vx + (double)vy * vy);
                    if (ulen == 0 || vlen == 0) continue;

                    double cos = ((double)ux * vx + (double)uy * vy) / (ulen * vlen);
                    if (Math.Abs(cos) < maxCosForColinear)
                    {
                        cleaned.Add(b);
                    }
                }
                cleaned.Add(outPath[^1]);
                if (cleaned.Count >= 3) result.Add(cleaned);
            }

            return result;
        }

        private static List<PdfPoint> MapPathToPdfPoints(Path64 pathPx, int imgH, float scalePtPerPx, float imagePosX, float imagePosY)
        {
            var pts = new List<PdfPoint>(pathPx.Count);
            for (int i = 0; i < pathPx.Count; i++)
            {
                var p = pathPx[i];
                double xpt = imagePosX + p.X * scalePtPerPx;
                double ypt = imagePosY + (imgH - p.Y) * scalePtPerPx;
                if (i == 0 || Math.Abs(xpt - pts[^1].X) > 1e-6 || Math.Abs(ypt - pts[^1].Y) > 1e-6)
                    pts.Add(new PdfPoint(xpt, ypt));
            }
            // enlever le doublon final si fermé
            if (pts.Count > 1 && Math.Abs(pts[0].X - pts[^1].X) < 1e-6 && Math.Abs(pts[0].Y - pts[^1].Y) < 1e-6)
                pts.RemoveAt(pts.Count - 1);
            return pts;
        }

        private static Path64 SelectLargestByArea(Paths64 paths)
        {
            double maxArea = double.NegativeInfinity;
            Path64 best = new Path64();
            foreach (var p in paths)
            {
                if (p == null || p.Count < 3) continue;
                double a = Math.Abs(PolygonArea(p));
                if (a > maxArea)
                {
                    maxArea = a;
                    best = p;
                }
            }
            return best;
        }

        private static double PolygonArea(Path64 path)
        {
            if (path == null || path.Count < 3) return 0;
            double area2 = 0;
            int n = path.Count;
            for (int i = 0; i < n; i++)
            {
                var a = path[i];
                var b = path[(i + 1) % n];
                area2 += (double)a.X * b.Y - (double)b.X * a.Y;
            }
            return area2 * 0.5;
        }
    }
}
