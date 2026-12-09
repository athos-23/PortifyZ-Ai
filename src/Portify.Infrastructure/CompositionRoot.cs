using Portify.Core.Interfaces;
using Portify.Infrastructure.Backup;
using Portify.Infrastructure.Localization;
using Portify.Infrastructure.Logging;
using Portify.Infrastructure.Usb;
using Portify.PortableEngine;
using Portify.PortableEngine.Services;

namespace Portify.Infrastructure;

/// <summary>
/// Compone il grafo delle dipendenze di Portify a runtime.
/// L'applicazione host (WPF, CLI, test) chiama <see cref="CreateDefault"/> per ottenere un
/// <see cref="ServiceLocator"/> pronto all'uso. Questo centralizza la configurazione e tiene
/// l'host "sottile".
/// </summary>
public sealed class ServiceLocator
{
    public IAppRepository Apps { get; }
    public IPortableEngine Engine { get; }
    public ICompatibilityChecker Compatibility { get; }
    public ILauncher Launcher { get; }
    public IUsbManager Usb { get; }
    public IBackupManager Backup { get; }
    public ILocalizationService Localization { get; }
    public IPortifyLogger Logger { get; }

    public ServiceLocator(
        IAppRepository apps,
        IPortableEngine engine,
        ICompatibilityChecker compatibility,
        ILauncher launcher,
        IUsbManager usb,
        IBackupManager backup,
        ILocalizationService localization,
        IPortifyLogger logger)
    {
        Apps = apps;
        Engine = engine;
        Compatibility = compatibility;
        Launcher = launcher;
        Usb = usb;
        Backup = backup;
        Localization = localization;
        Logger = logger;
    }
}

/// <summary>
/// Factory principale. Tutti i percorsi sono derivati da una root utente
/// (default: <c>%APPDATA%/Portify</c>) per evitare percorsi fissi.
/// </summary>
public static class CompositionRoot
{
    public static ServiceLocator CreateDefault(string? rootFolder = null)
    {
        var root = rootFolder ?? DefaultRoot();
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "Apps"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));
        Directory.CreateDirectory(Path.Combine(root, "resources"));

        var dbPath = Path.Combine(root, "portify.db");
        var logPath = Path.Combine(root, "logs", "portify.log");
        var resourcesDir = Path.Combine(root, "resources");

        var logger = new FileLogger(logPath);
        var localization = new JsonLocalizationService(resourcesDir);
        var apps = new Data.SqliteAppRepository(dbPath);
        var compatibility = new CompatibilityChecker();
        var engine = new PortableEngine(compatibility, new IconManager());
        var launcher = new PortableLauncher();
        var usb = new UsbManager(apps);
        var backup = new BackupManager(apps, Path.Combine(root, "Apps"));

        return new ServiceLocator(apps, engine, compatibility, launcher, usb, backup, localization, logger);
    }

    /// <summary>
    /// Root predefinita: <c>%APPDATA%/Portify</c> su Windows, <c>~/.portify</c> altrove.
    /// </summary>
    public static string DefaultRoot()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return string.IsNullOrWhiteSpace(appData)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".portify")
            : Path.Combine(appData, "Portify");
    }
}
