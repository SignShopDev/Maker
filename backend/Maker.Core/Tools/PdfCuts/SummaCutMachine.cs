using iText.Kernel.Colors;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Colorspace;
using Vinyl.Maker.Tools.PdfTools;


namespace Vinyl.Maker.Tools.PdfCuts
{

    public static class MimakiConstants
    {
        public const string CutContourKiss = "CutContour";
        public const string CutContourFlex = "FlexCut";

        public static PdfSpecialCs.Separation ContourCutColor = PdfColorTool.CreateCmykColorSpace(CutContourKiss, 0, 1, 0, 0);
        public static PdfSpecialCs.Separation FlexCutColor = PdfColorTool.CreateCmykColorSpace(CutContourFlex, 0, 1, 1, 0);
    }


    public static class MimakiCutContours
    {
        public static void AddKissAndFlex(PdfCanvas canvas)
        {
            canvas.SaveState();
            // KissCut: contour sticker
            canvas.SetStrokeColor(new Separation(MimakiConstants.FlexCutColor, 1));
            canvas.SetLineWidth(0.25f);
            canvas.Rectangle(50, 500, 200, 200);
            canvas.Stroke();

            // FlexCut: contour extérieur planche
            canvas.SetStrokeColor(new Separation(MimakiConstants.ContourCutColor, 1)); // <-- flex, pas kiss
            canvas.SetLineWidth(0.25f);
            canvas.Rectangle(40, 490, 220, 220);
            canvas.Stroke();

            canvas.RestoreState();
        }


        // PDF points: 72 pt = 1 inch ; 25.4 mm = 1 inch
        private static float MmToPt(float mm) => mm * 72f / 25.4f;


        public static void TrimPageToVisible(PdfDocument pdf, int pageNum, float extraMarginPt = 0f)
        {
            var page = pdf.GetPage(pageNum);
            var bbox = GetVisibleContentBox(page, extraMarginPt);
            if (bbox == null) return;

            float minX = bbox.GetX();
            float minY = bbox.GetY();

            // Translate tout le contenu existant
            var canvas = new PdfCanvas(page.NewContentStreamBefore(), page.GetResources(), pdf);
            canvas.ConcatMatrix(1, 0, 0, 1, -minX, -minY);
            canvas.Release();

            var newBox = new Rectangle(0, 0, bbox.GetWidth(), bbox.GetHeight());
            page.SetCropBox(newBox);
            page.SetMediaBox(newBox);
        }

        /// <summary>
        /// Dessine des OPOS "verticals" (2 colonnes gauche/droite) + 4 coins,
        /// ajoute des marqueurs intermédiaires sur les colonnes si la hauteur est grande,
        /// et une "barre" pleine en bas (hauteur = carré) avec un espace = hauteur de barre
        /// entre la barre et les carrés.
        ///
        /// IMPORTANT: Pour que le contenu soit centré "entre les OPOS", cette méthode peut
        /// aussi recentrer le contenu (translation dx/dy) sur le même box de référence.
        /// </summary>
        public static void DrawStandardOposVertical(
            PdfCanvas canvas,

            // Marque
            float markSizeMm = 3f,               // carré noir (reco 3mm)
            float gapFromRefBoxMm = 3f,          // blanc entre refBox et marque (>= 3mm souvent OK)

            // Marqueurs intermédiaires
            float betweenYDistanceMm = 200f,     // espacement vertical entre points intermédiaires (si long)

            // Référence & centrage
            bool recenterContentToReference = false, // true => applique une translation dx/dy au canvas AVANT contenu
            ReferenceBox referenceBoxKind = ReferenceBox.TrimBox, // box sur lequel OPOS sont centrés
            Rectangle currentContentBox = null       // box actuel du contenu (si recenterContentToReference=true)
        )
        {
            PdfPage page = canvas.GetDocument().GetLastPage();

            // 1) Choix du box de référence (celui autour duquel on place les OPOS)
            Rectangle refBox = GetReferenceBox(page, referenceBoxKind);

            // 2) (Optionnel) recentrer le contenu sur le même refBox
            //    -> À appeler AVANT de dessiner le contenu, sinon ça déplace aussi les OPOS.
            //    Recommandation d'usage:
            //    - soit tu appelles Recenter... puis tu dessines le contenu
            //    - puis tu appelles DrawStandardOposVertical avec recenterContentToReference=false
            if (recenterContentToReference)
            {
                if (currentContentBox == null)
                    currentContentBox = page.GetArtBox() ?? page.GetTrimBox() ?? page.GetCropBox() ?? page.GetMediaBox();

                ApplyRecenterTranslation(canvas, refBox, currentContentBox);
                return; // on ne dessine pas les OPOS dans ce mode (voir usage plus bas)
            }

            // 3) Paramètres géométriques
            float s = MmToPt(markSizeMm);
            float gap = MmToPt(gapFromRefBoxMm);
            float yStep = MmToPt(betweenYDistanceMm);

            // Colonnes X : gauche et droite (carrés à l'extérieur du refBox)
            float leftX = refBox.GetX() - gap - s;
            float rightX = refBox.GetX() + refBox.GetWidth() + gap;

            // Extrémités Y : bas et haut (carrés à l'extérieur du refBox)
            float bottomY = refBox.GetY() - gap - s;
            float topY = refBox.GetY() + refBox.GetHeight() + gap;

            canvas.SaveState();

            // Noir plein en CMYK (K=100%)
            canvas.SetFillColor(new DeviceCmyk(0, 0, 0, 100));

            // --- 1) 4 coins ---
            DrawSquare(canvas, leftX, bottomY, s);
            DrawSquare(canvas, rightX, bottomY, s);
            DrawSquare(canvas, leftX, topY, s);
            DrawSquare(canvas, rightX, topY, s);

            // --- 2) Intermédiaires (uniquement sur les colonnes X) ---
            if (yStep > 0)
            {
                float span = topY - bottomY;
                int steps = (int)(span / yStep);

                for (int i = 1; i < steps; i++)
                {
                    float y = bottomY + i * yStep;
                    DrawSquare(canvas, leftX, y, s);
                    DrawSquare(canvas, rightX, y, s);
                }
            }

            // --- 3) Barre du bas ---
            // Règles demandées:
            // 1) hauteur barre = hauteur carrés = s
            // 2) espace entre barre et chaque carré = s
            float barH = s;
            float sideGap = s * 2;

            // distance entre le bord droit du carré gauche et le bord gauche du carré droit
            float innerSpan = rightX - (leftX + s);

            // largeur de barre en retirant 2 gaps (gauche/droite)
            float barW = innerSpan - 2 * sideGap;
            float barX = leftX + s + sideGap;
            float barY = bottomY;

            if (barW > 0)
            {
                canvas.Rectangle(barX, barY, barW, barH);
                canvas.Fill();
            }

            canvas.RestoreState();
        }

