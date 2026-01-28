using Microsoft.AspNetCore.Mvc;
using Vinyl.Maker.Api.Models;
using Vinyl.Maker.Api.Services;
using Vinyl.Maker.Tools.VectorFileCreator.Renderers;
using Vinyl.Maker.Tools.VectorFileCreator.Utils;

namespace Vinyl.Maker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LayoutController : ControllerBase
{
    private readonly TempFileService _tempFileService;
    private readonly ILogger<LayoutController> _logger;

    public LayoutController(TempFileService tempFileService, ILogger<LayoutController> logger)
    {
        _tempFileService = tempFileService;
        _logger = logger;
    }

    /// <summary>
    /// Génère un PDF de layout à partir des fichiers uploadés.
    /// </summary>
    /// <param name="request">Paramètres du layout</param>
    /// <returns>Fichier PDF du layout généré</returns>
    [HttpPost]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GenerateLayout([FromBody] LayoutRequest request)
    {
        try
        {
            // Valider et récupérer les fichiers
            var layoutItems = new List<LayoutItem>();
            
            foreach (var itemRequest in request.Items)
            {
                var fileInfo = _tempFileService.GetFile(itemRequest.FileId);
                if (fileInfo == null)
                {
                    return NotFound(new { error = $"Fichier non trouvé: {itemRequest.FileId}" });
                }

                var stream = _tempFileService.OpenFileStream(itemRequest.FileId);
                if (stream == null)
                {
                    return NotFound(new { error = $"Impossible d'ouvrir le fichier: {itemRequest.FileId}" });
                }

                // Créer le LayoutItem selon le type de fichier
                LayoutItem layoutItem;
                if (fileInfo.ContentType == "application/pdf")
                {
                    layoutItem = LayoutItem.FromPdf(stream, itemRequest.Quantity, fileInfo.OriginalFileName, itemRequest.FileId);
                }
                else
                {
                    // C'est une image - il faut extraire les dimensions
                    var (widthMm, heightMm) = GetImageDimensionsMm(stream, request.SheetWidthMm);
                    stream.Position = 0; // Reset après lecture des dimensions
                    
                    layoutItem = LayoutItem.FromPng(stream, widthMm, heightMm, itemRequest.Quantity, fileInfo.OriginalFileName, itemRequest.FileId);
                }

                layoutItems.Add(layoutItem);
            }

            // Configurer les options
            var options = new LayoutOptions
            {
                SheetWidthMm = request.SheetWidthMm,
                MarginMm = request.MarginMm,
                SpacingMm = request.SpacingMm,
                EnableCutLines = request.EnableCutLines,
                CutLineOverhangMm = request.CutLineOverhangMm
            };

            // Générer le layout
            var layoutMaker = new SimpleLayoutMaker();
            var document = layoutMaker.Build(layoutItems, options);

            // Rendre en PDF
            var pdfRenderer = new PdfRenderer();
            var pdfStream = pdfRenderer.ToPdfStream(document);

            _logger.LogInformation("Layout généré: {ItemCount} items, {Width}x{Height}mm", 
                request.Items.Count, document.Width, document.Height);

            // Retourner le PDF
            return File(pdfStream, "application/pdf", "layout.pdf");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("dimensions"))
        {
            // Erreur de précondition (dimensions différentes pour cut lines)
            return BadRequest(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération du layout");
            return StatusCode(500, new { error = "Erreur lors de la génération du layout" });
        }
    }

    /// <summary>
    /// Extrait les dimensions d'une image en mm.
    /// Utilise le DPI de l'image si disponible, sinon utilise une heuristique basée sur la largeur de la feuille.
    /// </summary>
    private static (float widthMm, float heightMm) GetImageDimensionsMm(Stream imageStream, float sheetWidthMm)
    {
        using var image = SkiaSharp.SKBitmap.Decode(imageStream);
        if (image == null)
            throw new InvalidOperationException("Impossible de décoder l'image");

        // Par défaut, supposer 96 DPI si pas d'info
        // 1 inch = 25.4 mm
        const float defaultDpi = 96f;
        const float mmPerInch = 25.4f;

        float widthMm = image.Width * mmPerInch / defaultDpi;
        float heightMm = image.Height * mmPerInch / defaultDpi;

        return (widthMm, heightMm);
    }
}
