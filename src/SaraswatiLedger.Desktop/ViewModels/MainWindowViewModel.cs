using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using SaraswatiLedger.Modules;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class MainWindowViewModel(
    IDatabaseInitializer databaseInitializer,
    DashboardViewModel dashboard,
    Func<SettingsViewModel> settingsFactory) : ObservableObject
{
    public IReadOnlyList<ModuleDescriptor> Modules { get; } = ModuleCatalog.Available;

    [ObservableProperty]
    private PageViewModel? currentPage;

    [ObservableProperty]
    private string applicationStatus = "Starting local workspace…";

    [RelayCommand]
    public async Task InitializeAsync()
    {
        try
        {
            await Task.Run(() => databaseInitializer.InitializeAsync());
            await NavigateAsync("dashboard");
            ApplicationStatus = "Offline-first • No background services";
        }
        catch (Exception exception)
        {
            ApplicationStatus = $"Startup needs attention: {exception.Message}";
        }
    }

    [RelayCommand]
    private async Task NavigateAsync(string? destination)
    {
        switch (destination)
        {
            case "dashboard":
                CurrentPage = dashboard;
                await dashboard.ActivateAsync();
                break;
            case "settings":
                var settings = settingsFactory();
                await settings.LoadAsync();
                CurrentPage = settings;
                break;
            case "sales":
            case "inventory":
            case "reports":
                var module = Modules.Single(item => item.Id == destination);
                CurrentPage = new PlannedModuleViewModel(module.DisplayName, module.Description);
                break;
        }
    }
}
