using Portify.Core.Models;

namespace Portify.Core.Exceptions;

/// <summary>
/// Eccezione base per tutti gli errori del dominio Portify.
/// </summary>
public class PortifyException : Exception
{
    public PortifyException(string message) : base(message) { }
    public PortifyException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Sollevata quando un percorso fornito non è considerato sicuro (path traversal, radici non ammesse, ecc.).
/// </summary>
public class UnsafePathException : PortifyException
{
    public string OffendingPath { get; }

    public UnsafePathException(string path, string reason)
        : base($"Percorso non sicuro: '{path}'. {reason}")
    {
        OffendingPath = path;
    }
}

/// <summary>
/// Sollevata quando un'app portable non viene trovata nella libreria.
/// </summary>
public class AppNotFoundException : PortifyException
{
    public string AppId { get; }

    public AppNotFoundException(string appId)
        : base($"Applicazione non trovata: {appId}")
    {
        AppId = appId;
    }
}

/// <summary>
/// Sollevata quando il manifest di un pacchetto portable è malformato o assente.
/// </summary>
public class InvalidManifestException : PortifyException
{
    public InvalidManifestException(string message) : base(message) { }
    public InvalidManifestException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Sollevata quando il compatibility checker rileva che una app non può essere resa portable.
/// </summary>
public class NotPortableException : PortifyException
{
    public CompatibilityInfo Compatibility { get; }

    public NotPortableException(CompatibilityInfo info)
        : base("L'applicazione non può essere resa portable: dipendenze di sistema non trasferibili.")
    {
        Compatibility = info;
    }
}

/// <summary>
/// Sollevata quando un'operazione su USB fallisce (spazio insufficiente, unità non pronta, ecc.).
/// </summary>
public class UsbOperationException : PortifyException
{
    public UsbOperationException(string message) : base(message) { }
}
