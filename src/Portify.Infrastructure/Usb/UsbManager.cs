using System.IO;
using System.Runtime.Versioning;
using Portify.Core.Exceptions;
using Portify.Core.Interfaces;
using Portify.Core.Models;

namespace Portify.Infrastructure.Usb;

/// <summary>
/// Rilevamento unità USB ed esportazione di app portable. Windows-only.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UsbManager : IUsbManager
{
    private readonly IAppRepository _repo;

    public UsbManager(IAppRepository repo)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    }

    /// <inheritdoc />
    public IReadOnlyList<UsbDrive> ListDrives()
    {
        var result = new List<UsbDrive>();
        foreach (var di in DriveInfo.GetDrives())
        {
            // Consideriamo "removibili" le unità USB (DriveType.Removable).
            // DriveType non ha un valore USB dedicato.
            if (di.DriveType != DriveType.Removable) continue;
            if (!di.IsReady) continue;
            try
            {
                result.Add(new UsbDrive
                {
                    DriveLetter = di.Name,
                    Label = di.VolumeLabel,
                    FileSystem = di.DriveFormat,
                    TotalBytes = di.TotalSize,
                    FreeBytes = di.AvailableFreeSpace,
                    IsRemovable = true
                });
            }
            catch (IOException) { /* ignore */ }
            catch (UnauthorizedAccessException) { /* ignore */ }
        }
        return result;
    }

    /// <inheritdoc />
    public async Task ExportAppToUsbAsync(string appId, string driveLetter, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default)
    {
        var app = await _repo.GetByIdAsync(appId, ct) ?? throw new AppNotFoundException(appId);
        var drive = ListDrives().FirstOrDefault(d => d.DriveLetter.Equals(driveLetter, StringComparison.OrdinalIgnoreCase))
            ?? throw new UsbOperationException($"Unità USB non trovata o non pronta: {driveLetter}");

        var appSize = AppSize(app.PackagePath);
        if (appSize > drive.FreeBytes)
            throw new UsbOperationException($"Spazio insufficiente su {driveLetter}. Necessari: {appSize} byte, disponibili: {drive.FreeBytes} byte.");

        var destRoot = Path.Combine(driveLetter.TrimEnd('\\', '/'), "Portify", "Apps", app.Name);
        Directory.CreateDirectory(destRoot);

        progress?.Report((10, "Copia dei file..."));
        await CopyFolderAsync(app.PackagePath, destRoot, progress, 10, 90, ct);

        progress?.Report((95, "Verifica..."));
        // Verifica minima: presenza del manifest
        var launcherDir = Path.Combine(destRoot, "Launcher");
        if (!Directory.Exists(launcherDir))
            throw new UsbOperationException("Esportazione fallita: manifest mancante.");

        progress?.Report((100, "Esportazione completata."));
    }

    public async Task SyncAppToUsbAsync(string appId, string driveLetter, CancellationToken ct = default)
    {
        var app = await _repo.GetByIdAsync(appId, ct) ?? throw new AppNotFoundException(appId);
        var destRoot = Path.Combine(driveLetter.TrimEnd('\\', '/'), "Portify", "Apps", app.Name);
        if (!Directory.Exists(destRoot))
        {
            await ExportAppToUsbAsync(appId, driveLetter, null, ct);
            return;
        }

        // Sync: copia selettiva dei file più recenti
        foreach (var file in Directory.EnumerateFiles(app.PackagePath, "*.*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var rel = Path.GetRelativePath(app.PackagePath, file);
            var dest = Path.Combine(destRoot, rel);
            if (!File.Exists(dest) || File.GetLastWriteTimeUtc(file) > File.GetLastWriteTimeUtc(dest))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, overwrite: true);
            }
        }
    }

    // ---------- helpers ----------

    private static long AppSize(string packagePath)
    {
        if (!Directory.Exists(packagePath)) return 0;
        return new DirectoryInfo(packagePath).EnumerateFiles("*.*", SearchOption.AllDirectories).Sum(f => f.Length);
    }

    private static async Task CopyFolderAsync(string source, string destination, IProgress<(int, string)>? progress, int fromPct, int toPct, CancellationToken ct)
    {
        Directory.CreateDirectory(destination);
        var allFiles = Directory.EnumerateFiles(source, "*.*", SearchOption.AllDirectories).ToList();
        int total = allFiles.Count;
        int copied = 0;
        foreach (var file in allFiles)
        {
            ct.ThrowIfCancellationRequested();
            var rel = Path.GetRelativePath(source, file);
            var dest = Path.Combine(destination, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
            copied++;
            int pct = total == 0 ? toPct : fromPct + (int)((toPct - fromPct) * (copied / (double)total));
            progress?.Report((pct, $"Copia {copied}/{total}"));
        }
        await Task.CompletedTask;
    }
}
