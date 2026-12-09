using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Portify.Core.Interfaces;
using Portify.Core.Models;

namespace Portify.Infrastructure.Localization;

/// <summary>
/// Servizio di localizzazione centralizzato basato su file JSON
/// (<c>Resources/Strings.it-IT.json</c>, <c>Resources/Strings.en-US.json</c>).
/// </summary>
public sealed class JsonLocalizationService : ILocalizationService
{
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _cache = new();
    private readonly string _resourcesDirectory;
    private string _currentCulture;

    public JsonLocalizationService(string resourcesDirectory)
    {
        _resourcesDirectory = resourcesDirectory ?? throw new ArgumentNullException(nameof(resourcesDirectory));
        Directory.CreateDirectory(_resourcesDirectory);

        // Lingua iniziale: rilevamento Windows, fallback en-US.
        var cult = CultureInfo.CurrentUICulture.Name;
        _currentCulture = AvailableCultures.Contains(cult) ? cult : "en-US";

        EnsureDefaults();
        LoadAll();
    }

    /// <inheritdoc />
    public string CurrentCulture => _currentCulture;

    /// <inheritdoc />
    public IReadOnlyList<string> AvailableCultures { get; } = new[] { "it-IT", "en-US" };

    /// <inheritdoc />
    public event EventHandler? CultureChanged;