        // ----------------- Helpers -----------------

        public enum ReferenceBox
        {
            TrimBox,
            CropBox,
            MediaBox,
            ArtBox
        }

        private static Rectangle GetReferenceBox(PdfPage page, ReferenceBox kind)
        {
            Rectangle box = kind switch
            {
                ReferenceBox.TrimBox => page.GetTrimBox(),
                ReferenceBox.CropBox => page.GetCropBox(),
                ReferenceBox.MediaBox => page.GetMediaBox(),
                ReferenceBox.ArtBox => page.GetArtBox(),
                _ => page.GetTrimBox()
            };

            // Fallback robuste
            return box ?? page.GetTrimBox() ?? page.GetCropBox() ?? page.GetMediaBox();
        }

        private static void ApplyRecenterTranslation(PdfCanvas canvas, Rectangle refBox, Rectangle contentBox)
        {
            float refCx = refBox.GetX() + refBox.GetWidth() / 2f;
            float refCy = refBox.GetY() + refBox.GetHeight() / 2f;

            float conCx = contentBox.GetX() + contentBox.GetWidth() / 2f;
            float conCy = contentBox.GetY() + contentBox.GetHeight() / 2f;

            float dx = refCx - conCx;
            float dy = refCy - conCy;

            // Translation (concat matrix)
            canvas.ConcatMatrix(1, 0, 0, 1, dx, dy);
        }

        private static void DrawSquare(PdfCanvas canvas, float x, float y, float s)
        {
            canvas.Rectangle(x, y, s, s);
            canvas.Fill();
        }









        /// <summary>
        /// Retourne le bounding box du contenu "visible" d'une page (texte + images + paths).
        /// marginPt: marge ajoutée autour (ex: strokeWidth/2 ou marge métier).
        /// Retourne null si aucun contenu détecté.
        /// </summary>
        public static Rectangle? GetVisibleContentBox(PdfPage page, float marginPt = 0f)
        {
            var listener = new BBoxListener();
            var processor = new PdfCanvasProcessor(listener);
            processor.ProcessPageContent(page);

            var bbox = listener.GetBBox();
            if (bbox == null) return null;

            if (marginPt <= 0) return bbox;

            return new Rectangle(
                bbox.GetX() - marginPt,
                bbox.GetY() - marginPt,
                bbox.GetWidth() + 2 * marginPt,
                bbox.GetHeight() + 2 * marginPt
            );
        }

