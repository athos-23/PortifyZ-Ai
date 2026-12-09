using System.IO.Compression;
using System.Text.Json;
using Portify.Core.Models;

namespace Portify.PortableEngine.IO;

/// <summary>
/// Gestisce la serializzazione/deserializzazione del <c>manifest.json</c> con opzioni stabili
/// e validatione minima del contenuto.
/// </summary>
public static class ManifestManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public const string ManifestFileName = "manifest.json";
    public const string ManifestFolderName = "Launcher";
    public const string AppFolderName = "App";
    public const string DataFolderName = "Data";
    public const string IconsFolderName = "Icons";

    /// <summary>
    /// Scrive il manifest in <c>packagePath/Launcher/manifest.json</c>.
    /// Crea la cartella se mancante.
    /// </summary>
    public static async Task WriteAsync(string packagePath, AppManifest manifest, CancellationToken ct = default)
    {
        if (manifest is null) throw new ArgumentNullException(nameof(manifest));
        if (string.IsNullOrWhiteSpace(packagePath))
            throw new ArgumentException("Percorso pacchetto vuoto.", nameof(packagePath));

        manifest.UpdatedAt = DateTime.UtcNow;
        var launcherDir = Path.Combine(packagePath, ManifestFolderName);
        Directory.CreateDirectory(launcherDir);
        var manifestPath = Path.Combine(launcherDir, ManifestFileName);

        await using var fs = File.Create(manifestPath);
        await JsonSerializer.SerializeAsync(fs, manifest, JsonOptions, ct);
    }

    /// <summary>
    /// Legge il manifest da una cartella pacchetto. Ritorna <c>null</c> se non presente.
    /// </summary>
    public static async Task<AppManifest?> ReadAsync(string packagePath, CancellationToken ct = default)
    {
        var manifestPath = Path.Combine(packagePath, ManifestFolderName, ManifestFileName);
        if (!File.Exists(manifestPath)) return null;

        await using var fs = File.OpenRead(manifestPath);
        try
        {
            return await JsonSerializer.DeserializeAsync<AppManifest>(fs, JsonOptions, ct);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Crea la struttura standard di un pacchetto Portify:
    /// <c>
    ///   NomeApplicazione/
    ///     App/
    ///     Data/
    ///     Launcher/
    ///     Icons/
    /// </c>
    /// </summary>
    public static void EnsurePackageStructure(string packagePath)
    {
        Directory.CreateDirectory(Path.Combine(packagePath, AppFolderName));
        Directory.CreateDirectory(Path.Combine(packagePath, DataFolderName));
        Directory.CreateDirectory(Path.Combine(packagePath, ManifestFolderName));
        Directory.CreateDirectory(Path.Combine(packagePath, IconsFolderName));
    }

    /// <summary>
    /// Crea un archivio ZIP del pacchetto per la distribuzione.
    /// </summary>
    public static async Task ZipPackageAsync(string packagePath, string zipPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(packagePath))
            throw new DirectoryNotFoundException($"Cartella pacchetto non trovata: {packagePath}");

        await Task.Run(() =>
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(packagePath, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
        }, ct);
    }
}
