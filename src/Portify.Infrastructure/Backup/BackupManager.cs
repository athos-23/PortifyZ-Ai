using System.IO.Compression;
using Portify.Core.Exceptions;
using Portify.Core.Interfaces;
using Portify.Core.Models;

namespace Portify.Infrastructure.Backup;

/// <summary>
/// Backup/restore della libreria Portify tramite archivi ZIP.
/// </summary>
public sealed class BackupManager : IBackupManager
{
    private readonly IAppRepository _repo;
    private readonly string _libraryRoot;

    public BackupManager(IAppRepository repo, string libraryRoot)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _libraryRoot = libraryRoot ?? throw new ArgumentNullException(nameof(libraryRoot));
    }

    /// <inheritdoc />
    public async Task<string> BackupAllAsync(string destinationArchive, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default)
    {
        var apps = await _repo.ListAsync(ct);
        return await BackupAsync(apps.Select(a => a.Id).ToList(), destinationArchive, ct);
    }

    /// <inheritdoc />
    public async Task<string> BackupAsync(IReadOnlyList<string> appIds, string destinationArchive, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(destinationArchive))
            throw new ArgumentException("Percorso archivio vuoto.", nameof(destinationArchive));

        var dir = Path.GetDirectoryName(destinationArchive);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        if (File.Exists(destinationArchive)) File.Delete(destinationArchive);

        using var zip = ZipFile.Open(destinationArchive, ZipArchiveMode.Create);
        var manifestEntry = zip.CreateEntry("portify-backup.json");
        await using (var ms = manifestEntry.Open())
        {
            await using var sw = new StreamWriter(ms);
            await sw.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
            {
                format = "portify-backup",
                version = 1,
                createdAt = DateTime.UtcNow,
                appIds
            }));
        }

        foreach (var id in appIds)
        {
            ct.ThrowIfCancellationRequested();
            var app = await _repo.GetByIdAsync(id, ct) ?? throw new AppNotFoundException(id);
            if (!Directory.Exists(app.PackagePath)) continue;
            var entries = Directory.EnumerateFiles(app.PackagePath, "*.*", SearchOption.AllDirectories).ToList();
            foreach (var file in entries)
            {
                var rel = Path.GetRelativePath(app.PackagePath, file);
                zip.CreateEntryFromFile(file, Path.Combine("apps", app.Name, rel));
            }
        }

        return destinationArchive;
    }

    /// <inheritdoc />
    public async Task RestoreAsync(string archivePath, string? targetFolder = null, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default)
    {
        if (!File.Exists(archivePath))
            throw new FileNotFoundException($"Archivio non trovato: {archivePath}");

        targetFolder ??= _libraryRoot;
        Directory.CreateDirectory(targetFolder);

        using var zip = ZipFile.OpenRead(archivePath);
        var total = zip.Entries.Count;
        int i = 0;
        foreach (var entry in zip.Entries)
        {
            ct.ThrowIfCancellationRequested();
            i++;
            if (!entry.FullName.StartsWith("apps/", StringComparison.OrdinalIgnoreCase)) continue;

            var rel = entry.FullName["apps/".Length..];
            var dest = Path.Combine(targetFolder, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);
            progress?.Report((i * 100 / total, $"Ripristino {i}/{total}"));
        }
        await Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> VerifyArchiveAsync(string archivePath, CancellationToken ct = default)
    {
        if (!File.Exists(archivePath)) return Task.FromResult(false);
        try
        {
            using var zip = ZipFile.OpenRead(archivePath);
            var manifest = zip.GetEntry("portify-backup.json");
            return Task.FromResult(manifest is not null);
        }
        catch (InvalidDataException) { return Task.FromResult(false); }
        catch (IOException) { return Task.FromResult(false); }
    }
}
