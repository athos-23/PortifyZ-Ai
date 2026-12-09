using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;
using Portify.Core.Enums;
using Portify.Core.Exceptions;
using Portify.Core.Interfaces;
using Portify.Core.Models;
using Portify.PortableEngine.IO;
using Portify.PortableEngine.Security;
using Portify.PortableEngine.Services;

namespace Portify.PortableEngine;

/// <summary>
/// Implementazione di <see cref="IPortableEngine"/>. Motore autonomo di creazione/verifica
/// pacchetti portable. NON dipende da alcuna UI né da Portify.App.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class PortableEngine : IPortableEngine
{
    private readonly ICompatibilityChecker _compatibilityChecker;
    private readonly IconManager _iconManager;

    public PortableEngine()
        : this(new CompatibilityChecker(), new IconManager())
    {
    }

    /// <summary>Costruttore con dipendenze iniettabili (utile per test).</summary>
    public PortableEngine(ICompatibilityChecker compatibilityChecker, IconManager iconManager)
    {
        _compatibilityChecker = compatibilityChecker ?? throw new ArgumentNullException(nameof(compatibilityChecker));
        _iconManager = iconManager ?? throw new ArgumentNullException(nameof(iconManager));
    }

    /// <inheritdoc />
    public async Task<CompatibilityInfo> AnalyzeAsync(PackageBuildRequest request, CancellationToken ct = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        PathGuard.ValidateAbsolutePath(request.SourcePath);

        return request.SourceType switch
        {
            PackageSourceType.Folder => await _compatibilityChecker.CheckFolderAsync(request.SourcePath, request.RelativeExecutable, ct),
            PackageSourceType.ExeInstaller => await _compatibilityChecker.CheckInstallerAsync(request.SourcePath, ct),
            PackageSourceType.MsiInstaller => await _compatibilityChecker.CheckInstallerAsync(request.SourcePath, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(request.SourceType))
        };
    }

    /// <inheritdoc />
    public async Task<PackageBuildResult> BuildAsync(PackageBuildRequest request, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        var sw = Stopwatch.StartNew();

        try
        {
            PathGuard.ValidateAbsolutePath(request.SourcePath);
            PathGuard.ValidateAbsolutePath(request.DestinationPath);

            progress?.Report((5, "Analisi compatibilità in corso..."));
            var compatibility = await AnalyzeAsync(request, ct);

            if (compatibility.Level == CompatibilityLevel.NotPortable && !request.DryRun)
                throw new NotPortableException(compatibility);

            // Cartella pacchetto = DestinationPath/AppName
            var packagePath = Path.Combine(request.DestinationPath, SafeFolderName(request.AppName));
            ManifestManager.EnsurePackageStructure(packagePath);

            progress?.Report((20, "Copia dei file dell'applicazione..."));
            var appFolder = Path.Combine(packagePath, ManifestManager.AppFolderName);

            switch (request.SourceType)
            {
                case PackageSourceType.Folder:
                    await CopyFolderAsync(request.SourcePath, appFolder, progress, 20, 60, ct);
                    break;

                case PackageSourceType.ExeInstaller:
                case PackageSourceType.MsiInstaller:
                    if (request.DryRun)
                    {
                        progress?.Report((50, "DryRun: installer non eseguito. Copia del solo installer in App/Installer/."));
                        var installerDir = Path.Combine(appFolder, "Installer");
                        Directory.CreateDirectory(installerDir);
                        File.Copy(request.SourcePath, Path.Combine(installerDir, Path.GetFileName(request.SourcePath)), overwrite: true);
                    }
                    else
                    {
                        // Snapshot mode non eseguito senza consenso esplicito: ci limitiamo a copiare l'installer.
                        // L'utente deve eseguire l'installazione manualmente in una cartella e poi usare SourceType.Folder.
                        progress?.Report((40, "Installer non eseguito automaticamente: copia del solo installer in App/Installer/."));
                        var installerDir = Path.Combine(appFolder, "Installer");
                        Directory.CreateDirectory(installerDir);
                        File.Copy(request.SourcePath, Path.Combine(installerDir, Path.GetFileName(request.SourcePath)), overwrite: true);
                        compatibility.Issues.Add(new CompatibilityIssue
                        {
                            Code = "INSTALLER_NOT_RUN",
                            Severity = IssueSeverity.Warning,
                            Message = "L'installer non è stato eseguito automaticamente. Esegui l'installazione in una cartella e usa 'Importa cartella' per creare il pacchetto portable completo."
                        });
                    }
                    break;
            }

            progress?.Report((70, "Gestione icona personalizzata..."));
            string iconRelPath = string.Empty;
            if (!string.IsNullOrWhiteSpace(request.CustomIconPath) && File.Exists(request.CustomIconPath))
            {
                iconRelPath = await _iconManager.ImportIconAsync(request.CustomIconPath, packagePath, ct);
            }
            else if (request.SourceType == PackageSourceType.Folder && !string.IsNullOrWhiteSpace(request.RelativeExecutable))
            {
                var exeAbs = Path.Combine(request.SourcePath, request.RelativeExecutable);
                if (File.Exists(exeAbs))
                {
                    var extracted = await ExtractOriginalIconAsync(exeAbs, packagePath, ct);
                    if (extracted is not null) iconRelPath = extracted;
                }
            }

            progress?.Report((85, "Generazione manifest..."));
            var manifest = new AppManifest
            {
                Name = request.AppName,
                Version = request.AppVersion,
                ExecutablePath = string.IsNullOrWhiteSpace(request.RelativeExecutable) ? string.Empty : request.RelativeExecutable,
                IconPath = iconRelPath,
                Category = request.Category,
                PortabilityMode = request.Mode,
                Compatibility = compatibility,
                CreatedAt = DateTime.UtcNow
            };

            await ManifestManager.WriteAsync(packagePath, manifest, ct);

            progress?.Report((95, "Verifica finale..."));
            var ok = await VerifyAsync(packagePath, ct);

            sw.Stop();
            return new PackageBuildResult
            {
                Success = ok,
                PackagePath = packagePath,
                ManifestPath = Path.Combine(packagePath, ManifestManager.ManifestFolderName, ManifestManager.ManifestFileName),
                Compatibility = compatibility,
                Warnings = compatibility.Issues.Where(i => i.Severity == IssueSeverity.Warning).Select(i => i.Message).ToList(),
                Elapsed = sw.Elapsed
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotPortableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new PackageBuildResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                Elapsed = sw.Elapsed
            };
        }
    }

    /// <inheritdoc />
    public async Task<bool> VerifyAsync(string packagePath, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(packagePath);
        if (!Directory.Exists(validated)) return false;

        var manifest = await ManifestManager.ReadAsync(validated, ct);
        if (manifest is null) return false;

        // Verifica la struttura minima
        var appDir = Path.Combine(validated, ManifestManager.AppFolderName);
        var dataDir = Path.Combine(validated, ManifestManager.DataFolderName);
        if (!Directory.Exists(appDir) || !Directory.Exists(dataDir)) return false;

        // Verifica eseguibile (se indicato)
        if (!string.IsNullOrWhiteSpace(manifest.ExecutablePath))
        {
            var exe = Path.Combine(appDir, manifest.ExecutablePath);
            if (!File.Exists(exe)) return false;
        }

        // Il campo Checksum è riservato a future estensioni (signature del pacchetto).
        // In questa versione non viene ricalcolato sui file: la verifica si basa sulla
        // presenza di struttura + manifest + eseguibile principale.

        return true;
    }

    /// <inheritdoc />
    public async Task<string?> ExtractOriginalIconAsync(string sourcePath, string outputDir, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(sourcePath);
        var ext = Path.GetExtension(validated).ToLowerInvariant();
        if (ext is not (".exe" or ".dll" or ".msi")) return null;

        try
        {
            return await _iconManager.ImportIconAsync(validated, outputDir, ct);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // ---------- helpers ----------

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
            progress?.Report((pct, $"Copia file {copied}/{total}"));
        }

        await Task.CompletedTask;
    }

    private static string SafeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new System.Text.StringBuilder();
        foreach (var c in name.Trim())
        {
            sb.Append(invalid.Contains(c) ? '_' : c);
        }
        var result = sb.ToString().Trim();
        return string.IsNullOrWhiteSpace(result) ? "App" : result;
    }
}
