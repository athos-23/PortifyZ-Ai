using System.Windows.Markup;
using Portify.App.Services;

namespace Portify.App.Converters;

/// <summary>
/// Markup extension per localizzare le stringhe XAML:
/// <c>Text="{lex:Localize dashboard.title}"</c>.
/// Ritorna la stringa nella lingua corrente. Per il cambio lingua a runtime, l'app
/// ricarica la MainWindow (vedi SettingsViewModel).
/// </summary>
public sealed class LocalizeExtension : MarkupExtension
{
    public LocalizeExtension() { }
    public LocalizeExtension(string key) { Key = key; }

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
        => LocalizationBridge.Instance.GetString(Key);
}
