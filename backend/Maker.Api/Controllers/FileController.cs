using Microsoft.AspNetCore.Mvc;
using Vinyl.Maker.Api.Models;
using Vinyl.Maker.Api.Services;

namespace Vinyl.Maker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FileController : ControllerBase
{
    private readonly TempFileService _tempFileService;
    private readonly ILogger<FileController> _logger;

    // Types de fichiers acceptés
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/png",
        "image/jpeg",
        "image/jpg",
        "image/gif",
        "image/webp",
        "image/tiff"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".tiff", ".tif"
    };

    // Taille max: 50 MB
    private const long MaxFileSize = 50 * 1024 * 1024;

    public FileController(TempFileService tempFileService, ILogger<FileController> logger)
    {
        _tempFileService = tempFileService;
        _logger = logger;
    }

    /// <summary>
    /// Upload un fichier PDF ou image.
    /// </summary>
    /// <param name="file">Fichier à uploader (PDF ou image)</param>
    /// <returns>ID du fichier uploadé</returns>
    [HttpPost("upload")]
    [RequestSizeLimit(MaxFileSize)]
    [ProducesResponseType(typeof(FileUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "Aucun fichier fourni" });
        }

        // Vérifier la taille
        if (file.Length > MaxFileSize)
        {
            return BadRequest(new { error = $"Fichier trop volumineux. Maximum: {MaxFileSize / 1024 / 1024} MB" });
        }

        // Vérifier l'extension
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new { error = $"Extension non supportée: {extension}. Extensions autorisées: {string.Join(", ", AllowedExtensions)}" });
        }

        // Vérifier le content type
        if (!AllowedContentTypes.Contains(file.ContentType))
        {
            return BadRequest(new { error = $"Type de fichier non supporté: {file.ContentType}" });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var fileInfo = await _tempFileService.SaveFileAsync(stream, file.FileName, file.ContentType);

            return Ok(new FileUploadResponse(
                Id: fileInfo.Id,
                FileName: fileInfo.OriginalFileName,
                ContentType: fileInfo.ContentType,
                FileSize: fileInfo.FileSize,
                UploadedAt: fileInfo.UploadedAt
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'upload du fichier: {FileName}", file.FileName);
            return StatusCode(500, new { error = "Erreur lors de l'upload du fichier" });
        }
    }

    /// <summary>
    /// Récupère les informations d'un fichier.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(FileUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetInfo(string id)
    {
        var fileInfo = _tempFileService.GetFile(id);
        if (fileInfo == null)
        {
            return NotFound(new { error = "Fichier non trouvé ou expiré" });
        }

        return Ok(new FileUploadResponse(
            Id: fileInfo.Id,
            FileName: fileInfo.OriginalFileName,
            ContentType: fileInfo.ContentType,
            FileSize: fileInfo.FileSize,
            UploadedAt: fileInfo.UploadedAt
        ));
    }

    /// <summary>
    /// Supprime un fichier.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(string id)
    {
        if (_tempFileService.DeleteFile(id))
        {
            return NoContent();
        }

        return NotFound(new { error = "Fichier non trouvé" });
    }
}
