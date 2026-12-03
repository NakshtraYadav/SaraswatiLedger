using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using System.Diagnostics;
using System.Globalization;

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

    [ObservableProperty]
    private string resourceSnapshot = "Sample the app to see memory and CPU time.";

    [RelayCommand]
    private void SampleResources()
    {
        using var process = Process.GetCurrentProcess();
        var workingSetMiB = process.WorkingSet64 / (1024.0 * 1024.0);
        ResourceSnapshot = string.Create(CultureInfo.CurrentCulture,
            $"Resident memory: {workingSetMiB:N1} MiB • CPU time since launch: {process.TotalProcessorTime.TotalSeconds:N1} s");
    }

    public async Task LoadAsync()
    {
        ApplicationSettings settings;
        try
        {
            settings = await settingsStore.LoadAsync();
            SaveStatus = "Preferences are stored locally on this PC.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Serilog.Log.Warning(exception, "Could not load local preferences");
            settings = ApplicationSettings.Default;
            SaveStatus = "Could not read preferences. Showing defaults. Saving replaces the existing file.";
        }
        SelectedPerformanceMode = settings.PerformanceMode;
        PauseNonEssentialWorkWhenBusy = settings.PauseNonEssentialWorkWhenBusy;
        DiagnosticsOptIn = settings.DiagnosticsOptIn;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            await settingsStore.SaveAsync(new ApplicationSettings(
                SelectedPerformanceMode,
                PauseNonEssentialWorkWhenBusy,
                DiagnosticsOptIn));
            SaveStatus = "Saved locally.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(exception, "Could not save local preferences");
            SaveStatus = "Could not save preferences. Check folder permissions or available disk space and retry.";
        }
    }
}
