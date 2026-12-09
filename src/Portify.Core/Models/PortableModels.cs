using System.Text.Json.Serialization;
using Portify.Core.Enums;

namespace Portify.Core.Models;

/// <summary>
/// App portable gestita dalla libreria.
/// </summary>
public sealed class PortableApp
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("publisher")]
    public string? Publisher { get; set; }

    [JsonPropertyName("category")]
    public AppCategory Category { get; set; }

    [JsonPropertyName("installPath")]
    public string InstallPath { get; set; } = string.Empty;

    [JsonPropertyName("executablePath")]
    public string ExecutablePath { get; set; } = string.Empty;

    [JsonPropertyName("iconPath")]
    public string? IconPath { get; set; }

    [JsonPropertyName("lastLaunched")]
    public DateTime? LastLaunched { get; set; }

    [JsonPropertyName("status")]
    public AppStatus Status { get; set; } = AppStatus.InLibrary;
}

/// <summary>
/// Risultato della creazione di un pacchetto portable.
/// </summary>
public sealed class PackageBuildResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("packagePath")]
    public string? PackagePath { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

/// <summary>
/// Richiesta di creazione di un pacchetto portable.
/// </summary>
public sealed class PackageBuildRequest
{
    [JsonPropertyName("sourcePath")]
    public string SourcePath { get; set; } = string.Empty;

    [JsonPropertyName("destinationPath")]
    public string DestinationPath { get; set; } = string.Empty;

    [JsonPropertyName("appName")]
    public string AppName { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("publisher")]
    public string? Publisher { get; set; }

    [JsonPropertyName("category")]
    public AppCategory Category { get; set; }

    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }

    [JsonPropertyName("includeUserData")]
    public bool IncludeUserData { get; set; }

    [JsonPropertyName("includeRegistry")]
    public bool IncludeRegistry { get; set; }
}

/// <summary>
/// Esito dell'analisi di compatibilità.
/// </summary>
public sealed class CompatibilityInfo
{
    [JsonPropertyName("level")]
    public CompatibilityLevel Level { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("issues")]
    public List<CompatibilityIssue> Issues { get; set; } = new();
}

/// <summary>
/// Segnalazione rilevata durante l'analisi di compatibilità.
/// </summary>
public sealed class CompatibilityIssue
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public IssueSeverity Severity { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("detail")]
    public string? Detail { get; set; }
}

/// <summary>
/// Unità USB rilevata dal sistema.
/// </summary>
public sealed class UsbDrive
{
    [JsonPropertyName("letter")]
    public string Letter { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("totalBytes")]
    public long TotalBytes { get; set; }

    [JsonPropertyName("freeBytes")]
    public long FreeBytes { get; set; }

    [JsonPropertyName("driveType")]
    public string DriveType { get; set; } = string.Empty;
}

/// <summary>
/// Voce di log centralizzato.
/// </summary>
public sealed class LogEntry
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("level")]
    public string Level { get; set; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
