using Portify.Core.Interfaces;
using Portify.Infrastructure;

namespace Portify.App.Services;

/// <summary>
/// Bridge statico verso <see cref="ILocalizationService"/>. Permette al markup XAML
/// (<c>LocalizeExtension</c>) di accedere al servizio senza passare per il DI container.
/// Inizializzato da <c>App.OnStartup</c>.
/// </summary>
public sealed class LocalizationBridge
{
    public static LocalizationBridge Instance { get; } = new();

    private ILocalizationService? _service;

    public void Initialize(ILocalizationService service)
    {
        _service = service;
        _service.CultureChanged += (_, _) => CultureChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? CultureChanged;

    public string GetString(string key, params object[] args)
        => _service?.GetString(key, args) ?? key;

    public string CurrentCulture => _service?.CurrentCulture ?? "en-US";

    public IReadOnlyList<string> AvailableCultures => _service?.AvailableCultures ?? new[] { "en-US" };

    public void SetCulture(string cultureName)
        => _service?.SetCulture(cultureName);
}
