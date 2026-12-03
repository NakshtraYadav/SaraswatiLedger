using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel(IDashboardQuery dashboardQuery) : PageViewModel(
    "Dashboard",
    "Local business workspace")
{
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
        IsLoading = true;
        try
        {
            var snapshot = await dashboardQuery.GetSnapshotAsync();
            DatabaseStatus = snapshot.IsDatabaseAvailable
                ? "Local SQLite database connected • Offline ready"
                : "Local database is unavailable";
            CompanyStatus = snapshot.CompanyCount == 1
                ? "1 company configured"
                : $"{snapshot.CompanyCount} companies configured";
            DatabasePath = snapshot.DataFilePath;
            SecurityNotice = snapshot.SecurityNotice;
        }
        catch (Exception exception)
        {
            DatabaseStatus = $"Database check failed: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
