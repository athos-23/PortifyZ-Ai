namespace Portify.Core.Enums;

/// <summary>
/// Stato di un'applicazione portable all'interno della libreria Portify.
/// </summary>
public enum AppStatus
{
    /// <summary>App registrata ma mai avviata.</summary>
    Registered,

    /// <summary>Avvio in corso.</summary>
    Running,

    /// <summary>Ultimo avvio terminato correttamente.</summary>
    Stopped,

    /// <summary>Ultimo avvio terminato con errore.</summary>
    Failed,

    /// <summary>Eseguibile mancante o inaccessibile.</summary>
    Missing
}

/// <summary>
/// Modalità con cui Portify gestisce la portabilità di una applicazione.
/// </summary>
public enum PortabilityMode
{
    /// <summary>Copia diretta dei file, dati mantenuti in <c>Data/</c>.</summary>
    Copy,

    /// <summary>Cattura delle modifiche al filesystem durante l'installazione.</summary>
    Snapshot,

    /// <summary>Wrapping di un installer esistente con reindirizzamento dei percorsi.</summary>
    Wrapper
}

/// <summary>
/// Livello di compatibilità di un programma con la modalità portable.
/// </summary>
public enum CompatibilityLevel
{
    /// <summary>Nessun problema rilevato: portabilità piena.</summary>
    Full,

    /// <summary>Problemi minori, gestibili con accorgimenti.</summary>
    Partial,

    /// <summary>Problemi gravi: l'app probabilmente non funzionerà come portable.</summary>
    Limited,

    /// <summary>Non portable (servizi, driver, dipendenze di sistema non trasferibili).</summary>
    NotPortable
}

/// <summary>
/// Gravità di un problema di compatibilità rilevato.
/// </summary>
public enum IssueSeverity
{
    Info,
    Warning,
    Error,
    Critical
}

/// <summary>
/// Categoria predefinita di un'applicazione portable.
/// </summary>
public enum AppCategory
{
    Utilities,
    Development,
    Multimedia,
    Internet,
    Office,
    Games,
    Security,
    System,
    Other
}
