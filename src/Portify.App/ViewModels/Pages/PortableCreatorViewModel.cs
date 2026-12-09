using System.Collections.ObjectModel;
using System.Windows.Input;
using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.Infrastructure;
using Portify.App.Services;

namespace Portify.App.ViewModels.Pages;

/// <summary>
/// Pagina Portable Creator: usa <c>IPortableEngine</c> per creare pacchetti portable.
/// Tutto il lavoro pesante è delegato al motore; la UI si limita a raccogliere i parametri.
/// </summary>
public sealed class PortableCreatorViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    private string _sourcePath = string.Empty;
    public string SourcePath { get => _sourcePath; set => SetProperty(ref _sourcePath, value); }

    private string _destinationPath = string.Empty;
    public string DestinationPath { get => _destinationPath; set => SetProperty(ref _destinationPath, value); }

    private string _appName = string.Empty;
    public string AppName { get => _appName; set => SetProperty(ref _appName, value); }

    private string _appVersion = "1.0.0";
    public string AppVersion { get => _appVersion; set => SetProperty(ref _appVersion, value); }

    private string _customIconPath = string.Empty;
    public string CustomIconPath { get => _customIconPath; set => SetProperty(ref _customIconPath, value); }

    private string _relativeExecutable = string.Empty;
    public string RelativeExecutable { get => _relativeExecutable; set => SetProperty(ref _relativeExecutable, value); }

    private PackageSourceType _sourceType = PackageSourceType.Folder;
    public PackageSourceType SourceType
    {
        get => _sourceType;
        set => SetProperty(ref _sourceType, value);
    }

    private AppCategory _category = AppCategory.Utilities;
    public AppCategory Category { get => _category; set => SetProperty(ref _category, value); }

    private bool _dryRun = true;
    public bool DryRun { get => _dryRun; set => SetProperty(ref _dryRun, value); }

    private int _progress;
    public int Progress { get => _progress; set => SetProperty(ref _progress, value); }

    private string _statusMessage = string.Empty;
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    private CompatibilityInfo? _compatibility;
    public CompatibilityInfo? Compatibility
    {
        get => _compatibility;
        set
        {
            if (SetProperty(ref _compatibility, value))
            {
                OnPropertyChanged(nameof(CompatibilityLevelText));
                OnPropertyChanged(nameof(CanBuild));
            }
        }
    }

    public string CompatibilityLevelText => Compatibility?.Level switch
    {
        CompatibilityLevel.Full => LocalizationBridge.Instance.GetString("compat.level.full"),
        CompatibilityLevel.Partial => LocalizationBridge.Instance.GetString("compat.level.partial"),
        CompatibilityLevel.Limited => LocalizationBridge.Instance.GetString("compat.level.limited"),
        CompatibilityLevel.NotPortable => LocalizationBridge.Instance.GetString("compat.level.notportable"),
        _ => "-"
    };

    public bool CanBuild => Compatibility is not null && Compatibility.Level != CompatibilityLevel.NotPortable;

    public ObservableCollection<string> Issues { get; } = new();

    public ICommand AnalyzeCommand { get; }
    public ICommand BuildCommand { get; }
    public ICommand BrowseSourceCommand { get; }
    public ICommand BrowseDestCommand { get; }
    public ICommand BrowseIconCommand { get; }

    public PortableCreatorViewModel(ServiceLocator services)
    {
        _services = services;
        AnalyzeCommand = new RelayCommand(async _ => await AnalyzeAsync(), _ => !string.IsNullOrWhiteSpace(SourcePath));
        BuildCommand = new RelayCommand(async _ => await BuildAsync(), _ => CanBuild && !string.IsNullOrWhiteSpace(DestinationPath));
        BrowseSourceCommand = new RelayCommand(_ => SourcePath = BrowseFolder() ?? SourcePath);
        BrowseDestCommand = new RelayCommand(_ => DestinationPath = BrowseFolder() ?? DestinationPath);
        BrowseIconCommand = new RelayCommand(_ => CustomIconPath = BrowseFile("Icon files|*.ico|All files|*.*") ?? CustomIconPath);

        // Default destination = libreria Portify/Apps
        DestinationPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Portify", "Apps");
    }

    private async Task AnalyzeAsync()
    {
        Issues.Clear();
        StatusMessage = "Analyzing...";
        try
        {
            var req = new PackageBuildRequest
            {
                SourcePath = SourcePath,
                SourceType = SourceType,
                RelativeExecutable = RelativeExecutable,
                DryRun = true
            };
            Compatibility = await _services.Engine.AnalyzeAsync(req);
            foreach (var i in Compatibility.Issues)
                Issues.Add($"[{i.Severity}] {i.Code}: {i.Message}");
            StatusMessage = $"Score: {Compatibility.Score}/100";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _services.Logger.Error(nameof(PortableCreatorViewModel), ex.Message, ex);
        }
    }

    private async Task BuildAsync()
    {
        Issues.Clear();
        var progress = new Progress<(int percent, string message)>(p =>
        {
            Progress = p.percent;
            StatusMessage = p.message;
        });

        try
        {
            var req = new PackageBuildRequest
            {
                SourcePath = SourcePath,
                SourceType = SourceType,
                DestinationPath = DestinationPath,
                AppName = AppName,
                AppVersion = AppVersion,
                CustomIconPath = CustomIconPath,
                RelativeExecutable = RelativeExecutable,
                Category = Category,
                Mode = PortabilityMode.Copy,
                DryRun = DryRun
            };

            var result = await _services.Engine.BuildAsync(req, progress);
            if (result.Success)
            {
                StatusMessage = "OK";
                // Registra l'app nella libreria Portify
                var manifest = await Portify.PortableEngine.IO.ManifestManager.ReadAsync(result.PackagePath);
                var app = new PortableApp
                {
                    Id = manifest?.Id ?? Guid.NewGuid().ToString("N"),
                    Name = AppName,
                    Version = AppVersion,
                    Category = Category,
                    Status = AppStatus.Registered,
                    PackagePath = result.PackagePath,
                    IconPath = manifest?.IconPath ?? string.Empty,
                    ExecutablePath = manifest?.ExecutablePath ?? string.Empty,
                    SizeBytes = DirSize(result.PackagePath),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await _services.Apps.AddAsync(app);
            }
            else
            {
                StatusMessage = result.ErrorMessage ?? "Build failed";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _services.Logger.Error(nameof(PortableCreatorViewModel), ex.Message, ex);
        }
    }

    private static long DirSize(string path)
    {
        if (!Directory.Exists(path)) return 0;
        return new DirectoryInfo(path).EnumerateFiles("*.*", SearchOption.AllDirectories).Sum(f => f.Length);
    }

    private string? BrowseFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select folder",
            Multiselect = false
        };
        return dlg.ShowDialog() == true ? dlg.FolderName : null;
    }

    private string? BrowseFile(string filter)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = filter };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }
}
