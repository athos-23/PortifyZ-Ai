using System.Collections.ObjectModel;
using Portify.Core.Models;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

/// <summary>
/// Pagina Dashboard: statistiche libreria + collegamenti rapidi.
/// </summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    public ObservableCollection<PortableApp> RecentApps { get; } = new();

    private int _appCount;
    public int AppCount
    {
        get => _appCount;
        private set => SetProperty(ref _appCount, value);
    }

    private long _sizeBytes;
    public long SizeBytes
    {
        get => _sizeBytes;
        private set
        {
            if (SetProperty(ref _sizeBytes, value))
                OnPropertyChanged(nameof(SizeFormatted));
        }
    }

    public string SizeFormatted => FormatBytes(SizeBytes);

    private int _runningCount;
    public int RunningCount
    {
        get => _runningCount;
        private set => SetProperty(ref _runningCount, value);
    }

    public DashboardViewModel(ServiceLocator services)
    {
        _services = services;
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        var apps = await _services.Apps.ListAsync();
        AppCount = apps.Count;
        SizeBytes = apps.Sum(a => a.SizeBytes);
        RunningCount = apps.Count(a => a.Status == AppStatus.Running);

        RecentApps.Clear();
        foreach (var app in apps.Where(a => a.LastLaunchedAt.HasValue)
                                .OrderByDescending(a => a.LastLaunchedAt!.Value)
                                .Take(5))
        {
            RecentApps.Add(app);
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double size = bytes;
        int u = 0;
        while (size >= 1024 && u < units.Length - 1) { size /= 1024; u++; }
        return $"{size:0.##} {units[u]}";
    }
}
