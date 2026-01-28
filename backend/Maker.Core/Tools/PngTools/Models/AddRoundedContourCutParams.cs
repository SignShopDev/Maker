namespace Vinyl.Maker.Tools.PngTools
{
    public class AddRoundedContourCutParams
    {
        public float TargetWidthPts { get; set; } = 300f;
        public double AlphaThreshold { get; set; } = 8;
        public double MorphRadiusPx { get; set; } = 2.0;
        public double BlurSigmaPx { get; set; } = 1.2;
        public double SimplifyEpsilonPx { get; set; } = 1.6;
        public double? OffsetOutsideMm { get; set; }
        public double? OffsetOutsidePercent { get; set; } = 5.0; // % de la largeur placée
        public double StrokeWidthPts { get; set; } = 0.25;
        public double ArcTolerancePx { get; set; } = 1.6;
        public double CleanTolerancePx { get; set; } = 1.5;
        public bool UseBezierSmoothing { get; set; } = true; // dessiner en courbes Bézier
        public double BezierTension { get; set; } = 1.0;     // 1.0 => facteur Catmull-Rom standard (1/6)
        public double BezierMaxHandleScale { get; set; } = 0.5; // clamp poignée: <= 50% de la plus courte arête adjacente
        public double BezierColinearCosThreshold { get; set; } = 0.998; // si trop colinéaire: tracer en ligne
    }
}