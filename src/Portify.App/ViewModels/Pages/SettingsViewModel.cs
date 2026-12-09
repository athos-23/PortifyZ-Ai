using System.Windows.Input;
using Portify.App.Services;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    public IReadOnlyList<string> Languages => LocalizationBridge.Instance.AvailableCultures;

    private string _selectedLanguage;
    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value))
            {
                LocalizationBridge.Instance.SetCulture(value);
                _services.Logger.Info(nameof(SettingsViewModel), $"Language set to {value}");
            }
        }
    }

    private string _aboutText = string.Empty;
    public string AboutText { get => _aboutText; set => SetProperty(ref _aboutText, value); }

    public ICommand RestartCommand { get; }

    public SettingsViewModel(ServiceLocator services)
    {
        _services = services;
        _selectedLanguage = LocalizationBridge.Instance.CurrentCulture;
        AboutText = "Portify 1.0.0\r\nPortable Application Creator & Manager\r\n\r\nMIT License - 2026 Portify Project\r\n\r\nMotore: Portify.PortableEngine (separato dalla UI).";
        RestartCommand = new RelayCommand(_ => Restart());
    }

    private void Restart()
    {
        // Suggerimento: ricaricare la MainWindow per applicare la nuova lingua.
        // L'implementazione reale può usare System.Windows.Forms.Application.Restart() o
        // ri-istanziare la MainWindow.
        var wnd = System.Windows.Application.Current.MainWindow;
        if (wnd is not null)
        {
            wnd.Hide();
            var newWnd = new MainWindow();
            newWnd.Show();
            wnd.Close();
            System.Windows.Application.Current.MainWindow = newWnd;
        }
    }
}
