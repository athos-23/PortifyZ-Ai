using System.Collections.ObjectModel;
using System.Windows.Input;
using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.Infrastructure;

namespace Portify.App.ViewModels.Pages;

public sealed class PortableManagerViewModel : ViewModelBase
{
    private readonly ServiceLocator _services;

    public ObservableCollection<PortableApp> Apps { get; } = new();

    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
                _ = RefreshAsync();
        }
    }

    private PortableApp? _selectedApp;
    public PortableApp? SelectedApp
    {
        get => _selectedApp;
        set => SetProperty(ref _selectedApp, value);
    }

    public ICommand LaunchCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RefreshCommand { get; }

    public PortableManagerViewModel(ServiceLocator services)
    {
        _services = services;
        LaunchCommand = new RelayCommand(async _ => await LaunchAsync(), _ => SelectedApp is not null);
        RemoveCommand = new RelayCommand(async _ => await RemoveAsync(), _ => SelectedApp is not null);
        RefreshCommand = new RelayCommand(_ => _ = RefreshAsync());
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        var apps = await _services.Apps.SearchAsync(
            string.IsNullOrWhiteSpace(SearchQuery) ? null : SearchQuery,
            category: null);
        Apps.Clear();
        foreach (var a in apps) Apps.Add(a);
    }

    private async Task LaunchAsync()
    {
        if (SelectedApp is null) return;
        try
        {
            await _services.Launcher.LaunchAsync(SelectedApp.PackagePath);
            await _services.Apps.UpdateStatusAsync(SelectedApp.Id, AppStatus.Running);
            await _services.Apps.SetLastLaunchedAsync(SelectedApp.Id, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _services.Logger.Error(nameof(PortableManagerViewModel), ex.Message, ex);
        }
    }

    private async Task RemoveAsync()
    {
        if (SelectedApp is null) return;
        await _services.Apps.DeleteAsync(SelectedApp.Id);
        if (Directory.Exists(SelectedApp.PackagePath))
        {
            try { Directory.Delete(SelectedApp.PackagePath, recursive: true); }
            catch (IOException) { /* best effort */ }
        }
        await RefreshAsync();
    }
}
