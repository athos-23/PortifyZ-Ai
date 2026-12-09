using System.Diagnostics;
using System.Runtime.Versioning;
using Portify.Core.Interfaces;
using Portify.Core.Models;
using Portify.PortableEngine.IO;
using Portify.PortableEngine.Security;

namespace Portify.PortableEngine.Services;

/// <summary>
/// Avvia un'applicazione portable e ne gestisce il ciclo di vita.
/// Tutti i percorsi vengono validati con <see cref="PathGuard"/>.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class PortableLauncher : ILauncher
{
    public async Task<int> LaunchAsync(string packagePath, string? arguments = null, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(packagePath);
        if (!Directory.Exists(validated))
            throw new DirectoryNotFoundException($"Pacchetto non trovato: {validated}");

        var manifest = await ManifestManager.ReadAsync(validated, ct)
            ?? throw new InvalidOperationException("Manifest mancante o non valido.");

        if (string.IsNullOrWhiteSpace(manifest.ExecutablePath))
            throw new InvalidOperationException("L'app non ha un eseguibile principale definito nel manifest.");

        var exe = Path.Combine(validated, ManifestManager.AppFolderName, manifest.ExecutablePath);
        PathGuard.EnsureInsideRoot(exe, validated);
        if (!File.Exists(exe))
            throw new FileNotFoundException($"Eseguibile non trovato: {exe}");

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            UseShellExecute = false,
            WorkingDirectory = string.IsNullOrWhiteSpace(manifest.WorkingDirectory)
                ? Path.GetDirectoryName(exe)!
                : Path.Combine(validated, manifest.WorkingDirectory),
            RedirectStandardError = true,
            RedirectStandardOutput = false
        };

        var args = !string.IsNullOrWhiteSpace(arguments)
            ? arguments
            : manifest.DefaultArguments;
        if (!string.IsNullOrWhiteSpace(args))
            psi.Arguments = args;

        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        if (!process.Start())
            throw new InvalidOperationException("Impossibile avviare il processo.");

        return process.Id;
    }

    public Task KillAsync(int processId, CancellationToken ct = default)
    {
        try
        {
            var p = Process.GetProcessById(processId);
            p.Kill(entireProcessTree: true);
        }
        catch (ArgumentException) { /* processo già terminato */ }
        catch (InvalidOperationException) { /* processo già terminato */ }
        return Task.CompletedTask;
    }

    public bool IsRunning(string packagePath)
    {
        var validated = PathGuard.ValidateAbsolutePath(packagePath);
        if (!Directory.Exists(validated)) return false;
        var exeName = Path.GetFileName(validated);
        return Process.GetProcessesByName(exeName).Length > 0;
    }
}
