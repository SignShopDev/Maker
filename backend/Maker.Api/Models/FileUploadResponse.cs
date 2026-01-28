namespace Vinyl.Maker.Api.Models;

/// <summary>
/// Réponse après un upload de fichier réussi.
/// </summary>
public record FileUploadResponse(
    string Id,
    string FileName,
    string ContentType,
    long FileSize,
    DateTime UploadedAt);
