using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;
using Portify.Core.Enums;
using Portify.Core.Interfaces;
using Portify.Core.Models;
using Portify.PortableEngine.Security;

namespace Portify.PortableEngine.Services;

/// <summary>
/// Analizza un programma (cartella o installer) e produce un <see cref="CompatibilityInfo"/>.
/// NON esegue installer. NON modifica il sistema.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class CompatibilityChecker : ICompatibilityChecker
{
    private static readonly string[] SystemPaths =
    {
        @"C:\Windows",
        @"C:\Program Files",
        @"C:\Program Files (x86)",
        @"C:\ProgramData"
    };

    private static readonly string[] PortableUnfriendlyExtensions =
        { ".sys", ".drv" }; // driver

    private static readonly string[] ServiceIndicators =
        { ".service", "Services.exe" };

    /// <inheritdoc />
    public async Task<CompatibilityInfo> CheckFolderAsync(string folderPath, string? mainExecutable = null, CancellationToken ct = default)
    {
        var root = PathGuard.ValidateAbsolutePath(folderPath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Cartella non trovata: {root}");

        var info = new CompatibilityInfo { Level = CompatibilityLevel.Full, Score = 100, Issues = new() };

        await Task.Run(() =>
        {
            // 1) Presenza di driver / file .sys
            foreach (var file in EnumerateSafe(root, "*.*", ct))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (PortableUnfriendlyExtensions.Contains(ext))
                {
                    info.Issues.Add(new CompatibilityIssue
                    {
                        Code = "DRIVER_FILE",
                        Severity = IssueSeverity.Critical,
                        Message = "Rilevato file driver (.sys/.drv). I driver richiedono installazione e non sono portable.",
                        Detail = file
                    });
                }
            }

            // 2) Percorsi assoluti hard-coded: cerca file di configurazione testuali (ini, cfg, xml, json) con percorsi assoluti
            foreach (var cfgFile in EnumerateSafe(root, "*.ini", ct)
                .Concat(EnumerateSafe(root, "*.cfg", ct))
                .Concat(EnumerateSafe(root, "*.config", ct))
                .Take(50))
            {
                ScanForAbsolutePaths(cfgFile, info);
            }

            // 3) Manifest UWP / MSIX non supportati
            if (File.Exists(Path.Combine(root, "AppxManifest.xml")))
            {
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "UWP_PACKAGE",
                    Severity = IssueSeverity.Error,
                    Message = "Rilevato pacchetto UWP/MSIX (AppxManifest.xml). Non è convertibile in portable con copia file.",
                    Detail = Path.Combine(root, "AppxManifest.xml")
                });
            }

            // 4) Esistenza di un eseguibile principale
            if (!string.IsNullOrWhiteSpace(mainExecutable))
            {
                var exe = Path.Combine(root, mainExecutable);
                if (!File.Exists(exe))
                {
                    info.Issues.Add(new CompatibilityIssue
                    {
                        Code = "MAIN_EXE_MISSING",
                        Severity = IssueSeverity.Error,
                        Message = "L'eseguibile principale indicato non esiste nella cartella.",
                        Detail = exe
                    });
                }
                else
                {
                    ScanExeDependencies(exe, info);
                }
            }

            // 5) Sotto-cartelle che sembrano indicare installazione system-wide (es. Common Files, Redist)
            if (Directory.EnumerateDirectories(root, "Redist", SearchOption.TopDirectoryOnly).Any())
            {
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "REDIST_FOLDER",
                    Severity = IssueSeverity.Info,
                    Message = "Cartella Redist presente: verificare la necessità di runtime installati (VCRedist, .NET)."
                });
            }
        }, ct);

        ComputeScore(info);
        return info;
    }

    /// <inheritdoc />
    public async Task<CompatibilityInfo> CheckInstallerAsync(string installerPath, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(installerPath);
        if (!File.Exists(validated))
            throw new FileNotFoundException($"Installer non trovato: {validated}");

        var ext = Path.GetExtension(validated).ToLowerInvariant();
        var info = new CompatibilityInfo { Level = CompatibilityLevel.Full, Score = 90, Issues = new() };

        await Task.Run(() =>
        {
            if (ext == ".msi")
            {
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "MSI_INSTALLER",
                    Severity = IssueSeverity.Warning,
                    Message = "Installer MSI: può richiedere registrazione COM e registry. Sarà necessaria analisi post-installazione."
                });
            }
            else if (ext == ".exe")
            {
                // Heuristic: controlla dimensione e nome. Un installer > 50 MB spesso contiene redistributable.
                var fi = new FileInfo(validated);
                if (fi.Length > 50 * 1024 * 1024)
                {
                    info.Issues.Add(new CompatibilityIssue
                    {
                        Code = "LARGE_INSTALLER",
                        Severity = IssueSeverity.Info,
                        Message = "Installer di grandi dimensioni: può includere redistributable di sistema."
                    });
                }
            }
            else
            {
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "UNKNOWN_INSTALLER",
                    Severity = IssueSeverity.Warning,
                    Message = $"Estensione installer non riconosciuta: {ext}"
                });
            }
        }, ct);

        ComputeScore(info);
        return info;
    }

    // ---------- helpers ----------

    private static IEnumerable<string> EnumerateSafe(string root, string pattern, CancellationToken ct)
    {
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = stack.Pop();
            string[] files;
            try { files = Directory.GetFiles(dir, pattern); }
            catch (UnauthorizedAccessException) { continue; }
            catch (DirectoryNotFoundException) { continue; }

            foreach (var f in files) yield return f;

            string[] subdirs;
            try { subdirs = Directory.GetDirectories(dir); }
            catch (UnauthorizedAccessException) { continue; }
            catch (DirectoryNotFoundException) { continue; }

            foreach (var sd in subdirs) stack.Push(sd);
        }
    }

    private static void ScanForAbsolutePaths(string configFile, CompatibilityInfo info)
    {
        try
        {
            var lines = File.ReadAllLines(configFile);
            foreach (var line in lines)
            {
                foreach (var sysPath in SystemPaths)
                {
                    if (line.Contains(sysPath, StringComparison.OrdinalIgnoreCase))
                    {
                        info.Issues.Add(new CompatibilityIssue
                        {
                            Code = "ABS_PATH",
                            Severity = IssueSeverity.Warning,
                            Message = "Rilevato percorso assoluto hard-coded in file di configurazione.",
                            Detail = $"{configFile}: {line.Trim()}"
                        });
                        break;
                    }
                }
            }
        }
        catch (IOException) { /* ignore */ }
        catch (UnauthorizedAccessException) { /* ignore */ }
    }

    private static void ScanExeDependencies(string exe, CompatibilityInfo info)
    {
        try
        {
            // Verifica la presenza di .NET / Electron / Java / Python runtime che devono essere portable
            var dir = Path.GetDirectoryName(exe)!;

            if (Directory.EnumerateFiles(dir, "*.jar", SearchOption.TopDirectoryOnly).Any())
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "JAVA_DEP",
                    Severity = IssueSeverity.Warning,
                    Message = "Rilevati JAR: richiede runtime Java. Assicurarsi di includere un JRE portable."
                });

            if (File.Exists(Path.Combine(dir, "python.exe")) || File.Exists(Path.Combine(dir, "python3.exe")))
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "PYTHON_DEP",
                    Severity = IssueSeverity.Info,
                    Message = "Rilevato interprete Python locale: ok per portable se incluso."
                });

            // Verifica Electron
            if (Directory.Exists(Path.Combine(dir, "resources", "app")) ||
                File.Exists(Path.Combine(dir, "icudtl.dat")))
            {
                info.Issues.Add(new CompatibilityIssue
                {
                    Code = "ELECTRON_APP",
                    Severity = IssueSeverity.Info,
                    Message = "Applicazione Electron: generalmente portable se i dati utente restano in cartella locale."
                });
            }
        }
        catch (IOException) { /* ignore */ }
    }

    private static void ComputeScore(CompatibilityInfo info)
    {
        int score = 100;
        foreach (var issue in info.Issues)
        {
            score -= issue.Severity switch
            {
                IssueSeverity.Info => 0,
                IssueSeverity.Warning => 8,
                IssueSeverity.Error => 20,
                IssueSeverity.Critical => 50,
                _ => 0
            };
        }

        info.Score = Math.Max(0, score);
        info.Level = info.Score switch
        {
            >= 85 => CompatibilityLevel.Full,
            >= 60 => CompatibilityLevel.Partial,
            >= 30 => CompatibilityLevel.Limited,
            _ => CompatibilityLevel.NotPortable
        };

        // Hard rule: qualsiasi Critical => NotPortable
        if (info.Issues.Any(i => i.Severity == IssueSeverity.Critical))
            info.Level = CompatibilityLevel.NotPortable;
    }
}
