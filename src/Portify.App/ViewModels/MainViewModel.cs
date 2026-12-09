using System.Windows.Input;
using Portify.App.Views;
using Portify.App.ViewModels.Pages;
using Portify.Core.Interfaces;
using Portify.Infrastructure;

namespace Portify.App.ViewModels;

/// <summary>
/// ViewModel principale: gestisce la navigazione laterale tra le pagine.
/// Espone i ViewModel delle pagine e una proprietà <see cref="CurrentPage"/>.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;
    private object _currentPage;

    public DashboardViewModel Dashboard { get; }
    public PortableManagerViewModel Manager { get; }
    public PortableCreatorViewModel Creator { get; }
    public CompatibilityViewModel Compatibility { get; }
    public UsbViewModel Usb { get; }
    public BackupViewModel Backup { get; }
    public SettingsViewModel Settings { get; }

    public object CurrentPage
    {
        get => _currentPage;
        set => SetProperty(ref _currentPage, value);
    }

    public ICommand NavigateCommand { get; }

    public MainViewModel(ServiceLocator services)
    {
        _services = services;
        Dashboard = new DashboardViewModel(services);
        Manager = new PortableManagerViewModel(services);
        Creator = new PortableCreatorViewModel(services);
        Compatibility = new CompatibilityViewModel(services);
        Usb = new UsbViewModel(services);
        Backup = new BackupViewModel(services);
        Settings = new SettingsViewModel(services);
        _currentPage = Dashboard;
        NavigateCommand = new RelayCommand(Navigate);
    }

    private void Navigate(object? parameter)
    {
        CurrentPage = parameter switch
        {
            "dashboard" => Dashboard,
            "manager" => Manager,
            "creator" => Creator,
            "compat" => Compatibility,
            "usb" => Usb,
            "backup" => Backup,
            "settings" => Settings,
            _ => CurrentPage
        };
    }
}

/// <summary>RelayCommand minimale.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Predicate<object?>? _canExecute;

    public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
    public event EventHandler? CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }
}
