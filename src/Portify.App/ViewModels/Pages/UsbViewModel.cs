using System.Collections.ObjectModel;
using System.Windows.Input;
using Portify.Core.Models;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

public sealed class UsbViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    public ObservableCollection<UsbDrive> Drives { get; } = new();
    public ObservableCollection<PortableApp> Apps { get; } = new();

    private UsbDrive? _selectedDrive;
    public UsbDrive? SelectedDrive { get => _selectedDrive; set => SetProperty(ref _selectedDrive, value); }

    private PortableApp? _selectedApp;
    public PortableApp? SelectedApp { get => _selectedApp; set => SetProperty(ref _selectedApp, value); }

    private int _progress;
    public int Progress { get => _progress; set => SetProperty(ref _progress, value); }

    private string _statusMessage = string.Empty;
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public ICommand RefreshCommand { get; }
    public ICommand ExportCommand { get; }

    public UsbViewModel(ServiceLocator services)
    {
        _services = services;
        RefreshCommand = new RelayCommand(_ => Load());
        ExportCommand = new RelayCommand(async _ => await ExportAsync(),
            _ => SelectedDrive is not null && SelectedApp is not null);
        Load();
    }

    private void Load()
    {
        Drives.Clear();
        foreach (var d in _services.Usb.ListDrives()) Drives.Add(d);
        Apps.Clear();
        foreach (var a in _services.Apps.ListAsync().GetAwaiter().GetResult()) Apps.Add(a);
    }

    private async Task ExportAsync()
    {
        if (SelectedApp is null || SelectedDrive is null) return;
        var progress = new Progress<(int percent, string message)>(p =>
        {
            Progress = p.percent; StatusMessage = p.message;
        });
        try
        {
            await _services.Usb.ExportAppToUsbAsync(SelectedApp.Id, SelectedDrive.DriveLetter, progress);
            StatusMessage = "OK";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _services.Logger.Error(nameof(UsbViewModel), ex.Message, ex);
        }
    }
}
