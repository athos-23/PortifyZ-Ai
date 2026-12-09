using Portify.Core.Enums;
using Portify.Core.Models;

namespace Portify.Core.Interfaces;

/// <summary>
/// Motore di creazione pacchetti portable.
/// CONTRATTO INDIPENDENTE DALLA UI: nessuna dipendenza da WPF, nessuna dipendenza dall'host.
/// Implementato da <c>Portify.PortableEngine.PortableEngine</c> e consumabile da qualsiasi frontend
/// (WPF, CLI, servizio, test).
/// </summary>
public interface IPortableEngine
{
    /// <summary>
    /// Analizza la sorgente indicata e restituisce un'anteprima di compatibilità senza
    /// creare alcun pacchetto. Non esegue mai installer.
    /// </summary>
    Task<CompatibilityInfo> AnalyzeAsync(PackageBuildRequest request, CancellationToken ct = default);

    /// <summary>
    /// Crea un pacchetto portable in <c>request.DestinationPath</c> secondo i parametri indicati.
    /// Non esegue installer senza il consenso esplicito del chiamante (vedi <c>DryRun</c>).
    /// </summary>
    Task<PackageBuildResult> BuildAsync(PackageBuildRequest request, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default);

    /// <summary>
    /// Verifica l'integrità di un pacchetto già esistente: controlla manifest, file e checksum.
    /// </summary>
    Task<bool> VerifyAsync(string packagePath, CancellationToken ct = default);

    /// <summary>
    /// Estrae (se necessario) l'icona originale dall'eseguibile/installer sorgente.
    /// </summary>
    Task<string?> ExtractOriginalIconAsync(string sourcePath, string outputDir, CancellationToken ct = default);
}

/// <summary>
/// Repository di applicazioni portable (libreria Portify).
/// Implementato da <c>Portify.Infrastructure</c> con SQLite.
/// </summary>
public interface IAppRepository
{
    Task<IReadOnlyList<PortableApp>> ListAsync(CancellationToken ct = default);
    Task<PortableApp?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<PortableApp> AddAsync(PortableApp app, CancellationToken ct = default);
    Task UpdateAsync(PortableApp app, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<PortableApp>> SearchAsync(string? query, AppCategory? category, CancellationToken ct = default);
    Task UpdateStatusAsync(string id, AppStatus status, CancellationToken ct = default);
    Task SetLastLaunchedAsync(string id, DateTime when, CancellationToken ct = default);
}

/// <summary>
/// Analizzatore di compatibilità. Utilizzato dal <c>PortableEngine</c> e anche esposto
/// come modulo autonomo (schermata Compatibility Checker).
/// </summary>
public interface ICompatibilityChecker
{
    Task<CompatibilityInfo> CheckFolderAsync(string folderPath, string? mainExecutable = null, CancellationToken ct = default);
    Task<CompatibilityInfo> CheckInstallerAsync(string installerPath, CancellationToken ct = default);
}

/// <summary>
/// Avvia e gestisce il ciclo di vita di un'applicazione portable.
/// </summary>
public interface ILauncher
{
    Task<int> LaunchAsync(string packagePath, string? arguments = null, CancellationToken ct = default);
    Task KillAsync(int processId, CancellationToken ct = default);
    bool IsRunning(string packagePath);
}

/// <summary>
/// Gestione unità USB: rilevamento, esportazione, sincronizzazione.
/// </summary>
public interface IUsbManager
{
    IReadOnlyList<UsbDrive> ListDrives();
    Task ExportAppToUsbAsync(string appId, string driveLetter, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default);
    Task SyncAppToUsbAsync(string appId, string driveLetter, CancellationToken ct = default);
}

/// <summary>
/// Backup e ripristino della libreria.
/// </summary>
public interface IBackupManager
{
    Task<string> BackupAllAsync(string destinationArchive, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default);
    Task<string> BackupAsync(IReadOnlyList<string> appIds, string destinationArchive, CancellationToken ct = default);
    Task RestoreAsync(string archivePath, string? targetFolder = null, IProgress<(int percent, string message)>? progress = null, CancellationToken ct = default);
    Task<bool> VerifyArchiveAsync(string archivePath, CancellationToken ct = default);
}

/// <summary>
/// Servizio di localizzazione centralizzato. Le chiavi sono stringhe stabili
/// (es. <c>"dashboard.title"</c>); i valori vengono risolti dal provider in uso.
/// </summary>
public interface ILocalizationService
{
    string CurrentCulture { get; }
    event EventHandler? CultureChanged;
    void SetCulture(string cultureName);
    string GetString(string key, params object[] args);
    IReadOnlyList<string> AvailableCultures { get; }
}

/// <summary>
/// Logger astratto. Implementazione concreta in <c>Portify.Infrastructure</c>.
/// </summary>
public interface IPortifyLogger
{
    void Info(string source, string message);
    void Warn(string source, string message);
    void Error(string source, string message, Exception? ex = null);
    void Debug(string source, string message);
    IReadOnlyList<LogEntry> GetRecent(int count = 100);
}
