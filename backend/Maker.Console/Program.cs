using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Vinyl.Maker.Tools.PdfTools;

namespace Vinyl.Maker.Cls
{
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                ConsoleClearWithHeader();
                WriteBanner("Vinyl Maker - AutoLayout", ConsoleColor.Cyan);

                var current = Directory.GetCurrentDirectory();
                var inputDir = Path.Combine(current, "ToPlaces");
                if (!Directory.Exists(inputDir))
                {
                    WriteError($"Dossier introuvable: {inputDir}");
                    return;
                }

                var pdfFiles = Directory.EnumerateFiles(inputDir, "*.pdf", SearchOption.TopDirectoryOnly)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (pdfFiles.Count == 0)
                {
                    WriteWarn("Aucun PDF trouvé dans ./ToPlaces.");
                    return;
                }

                WriteInfo($"Trouvé {pdfFiles.Count} fichier(s) PDF:", ConsoleColor.DarkGray);
                foreach (var f in pdfFiles)
                {
                    WriteInfo(" - " + Path.GetFileName(f), ConsoleColor.DarkGray);
                }

                var items = pdfFiles
                    .Select(path => new PdfTools.LayoutItem(path, PromptQuantityFor(path, ParseQuantityFromName(path))))
                    .ToList();

                int total = items.Sum(i => Math.Max(0, i.Quantity));
                if (total <= 0)
                {
                    WriteWarn("Toutes les quantités sont nulles. Ajoutez x{n} dans les noms de fichiers ou laissez par défaut (1).");
                    return;
                }

                Console.Write("Nom du layout (sans extension): ");
                var layoutName = (Console.ReadLine() ?? "layout").Trim();
                if (string.IsNullOrWhiteSpace(layoutName)) layoutName = "layout";

                Console.Write("Largeur de la planche en pouces (par défaut 52): ");
                var widthInput = Console.ReadLine();
                int pdfWidthInInch = 52;
                if (!string.IsNullOrWhiteSpace(widthInput) && int.TryParse(widthInput, out var w) && w > 0)
                    pdfWidthInInch = w;

                var outputDir = current; // même dossier que l'exécutable
                var outputPath = Path.Combine(outputDir, layoutName + ".pdf");

                // Affiche une progression simple pendant la génération
                RunWithSpinner(() => PdfTools.AutoLayout(items, outputPath, pdfWidthInInch), $"Création du layout '{layoutName}'...");

                var finalPath = Path.Combine(outputDir, $"{layoutName}-x{total}.pdf");
                WriteSuccess($"Terminé → {Path.GetFileName(finalPath)}");
                OpenInExplorer(finalPath);
            }
            catch (Exception ex)
            {
                WriteError("Erreur: " + ex.Message);
            }
        }

        private static int ParseQuantityFromName(string filePath)
        {
            // Recherche x{n} dans le nom (ex: label-x12.pdf, label x12.pdf)
            var name = Path.GetFileNameWithoutExtension(filePath) ?? string.Empty;
            var m = Regex.Matches(name, "x(\\d+)", RegexOptions.IgnoreCase)
                         .Cast<Match>()
                         .LastOrDefault();
            if (m != null && m.Success && int.TryParse(m.Groups[1].Value, out var q) && q > 0)
                return q;
            return 1;
        }

        private static int PromptQuantityFor(string filePath, int defaultQty)
        {
            var name = Path.GetFileName(filePath);
            if (defaultQty <= 0) defaultQty = 1;
            while (true)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write($"Quantité pour {name} [défaut {defaultQty}]: ");
                Console.ResetColor();
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) return defaultQty;
                if (int.TryParse(input, out var q) && q >= 0) return q;
                WriteWarn("Entrée invalide. Veuillez entrer un entier >= 0.");
            }
        }

        private static void ConsoleClearWithHeader()
        {
            try { Console.Clear(); } catch { }
        }

        private static void WriteBanner(string text, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(new string('═', Math.Max(20, text.Length + 4)));
            Console.WriteLine($"  {text}");
            Console.WriteLine(new string('═', Math.Max(20, text.Length + 4)));
            Console.ResetColor();
        }

        private static void WriteInfo(string text, ConsoleColor? color = null)
        {
            if (color.HasValue) Console.ForegroundColor = color.Value;
            Console.WriteLine(text);
            if (color.HasValue) Console.ResetColor();
        }

        private static void WriteWarn(string text)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        private static void WriteError(string text)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        private static void WriteSuccess(string text)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        private static void RunWithSpinner(Action action, string message)
        {
            var frames = new[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
            var t = System.Threading.Tasks.Task.Run(action);
            int i = 0;
            while (!t.IsCompleted)
            {
                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.Write($"\r{frames[i % frames.Length]} {message}   ");
                Console.ResetColor();
                System.Threading.Thread.Sleep(80);
                i++;
            }
            Console.Write("\r");
            t.GetAwaiter().GetResult();
        }

        private static void OpenInExplorer(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    var psi = new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"")
                    {
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    // Reveal in Finder
                    var psi = new ProcessStartInfo("open", $"-R \"{path}\"")
                    {
                        UseShellExecute = false
                    };
                    Process.Start(psi);
                }
                else
                {
                    // Linux: open the containing folder with xdg-open
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        var psi = new ProcessStartInfo("xdg-open", $"\"{dir}\"")
                        {
                            UseShellExecute = false
                        };
                        Process.Start(psi);
                    }
                }
            }
            catch { }
        }
    }
}
