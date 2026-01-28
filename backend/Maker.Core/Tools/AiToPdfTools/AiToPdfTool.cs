using System;
using System.IO;
using Ghostscript.NET;
using Ghostscript.NET.Processor;

namespace Vinyl.Maker.Tools.AiToPdfTools
{
    public class AiToPdfTool
    {
        public Stream AiToPdfTools(Stream aiInputStream)
        {
            if (aiInputStream == null) throw new ArgumentNullException(nameof(aiInputStream));
            if (!aiInputStream.CanRead) throw new ArgumentException("Le stream d'entrée doit être lisible.", nameof(aiInputStream));

            string? inputPath = null;
            string? outputPath = null;
            try
            {
                inputPath = Path.Combine(Path.GetTempPath(), $"ai2pdf-{Guid.NewGuid():N}.ai");
                outputPath = Path.Combine(Path.GetTempPath(), $"ai2pdf-{Guid.NewGuid():N}.pdf");

                using (var fs = new FileStream(inputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (aiInputStream.CanSeek) aiInputStream.Position = 0;
                    aiInputStream.CopyTo(fs);
                }

                var gsVersion = GhostscriptVersionInfo.GetLastInstalledVersion();

                if (gsVersion == null)
                    throw new InvalidOperationException("Ghostscript n'est pas installé ou introuvable sur ce système.");

                var switches = new string[]
                {
                    "-q",
                    "-dSAFER",
                    "-dNOPAUSE",
                    "-dBATCH",
                    "-sDEVICE=pdfwrite",
                    "-dCompatibilityLevel=1.7",
                    "-dPDFSETTINGS=/prepress",
                    $"-sOutputFile={outputPath}",
                    inputPath
                };

                using (var processor = new GhostscriptProcessor(gsVersion, true))
                {
                    processor.StartProcessing(switches, null);
                }

                var pdfStream = new MemoryStream();
                using (var of = new FileStream(outputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    of.CopyTo(pdfStream);
                }
                pdfStream.Position = 0;
                return pdfStream;
            }
            finally
            {
                try { if (!string.IsNullOrEmpty(inputPath) && File.Exists(inputPath)) File.Delete(inputPath); } catch { }
                try { if (!string.IsNullOrEmpty(outputPath) && File.Exists(outputPath)) File.Delete(outputPath); } catch { }
            }
        }
    }
}