    /// <inheritdoc />
    public void SetCulture(string cultureName)
    {
        if (!AvailableCultures.Contains(cultureName))
            throw new ArgumentException($"Lingua non supportata: {cultureName}", nameof(cultureName));
        if (_currentCulture == cultureName) return;
        _currentCulture = cultureName;
        CultureChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public string GetString(string key, params object[] args)
    {
        if (_cache.TryGetValue(_currentCulture, out var dict) && dict.TryGetValue(key, out var value))
        {
            return args.Length == 0 ? value : string.Format(CultureInfo.CurrentUICulture, value, args);
        }
        // Fallback en-US
        if (_cache.TryGetValue("en-US", out var fallback) && fallback.TryGetValue(key, out var fb))
        {
            return args.Length == 0 ? fb : string.Format(CultureInfo.CurrentUICulture, fb, args);
        }
        return key; // ultima risorsa: ritorna la chiave
    }

    // ---------- defaults ----------

    private void EnsureDefaults()
    {
        var itPath = Path.Combine(_resourcesDirectory, "Strings.it-IT.json");
        var enPath = Path.Combine(_resourcesDirectory, "Strings.en-US.json");
        if (!File.Exists(itPath)) File.WriteAllText(itPath, DefaultItalian);
        if (!File.Exists(enPath)) File.WriteAllText(enPath, DefaultEnglish);
    }

    private void LoadAll()
    {
        foreach (var cult in AvailableCultures)
        {
            var path = Path.Combine(_resourcesDirectory, $"Strings.{cult}.json");
            if (!File.Exists(path)) continue;
            try
            {
                var json = File.ReadAllText(path);
                var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
                _cache[cult] = dict;
            }
            catch
            {
                _cache[cult] = new();
            }
        }
    }

    // I dizionari di default sono integrati per evitare file mancanti alla prima esecuzione.
    // L'utente può modificarli / aggiungerne copiando i file JSON.
    private const string DefaultItalian = """
{
  "app.title": "Portify",
  "app.subtitle": "Portable Application Creator & Manager",
  "nav.dashboard": "Dashboard",
  "nav.manager": "Libreria",
  "nav.creator": "Crea Portable",
  "nav.compat": "Compatibilità",
  "nav.launcher": "Avvio",
  "nav.usb": "USB",
  "nav.backup": "Backup",
  "nav.settings": "Impostazioni",
  "dashboard.title": "Dashboard",
  "dashboard.appCount": "Applicazioni",
  "dashboard.recent": "Usate di recente",
  "dashboard.size": "Spazio occupato",
  "dashboard.running": "In esecuzione",
  "manager.title": "Libreria applicazioni",
  "manager.search": "Cerca...",
  "manager.add": "Aggiungi",
  "manager.remove": "Rimuovi",
  "manager.launch": "Avvia",
  "manager.edit": "Modifica",
  "manager.empty": "Nessuna applicazione. Crea o importa una app portable.",
  "creator.title": "Crea applicazione portable",
  "creator.source": "Sorgente",
  "creator.dest": "Destinazione",
  "creator.icon": "Icona",
  "creator.analyze": "Analizza",
  "creator.build": "Crea pacchetto",
  "creator.dryRun": "Solo simulazione (non eseguire installer)",
  "compat.title": "Compatibility Checker",
  "compat.analyze": "Analizza",
  "compat.level.full": "Compatibilità piena",
  "compat.level.partial": "Parzialmente compatibile",
  "compat.level.limited": "Compatibilità limitata",
  "compat.level.notportable": "Non portable",
  "usb.title": "Gestione USB",
  "usb.refresh": "Aggiorna",
  "usb.export": "Esporta su USB",
  "usb.space": "Spazio libero",
  "backup.title": "Backup Manager",
  "backup.all": "Backup completo",
  "backup.selective": "Backup selettivo",
  "backup.restore": "Ripristina",
  "backup.verify": "Verifica",
  "settings.title": "Impostazioni",
  "settings.language": "Lingua",
  "settings.theme": "Tema",
  "settings.about": "Informazioni",
  "common.ok": "OK",
  "common.cancel": "Annulla",
  "common.close": "Chiudi",
  "common.browse": "Sfoglia...",
  "common.confirm": "Conferma",
  "common.delete": "Elimina",
  "common.save": "Salva",
  "common.error": "Errore",
  "common.warning": "Attenzione",
  "common.success": "Operazione completata",
  "common.inprogress": "In corso..."
}
""";

    private const string DefaultEnglish = """
{
  "app.title": "Portify",
  "app.subtitle": "Portable Application Creator & Manager",
  "nav.dashboard": "Dashboard",
  "nav.manager": "Library",
  "nav.creator": "Create Portable",
  "nav.compat": "Compatibility",
  "nav.launcher": "Launcher",
  "nav.usb": "USB",
  "nav.backup": "Backup",
  "nav.settings": "Settings",
  "dashboard.title": "Dashboard",
  "dashboard.appCount": "Applications",
  "dashboard.recent": "Recently used",
  "dashboard.size": "Used space",
  "dashboard.running": "Running",
  "manager.title": "Application library",
  "manager.search": "Search...",
  "manager.add": "Add",
  "manager.remove": "Remove",
  "manager.launch": "Launch",
  "manager.edit": "Edit",
  "manager.empty": "No applications. Create or import a portable app.",
  "creator.title": "Create portable application",
  "creator.source": "Source",
  "creator.dest": "Destination",
  "creator.icon": "Icon",
  "creator.analyze": "Analyze",
  "creator.build": "Build package",
  "creator.dryRun": "Dry run (do not execute installer)",
  "compat.title": "Compatibility Checker",
  "compat.analyze": "Analyze",
  "compat.level.full": "Full compatibility",
  "compat.level.partial": "Partially compatible",
  "compat.level.limited": "Limited compatibility",
  "compat.level.notportable": "Not portable",
  "usb.title": "USB management",
  "usb.refresh": "Refresh",
  "usb.export": "Export to USB",
  "usb.space": "Free space",
  "backup.title": "Backup Manager",
  "backup.all": "Full backup",
  "backup.selective": "Selective backup",
  "backup.restore": "Restore",
  "backup.verify": "Verify",
  "settings.title": "Settings",
  "settings.language": "Language",
  "settings.theme": "Theme",
  "settings.about": "About",
  "common.ok": "OK",
  "common.cancel": "Cancel",
  "common.close": "Close",
  "common.browse": "Browse...",
  "common.confirm": "Confirm",
  "common.delete": "Delete",
  "common.save": "Save",
  "common.error": "Error",
  "common.warning": "Warning",
  "common.success": "Operation completed",
  "common.inprogress": "In progress..."
}
""";
}