        private sealed class BBoxListener : IEventListener
        {
            private Rectangle? _bbox;
            private float _maxStrokeWidth = 0f;

            public void EventOccurred(IEventData data, EventType type)
            {
                switch (type)
                {
                    case EventType.RENDER_TEXT:
                        {
                            var t = (TextRenderInfo)data;
                            Union(t.GetAscentLine().GetBoundingRectangle());
                            Union(t.GetDescentLine().GetBoundingRectangle());
                            break;
                        }

                    case EventType.RENDER_IMAGE:
                        {
                            var img = (ImageRenderInfo)data;
                            var ctm = img.GetImageCtm(); // iText.Kernel.Geom.Matrix

                            // coins de l’image (en coord locales 0..1)
                            var p1 = TransformPoint(ctm, 0, 0);
                            var p2 = TransformPoint(ctm, 1, 0);
                            var p3 = TransformPoint(ctm, 0, 1);
                            var p4 = TransformPoint(ctm, 1, 1);

                            float minX = Min(p1.x, p2.x, p3.x, p4.x);
                            float minY = Min(p1.y, p2.y, p3.y, p4.y);
                            float maxX = Max(p1.x, p2.x, p3.x, p4.x);
                            float maxY = Max(p1.y, p2.y, p3.y, p4.y);

                            Union(new Rectangle(minX, minY, maxX - minX, maxY - minY));
                            break;
                        }

                    case EventType.RENDER_PATH:
                        {
                            var p = (PathRenderInfo)data;

                            // Ignore les paths non peints (clip-only)
                            var op = p.GetOperation();
                            bool painted =
                                op == PathRenderInfo.STROKE ||
                                op == PathRenderInfo.FILL;

                            if (!painted) break;

                            var path = p.GetPath();
                            var ctm = p.GetCtm();

                            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
                            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;

                            foreach (var sub in path.GetSubpaths())
                            {
                                foreach (var seg in sub.GetSegments())
                                {
                                    foreach (var pt in seg.GetBasePoints())
                                    {
                                        var tp = TransformPoint(ctm, (float)pt.GetX(), (float)pt.GetY());
                                        if (tp.x < minX) minX = tp.x;
                                        if (tp.y < minY) minY = tp.y;
                                        if (tp.x > maxX) maxX = tp.x;
                                        if (tp.y > maxY) maxY = tp.y;
                                    }
                                }
                            }

                            if (minX != float.PositiveInfinity)
                            {
                                _maxStrokeWidth = Math.Max(_maxStrokeWidth, p.GetLineWidth());
                                Union(new Rectangle(minX, minY, maxX - minX, maxY - minY));
                            }
                            break;
                        }
                }
            }

            public ICollection<EventType> GetSupportedEvents() =>
                new HashSet<EventType> { EventType.RENDER_TEXT, EventType.RENDER_IMAGE, EventType.RENDER_PATH };

            public Rectangle? GetBBox()
            {
                if (_bbox == null) return null;

                // pad anti-clipping pour traits
                float pad = _maxStrokeWidth * 0.5f;

                return new Rectangle(
                    _bbox.GetX() - pad,
                    _bbox.GetY() - pad,
                    _bbox.GetWidth() + 2 * pad,
                    _bbox.GetHeight() + 2 * pad
                );
            }

            private void Union(Rectangle r)
            {
                if (_bbox == null)
                {
                    _bbox = new Rectangle(r);
                    return;
                }

                float x1 = Math.Min(_bbox.GetX(), r.GetX());
                float y1 = Math.Min(_bbox.GetY(), r.GetY());
                float x2 = Math.Max(_bbox.GetX() + _bbox.GetWidth(), r.GetX() + r.GetWidth());
                float y2 = Math.Max(_bbox.GetY() + _bbox.GetHeight(), r.GetY() + r.GetHeight());

                _bbox = new Rectangle(x1, y1, x2 - x1, y2 - y1);
            }

            private static float Min(params float[] v)
            {
                float m = v[0];
                for (int i = 1; i < v.Length; i++) m = Math.Min(m, v[i]);
                return m;
            }

            private static float Max(params float[] v)
            {
                float m = v[0];
                for (int i = 1; i < v.Length; i++) m = Math.Max(m, v[i]);
                return m;
            }

            private static (float x, float y) TransformPoint(Matrix m, float x, float y)
            {
                float a = m.Get(Matrix.I11);
                float b = m.Get(Matrix.I12);
                float c = m.Get(Matrix.I21);
                float d = m.Get(Matrix.I22);
                float e = m.Get(Matrix.I31);
                float f = m.Get(Matrix.I32);

                float x2 = a * x + c * y + e;
                float y2 = b * x + d * y + f;
                return (x2, y2);
            }
        }
    }
}
