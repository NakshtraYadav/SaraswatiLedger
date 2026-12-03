using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class SettingsViewModel(IApplicationSettingsStore settingsStore) : PageViewModel(
    "Settings",
    "Performance and local preferences")
{
    public IReadOnlyList<PerformanceMode> PerformanceModes { get; } = Enum.GetValues<PerformanceMode>();

    [ObservableProperty]
    private PerformanceMode selectedPerformanceMode = ApplicationSettings.Default.PerformanceMode;

    [ObservableProperty]
    private bool pauseNonEssentialWorkWhenBusy = ApplicationSettings.Default.PauseNonEssentialWorkWhenBusy;

    [ObservableProperty]
    private bool diagnosticsOptIn = ApplicationSettings.Default.DiagnosticsOptIn;

    [ObservableProperty]
    private string saveStatus = "Loading local preferences…";

    public async Task LoadAsync()
    {
        var settings = await settingsStore.LoadAsync();
        SelectedPerformanceMode = settings.PerformanceMode;
        PauseNonEssentialWorkWhenBusy = settings.PauseNonEssentialWorkWhenBusy;
        DiagnosticsOptIn = settings.DiagnosticsOptIn;
        SaveStatus = "Preferences are stored locally on this PC.";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        await settingsStore.SaveAsync(new ApplicationSettings(
            SelectedPerformanceMode,
            PauseNonEssentialWorkWhenBusy,
            DiagnosticsOptIn));
        SaveStatus = "Saved locally.";
    }
}
