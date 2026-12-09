using System.Windows;
using Portify.App.Services;
using Portify.Infrastructure;

namespace Portify.App;

/// <summary>
/// Application entry point. Inizializza il ServiceLocator globale (infrastructure + engine)
/// e lo espone a tutta l'UI. L'UI non istanzia direttamente classi del motore.
/// </summary>
public partial class App : Application
{
    public static ServiceLocator Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Services = CompositionRoot.CreateDefault();
        LocalizationBridge.Instance.Initialize(Services.Localization);
    }
}
