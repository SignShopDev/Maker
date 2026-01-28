using iText.Kernel.Colors;
using iText.Kernel.Pdf.Colorspace;
using iText.Kernel.Pdf.Function;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vinyl.Maker.Tools.PdfTools
{
    public class PdfColorTool
    {
        public static PdfSpecialCs.Separation CreateCmykColorSpace(string spotName, float c, float m, float y, float k)
        {
            double[] c0 = new double[] { 0, 0, 0, 0 };
            double[] c1 = new double[] { c, m, y, k };
            IPdfFunction pdfFunction = new PdfType2Function(new double[] { 0, 1 },
                    null, c0, c1, 1);


            PdfSpecialCs.Separation cs = new PdfSpecialCs.Separation(spotName,
                    new DeviceCmyk(c, m, y, k).GetColorSpace(), pdfFunction);

            return cs;
        }
    }
}
