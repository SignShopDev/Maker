using System.Collections.Concurrent;

namespace Vinyl.Maker.Api.Services;

/// <summary>
/// Informations sur un fichier temporaire.
/// </summary>
public record TempFileInfo(
    string Id,
    string OriginalFileName,
    string FilePath,
    string ContentType,
    DateTime UploadedAt,
    long FileSize);

/// <summary>
/// Service pour gérer les fichiers temporaires avec suppression automatique.
/// </summary>
public class TempFileService : IDisposable
{
    private readonly string _tempDirectory;
    private readonly TimeSpan _fileLifetime;
    private readonly ConcurrentDictionary<string, TempFileInfo> _files = new();
    private readonly ILogger<TempFileService> _logger;

    public TempFileService(ILogger<TempFileService> logger, IConfiguration configuration)
    {
        _logger = logger;
        
        // Répertoire temp configurable, sinon utilise le temp système
        _tempDirectory = configuration["TempFiles:Directory"] 
            ?? Path.Combine(Path.GetTempPath(), "VinylMakerApi");
        
        // Durée de vie des fichiers (défaut: 1 jour)
        var lifetimeHours = configuration.GetValue<int>("TempFiles:LifetimeHours", 24);
        _fileLifetime = TimeSpan.FromHours(lifetimeHours);

        // Créer le répertoire s'il n'existe pas
        Directory.CreateDirectory(_tempDirectory);
        
        _logger.LogInformation("TempFileService initialized. Directory: {Dir}, Lifetime: {Lifetime}h", 
            _tempDirectory, lifetimeHours);
    }

    /// <summary>
    /// Sauvegarde un fichier uploadé et retourne son ID.
    /// </summary>
    public async Task<TempFileInfo> SaveFileAsync(Stream fileStream, string originalFileName, string contentType)
    {
        var id = Guid.NewGuid().ToString("N");
        var extension = Path.GetExtension(originalFileName);
        var fileName = $"{id}{extension}";
        var filePath = Path.Combine(_tempDirectory, fileName);

        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await fileStream.CopyToAsync(fs);

        var fileInfo = new TempFileInfo(
            Id: id,
            OriginalFileName: originalFileName,
            FilePath: filePath,
            ContentType: contentType,
            UploadedAt: DateTime.UtcNow,
            FileSize: fs.Length
        );

        _files[id] = fileInfo;
        
        _logger.LogInformation("File saved: {Id} ({FileName}, {Size} bytes)", id, originalFileName, fs.Length);
        
        return fileInfo;
    }

    /// <summary>
    /// Récupère les informations d'un fichier par son ID.
    /// </summary>
    public TempFileInfo? GetFile(string id)
    {
        return _files.TryGetValue(id, out var info) ? info : null;
    }

    /// <summary>
    /// Ouvre un stream en lecture pour un fichier.
    /// </summary>
    public Stream? OpenFileStream(string id)
    {
        var info = GetFile(id);
        if (info == null || !File.Exists(info.FilePath))
            return null;

        // Ouvre le fichier, copie son contenu en mémoire, puis ferme le fichier.
        using var fs = new FileStream(info.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        var ms = new MemoryStream();
        fs.CopyTo(ms);
        ms.Position = 0; // important: revenir au début

        return ms;
    }

    /// <summary>
    /// Supprime un fichier.
    /// </summary>
    public bool DeleteFile(string id)
    {
        if (!_files.TryRemove(id, out var info))
            return false;

        try
        {
            if (File.Exists(info.FilePath))
                File.Delete(info.FilePath);
            
            _logger.LogInformation("File deleted: {Id}", id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete file: {Id}", id);
            return false;
        }
    }

    /// <summary>
    /// Nettoie les fichiers expirés.
    /// </summary>
    public int CleanupExpiredFiles()
    {
        var now = DateTime.UtcNow;
        var expiredIds = _files
            .Where(kvp => now - kvp.Value.UploadedAt > _fileLifetime)
            .Select(kvp => kvp.Key)
            .ToList();

        int deleted = 0;
        foreach (var id in expiredIds)
        {
            if (DeleteFile(id))
                deleted++;
        }

        if (deleted > 0)
            _logger.LogInformation("Cleaned up {Count} expired files", deleted);

        return deleted;
    }

    /// <summary>
    /// Liste tous les fichiers actifs.
    /// </summary>
    public IEnumerable<TempFileInfo> GetAllFiles() => _files.Values;

    public void Dispose()
    {
        // Optionnel: nettoyer tous les fichiers au shutdown
        // foreach (var id in _files.Keys.ToList())
        //     DeleteFile(id);
    }
}

/// <summary>
/// Background service pour nettoyer périodiquement les fichiers expirés.
/// </summary>
public class TempFileCleanupService : BackgroundService
{
    private readonly TempFileService _tempFileService;
    private readonly ILogger<TempFileCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval;

    public TempFileCleanupService(
        TempFileService tempFileService, 
        ILogger<TempFileCleanupService> logger,
        IConfiguration configuration)
    {
        _tempFileService = tempFileService;
        _logger = logger;
        
        // Intervalle de nettoyage (défaut: 1 heure)
        var intervalMinutes = configuration.GetValue<int>("TempFiles:CleanupIntervalMinutes", 60);
        _cleanupInterval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TempFileCleanupService started. Interval: {Interval}min", _cleanupInterval.TotalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_cleanupInterval, stoppingToken);
                _tempFileService.CleanupExpiredFiles();
            }
            catch (OperationCanceledException)
            {
                // Shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during temp file cleanup");
            }
        }
    }
}
