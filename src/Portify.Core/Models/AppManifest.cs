using System.Text.Json.Serialization;
using Portify.Core.Enums;

namespace Portify.Core.Models;

/// <summary>
/// Manifest di un'applicazione portable Portify.
/// Salvato come <c>manifest.json</c> nella cartella dell'app.
/// </summary>
public sealed class AppManifest
{
    /// <summary>Identificatore univoco dell'app (GUID generato alla creazione).</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Nome visualizzato dell'applicazione.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Versione dell'applicazione portable (semver opzionale).</summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>Editore o autore dell'app, se noto.</summary>
    public string Publisher { get; set; } = string.Empty;

    /// <summary>Descrizione libera dell'applicazione.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Percorso relativo dell'eseguibile principale rispetto ad <c>App/</c>.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>Percorso relativo dell'icona (file .ico) rispetto alla cartella dell'app.</summary>
    public string IconPath { get; set; } = string.Empty;

    /// <summary>Categoria dell'app.</summary>
    public AppCategory Category { get; set; } = AppCategory.Other;

    /// <summary>Modalità di portabilità applicata.</summary>
    public PortabilityMode PortabilityMode { get; set; } = PortabilityMode.Copy;

    /// <summary>Data di creazione del pacchetto (ISO 8601 UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Data di ultima modifica del manifest.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Argomenti predefiniti da passare all'eseguibile all'avvio.</summary>
    public string DefaultArguments { get; set; } = string.Empty;

    /// <summary>Cartella di lavoro relativa (vuota = cartella App).</summary>
    public string WorkingDirectory { get; set; } = string.Empty;

    /// <summary>Elenco di dipendenze note (DLL, runtime, ecc.).</summary>
    public List<string> Dependencies { get; set; } = new();

    /// <summary>Configurazioni custom salvate dall'utente o dall'engine.</summary>
    public Dictionary<string, string> Configurations { get; set; } = new();

    /// <summary>Informazioni sulla compatibilità rilevata.</summary>
    public CompatibilityInfo Compatibility { get; set; } = new();

    /// <summary>Somma di controllo (SHA-256) del pacchetto, opzionale.</summary>
    public string Checksum { get; set; } = string.Empty;

    /// <summary>Versione del formato manifest Portify.</summary>
    [JsonPropertyName("manifestVersion")]
    public int ManifestVersion { get; set; } = 1;
}

/// <summary>
/// Informazioni di compatibilità rilevate dal <c>CompatibilityChecker</c>.
/// </summary>
public sealed class CompatibilityInfo
{
    [JsonPropertyName("level")]
    public CompatibilityLevel Level { get; set; } = CompatibilityLevel.Full;

    /// <summary>Punteggio 0-100 di compatibilità stimato.</summary>
    [JsonPropertyName("score")]
    public int Score { get; set; } = 100;

    /// <summary>Problemi rilevati (può essere vuoto).</summary>
    [JsonPropertyName("issues")]
    public List<CompatibilityIssue> Issues { get; set; } = new();
}

/// <summary>
/// Singolo problema di compatibilità rilevato.
/// </summary>
public sealed class CompatibilityIssue
{
    /// <summary>Codice breve del problema (es. <c>ABS_PATH</c>, <c>SERVICE_DEP</c>).</summary>
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Descrizione leggibile (già localizzata dal chiamante).</summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Severità del problema.</summary>
    [JsonPropertyName("severity")]
    public IssueSeverity Severity { get; set; } = IssueSeverity.Warning;

    /// <summary>Percorso o valore correlato al problema, se applicabile.</summary>
    [JsonPropertyName("detail")]
    public string Detail { get; set; } = string.Empty;
}

/// <summary>
/// Rappresentazione sintetica di un'app portable per la libreria Portify.
/// </summary>
public sealed class PortableApp
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AppCategory Category { get; set; } = AppCategory.Other;
    public AppStatus Status { get; set; } = AppStatus.Registered;
    public string IconPath { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
    public string DefaultArguments { get; set; } = string.Empty;

    /// <summary>Percorso assoluto della cartella dell'app (root del pacchetto portable).</summary>
    public string PackagePath { get; set; } = string.Empty;

    /// <summary>Percorso di installazione, mantenuto per compatibilità con i consumer esistenti.</summary>
    public string InstallPath { get; set; } = string.Empty;

    /// <summary>Spazio occupato in byte (calcolato dal repo).</summary>
    public long SizeBytes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLaunchedAt { get; set; }
    public DateTime? LastLaunched { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Tag personalizzati dell'utente.</summary>
    public List<string> Tags { get; set; } = new();
}

/// <summary>
/// Risultato di un'operazione di creazione pacchetto portable.
/// </summary>
public sealed class PackageBuildResult
{
    public bool Success { get; set; }
    public string PackagePath { get; set; } = string.Empty;
    public string ManifestPath { get; set; } = string.Empty;
    public CompatibilityInfo Compatibility { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? ErrorMessage { get; set; }
    public string? Error { get; set; }
    public TimeSpan Elapsed { get; set; }
}

/// <summary>
/// Parametri di creazione di un pacchetto portable.
/// </summary>
public sealed class PackageBuildRequest
{
    /// <summary>Sorgente: percorso di un installer EXE/MSI oppure di una cartella già installata.</summary>
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>Tipo di sorgente.</summary>
    public PackageSourceType SourceType { get; set; } = PackageSourceType.Folder;

    /// <summary>Cartella di destinazione del pacchetto portable (verrà creata se mancante).</summary>
    public string DestinationPath { get; set; } = string.Empty;

    /// <summary>Nome dell'app.</summary>
    public string AppName { get; set; } = string.Empty;

    /// <summary>Versione dell'app.</summary>
    public string AppVersion { get; set; } = "1.0.0";

    /// <summary>Alias di Version usato dalle API legacy.</summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>Editore dell'app, se disponibile.</summary>
    public string? Publisher { get; set; }

    /// <summary>Icona personalizzata (.ico) scelta dall'utente, oppure vuota.</summary>
    public string CustomIconPath { get; set; } = string.Empty;

    /// <summary>Categoria assegnata all'app.</summary>
    public AppCategory Category { get; set; } = AppCategory.Other;

    /// <summary>Modalità di portabilità richiesta.</summary>
    public PortabilityMode Mode { get; set; } = PortabilityMode.Copy;

    /// <summary>Eseguibile principale relativo (usato per <c>SourceType.Folder</c>).</summary>
    public string RelativeExecutable { get; set; } = string.Empty;

    /// <summary>Se true, non eseguire l'installer nemmeno in modalità snapshot silenziosa.</summary>
    public bool DryRun { get; set; }

    /// <summary>Include i dati utente nel pacchetto quando supportato.</summary>
    public bool IncludeUserData { get; set; }

    /// <summary>Include le impostazioni del registro quando supportato.</summary>
    public bool IncludeRegistry { get; set; }

    /// <summary>Token di annullamento gestito dal chiamante (non serializzato).</summary>
    [JsonIgnore]
    public CancellationToken CancellationToken { get; set; }
}

public enum PackageSourceType
{
    Folder,
    ExeInstaller,
    MsiInstaller
}

/// <summary>
/// Stato di un'unità USB rilevata dal sistema.
/// </summary>
public sealed class UsbDrive
{
    public string DriveLetter { get; set; } = string.Empty;
    public string Letter { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string FileSystem { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public bool IsRemovable { get; set; }
    public string DriveType { get; set; } = string.Empty;
}

/// <summary>
/// Voce del log applicativo.
/// </summary>
public sealed class LogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "INFO";
    public string Source { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }
}
