using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using System.Diagnostics;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel(IDashboardQuery dashboardQuery, IApplicationSettingsStore settingsStore) : PageViewModel(
    "Dashboard",
    "Local business workspace")
{
    private long? lastSuccessfulRead;

    public async Task ActivateAsync()
    {
        if (lastSuccessfulRead is long timestamp)
        {
            var settings = await LoadRefreshPreferencesAsync();
            var cacheLifetime = settings.PerformanceMode switch
            {
                PerformanceMode.Eco => TimeSpan.FromMinutes(5),
                PerformanceMode.Performance => TimeSpan.Zero,
                _ => TimeSpan.FromSeconds(30),
            };

            if (Stopwatch.GetElapsedTime(timestamp) < cacheLifetime)
            {
                return;
            }
        }

        await RefreshAsync();
    }

    private async Task<ApplicationSettings> LoadRefreshPreferencesAsync()
    {
        try
        {
            return await settingsStore.LoadAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Serilog.Log.Warning(exception, "Could not read dashboard preferences; using Balanced");
            return ApplicationSettings.Default;
        }
    }

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string databaseStatus = "Checking local database…";

    [ObservableProperty]
    private string companyStatus = "No companies yet";

    [ObservableProperty]
    private string databasePath = "Not initialized";

    [ObservableProperty]
    private string securityNotice = "Encryption verification is pending.";

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (IsLoading)
        {
            return;
        }

        IsLoading = true;
        try
        {
            // SQLite calls can do synchronous I/O even through the async API.
            var snapshot = await Task.Run(() => dashboardQuery.GetSnapshotAsync());
            DatabaseStatus = snapshot.IsDatabaseAvailable
                ? "Local SQLite database connected • Offline ready"
                : "Local database is unavailable";
            CompanyStatus = snapshot.CompanyCount == 1
                ? "1 company configured"
                : $"{snapshot.CompanyCount} companies configured";
            DatabasePath = snapshot.DataFilePath;
            SecurityNotice = snapshot.SecurityNotice;
            lastSuccessfulRead = Stopwatch.GetTimestamp();
        }
        catch (Exception exception)
        {
            lastSuccessfulRead = null;
            DatabaseStatus = $"Database check failed: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
