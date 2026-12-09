using System.Security.Cryptography;

namespace Portify.PortableEngine.Security;

/// <summary>
/// Utility centralizzata per la validazione dei percorsi.
/// Previene attacchi path traversal, normalizza separatori, rifiuta percorsi non sicuri.
/// </summary>
public static class PathGuard
{
    /// <summary>Caratteri non ammessi in nessun segmento di percorso Portify.</summary>
    private static readonly char[] InvalidChars =
        Path.GetInvalidPathChars()
            .Concat(new[] { '|', '\0', '\r', '\n' })
            .Distinct()
            .ToArray();

    /// <summary>
    /// Verifica che <paramref name="path"/> sia un percorso assoluto locale valido e che
    /// non contenga segmenti di traversal (<c>..</c>) o caratteri non ammessi.
    /// </summary>
    public static string ValidateAbsolutePath(string path, string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Percorso vuoto.", paramName ?? nameof(path));

        if (path.IndexOfAny(InvalidChars) >= 0)
            throw new ArgumentException($"Percorso contiene caratteri non validi: '{path}'", paramName ?? nameof(path));

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Percorso non risolvibile: '{path}'", paramName ?? nameof(path), ex);
        }

        if (!Path.IsPathRooted(fullPath))
            throw new ArgumentException($"Percorso non assoluto: '{path}'", paramName ?? nameof(path));

        // Blocca traversal residuo dopo normalizzazione: non dovrebbe mai capitare,
        // ma ci proteggiamo da eventuali edge case su link simbolici.
        var segments = fullPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (segments.Any(s => s == ".."))
            throw new ArgumentException($"Percorso contiene segmenti traversal non risolvibili: '{path}'", paramName ?? nameof(path));

        return fullPath;
    }

    /// <summary>
    /// Verifica che <paramref name="relativePath"/> sia un percorso relativo sicuro, senza
    /// risalire al di sopra della root, e lo normalizza con separatori della piattaforma.
    /// </summary>
    public static string ValidateRelativePath(string relativePath, string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            throw new ArgumentException("Percorso relativo vuoto.", paramName ?? nameof(relativePath));

        if (relativePath.IndexOfAny(InvalidChars) >= 0)
            throw new ArgumentException($"Percorso relativo non valido: '{relativePath}'", paramName ?? nameof(relativePath));

        // Converti separatori
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar)
                                     .Replace('\\', Path.DirectorySeparatorChar)
                                     .TrimStart(Path.DirectorySeparatorChar);

        var segments = normalized.Split(Path.DirectorySeparatorChar);
        int depth = 0;
        foreach (var seg in segments)
        {
            if (seg == ".") continue;
            if (seg == "..")
            {
                depth--;
                if (depth < 0)
                    throw new ArgumentException($"Percorso relativo esce dalla root: '{relativePath}'", paramName ?? nameof(relativePath));
            }
            else
            {
                depth++;
            }
        }

        return normalized;
    }

    /// <summary>
    /// Verifica che <paramref name="child"/> sia contenuto dentro <paramref name="root"/>
    /// (oppure coincida con esso). Solleva <see cref="UnauthorizedAccessException"/> in caso contrario.
    /// </summary>
    public static string EnsureInsideRoot(string child, string root)
    {
        var fullChild = Path.GetFullPath(child);
        var fullRoot = Path.GetFullPath(root);
        if (!fullRoot.EndsWith(Path.DirectorySeparatorChar))
            fullRoot += Path.DirectorySeparatorChar;

        if (!fullChild.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(fullChild, fullRoot.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException($"Accesso fuori dalla root consentita: '{child}' non è dentro '{root}'");
        }

        return fullChild;
    }

    /// <summary>
    /// Calcola SHA-256 di un file. Restituisce stringa esadecimale lowercase.
    /// </summary>
    public static async Task<string> Sha256FileAsync(string path, CancellationToken ct = default)
    {
        using var stream = File.OpenRead(ValidateAbsolutePath(path));
        var hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Determina se un'estensione è considerata sicura per l'importazione.
    /// </summary>
    public static bool IsSafeImportExtension(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".exe" or ".msi" or ".zip" or ".7z" or ".ico" or ".png";
    }
}
