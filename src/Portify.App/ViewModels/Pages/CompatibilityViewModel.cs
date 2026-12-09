using System.Collections.ObjectModel;
using System.Windows.Input;
using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

public sealed class CompatibilityViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    private string _targetPath = string.Empty;
    public string TargetPath { get => _targetPath; set => SetProperty(ref _targetPath, value); }

    private CompatibilityInfo? _result;
    public CompatibilityInfo? Result
    {
        get => _result;
        set
        {
            if (SetProperty(ref _result, value))
                OnPropertyChanged(nameof(LevelText));
        }
    }

    public string LevelText => Result?.Level switch
    {
        CompatibilityLevel.Full => "Full",
        CompatibilityLevel.Partial => "Partial",
        CompatibilityLevel.Limited => "Limited",
        CompatibilityLevel.NotPortable => "Not portable",
        _ => "-"
    };

    public ObservableCollection<CompatibilityIssue> Issues { get; } = new();

    public ICommand AnalyzeCommand { get; }
    public ICommand BrowseCommand { get; }

    public CompatibilityViewModel(ServiceLocator services)
    {
        _services = services;
        AnalyzeCommand = new RelayCommand(async _ => await AnalyzeAsync(), _ => !string.IsNullOrWhiteSpace(TargetPath));
        BrowseCommand = new RelayCommand(_ =>
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog();
            if (dlg.ShowDialog() == true) TargetPath = dlg.FolderName;
        });
    }

    private async Task AnalyzeAsync()
    {
        Issues.Clear();
        try
        {
            if (Directory.Exists(TargetPath))
                Result = await _services.Compatibility.CheckFolderAsync(TargetPath);
            else if (File.Exists(TargetPath))
                Result = await _services.Compatibility.CheckInstallerAsync(TargetPath);
            else
            {
                Result = null;
                return;
            }

            if (Result is not null)
                foreach (var i in Result.Issues) Issues.Add(i);
        }
        catch (Exception ex)
        {
            _services.Logger.Error(nameof(CompatibilityViewModel), ex.Message, ex);
        }
    }
}
