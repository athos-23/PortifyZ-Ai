using System.Windows.Input;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

public sealed class BackupViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    private string _archivePath = string.Empty;
    public string ArchivePath { get => _archivePath; set => SetProperty(ref _archivePath, value); }

    private int _progress;
    public int Progress { get => _progress; set => SetProperty(ref _progress, value); }

    private string _statusMessage = string.Empty;
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public ICommand BrowseCommand { get; }
    public ICommand BackupAllCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand VerifyCommand { get; }

    public BackupViewModel(ServiceLocator services)
    {
        _services = services;
        BrowseCommand = new RelayCommand(_ =>
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "ZIP archives|*.zip", DefaultExt = ".zip" };
            if (dlg.ShowDialog() == true) ArchivePath = dlg.FileName;
        });
        BackupAllCommand = new RelayCommand(async _ => await BackupAllAsync(),
            _ => !string.IsNullOrWhiteSpace(ArchivePath));
        RestoreCommand = new RelayCommand(async _ => await RestoreAsync(),
            _ => !string.IsNullOrWhiteSpace(ArchivePath));
        VerifyCommand = new RelayCommand(async _ => await VerifyAsync(),
            _ => !string.IsNullOrWhiteSpace(ArchivePath));
    }

    private async Task BackupAllAsync()
    {
        var progress = new Progress<(int percent, string message)>(p =>
        {
            Progress = p.percent; StatusMessage = p.message;
        });
        try
        {
            await _services.Backup.BackupAllAsync(ArchivePath, progress);
            StatusMessage = "OK";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _services.Logger.Error(nameof(BackupViewModel), ex.Message, ex);
        }
    }

    private async Task RestoreAsync()
    {
        var progress = new Progress<(int percent, string message)>(p =>
        {
            Progress = p.percent; StatusMessage = p.message;
        });
        try
        {
            await _services.Backup.RestoreAsync(ArchivePath, null, progress);
            StatusMessage = "OK";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _services.Logger.Error(nameof(BackupViewModel), ex.Message, ex);
        }
    }

    private async Task VerifyAsync()
    {
        var ok = await _services.Backup.VerifyArchiveAsync(ArchivePath);
        StatusMessage = ok ? "OK" : "Invalid";
    }
}
