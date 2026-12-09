using System.Drawing;
using System.Drawing.Imaging;
using Portify.PortableEngine.IO;
using Portify.PortableEngine.Security;

namespace Portify.PortableEngine.Services;

/// <summary>
/// Gestione icone personalizzate delle app portable.
/// - Importa file .ico forniti dall'utente.
/// - Estrae l'icona originale dall'eseguibile / installer.
/// - Salva l'icona scelta nella cartella <c>Icons/</c> del pacchetto.
/// NON modifica i binari originali del programma.
/// </summary>
public sealed class IconManager
{
    private static readonly string[] SupportedExtensions = { ".ico", ".exe", ".msi", ".dll" };

    /// <summary>
    /// Importa un'icona da un file <c>.ico</c> (o la estrae da un <c>.exe/.dll/.msi</c>)
    /// salvandola come <c>Icons/app.ico</c> nella cartella pacchetto.
    /// </summary>
    public async Task<string> ImportIconAsync(string sourcePath, string packagePath, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(sourcePath);
        var ext = Path.GetExtension(validated).ToLowerInvariant();
        if (!SupportedExtensions.Contains(ext))
            throw new InvalidOperationException($"Formato icona non supportato: {ext}");

        var iconsDir = Path.Combine(packagePath, ManifestManager.IconsFolderName);
        Directory.CreateDirectory(iconsDir);
        var destination = Path.Combine(iconsDir, "app.ico");

        await Task.Run(() =>
        {
            if (ext == ".ico")
            {
                File.Copy(validated, destination, overwrite: true);
            }
            else
            {
                // Estrai l'icona default dall'eseguibile / dll / msi
                using var icon = ExtractIconFromExecutable(validated);
                if (icon is null)
                    throw new InvalidOperationException($"Nessuna icona trovata in: {validated}");
                using var fs = File.Create(destination);
                icon.Save(fs);
            }
        }, ct);

        return Path.GetRelativePath(packagePath, destination);
    }

    /// <summary>
    /// Estre l'icona predefinita da un eseguibile o libreria Win32.
    /// Ritorna <c>null</c> se non è presente alcuna icona.
    /// </summary>
    public Icon? ExtractIconFromExecutable(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is not (".exe" or ".dll" or ".msi")) return null;

        try
        {
            // Icon.ExtractAssociatedIcon funziona su .exe su Windows.
            var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            return icon;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Converte un'immagine PNG in ICO e la salva in <paramref name="destination"/>.
    /// Utile quando l'utente fornisce un'immagine invece di un .ico.
    /// </summary>
    public async Task ConvertPngToIcoAsync(string pngPath, string destination, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(pngPath);
        await Task.Run(() =>
        {
            using var bmp = new Bitmap(validated);
            // Salva come PNG dentro un wrapper ICO minimale (256x256).
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            var pngBytes = ms.ToArray();

            using var fs = File.Create(destination);
            using var bw = new BinaryWriter(fs);
            // ICONDIR (6 byte)
            bw.Write((short)0);      // reserved
            bw.Write((short)1);      // type = 1 (icon)
            bw.Write((short)1);      // count = 1
            // ICONDIRENTRY (16 byte)
            bw.Write((byte)0);       // width 0 => 256
            bw.Write((byte)0);       // height 0 => 256
            bw.Write((byte)0);       // colors
            bw.Write((byte)0);       // reserved
            bw.Write((short)1);      // planes
            bw.Write((short)32);     // bpp
            bw.Write(pngBytes.Length);
            bw.Write(22);            // offset to image data
            bw.Write(pngBytes);
        }, ct);
    }

    /// <summary>
    /// Salva la rappresentazione testuale (per anteprime) di un'icona: ritorna il path di un PNG 64x64.
    /// </summary>
    public async Task<string> RenderThumbnailAsync(string icoPath, string outputPngPath, CancellationToken ct = default)
    {
        var validated = PathGuard.ValidateAbsolutePath(icoPath);
        await Task.Run(() =>
        {
            using var icon = new System.Drawing.Icon(validated);
            using var resized = new System.Drawing.Icon(icon, 64, 64);
            using var bmp = resized.ToBitmap();
            bmp.Save(outputPngPath, ImageFormat.Png);
        }, ct);
        return outputPngPath;
    }
}
