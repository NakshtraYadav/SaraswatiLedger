using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using System.Diagnostics;
using System.Globalization;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel(IDashboardQuery dashboardQuery, IApplicationSettingsStore settingsStore,
    ICompanySetup? companySetup = null, ICompanyDirectory? companyDirectory = null) : PageViewModel(
    "Dashboard",
    "Local business workspace")
{
    private long? lastSuccessfulRead;

    public bool HasCompanySetup => companySetup is not null;

    [ObservableProperty]
    private IReadOnlyList<CompanyListItem> companies = [];

    [ObservableProperty]
    private CompanyListItem? selectedCompany;

    [ObservableProperty]
    private bool hasMoreCompanies;

    [RelayCommand]
    private async Task LoadMoreCompaniesAsync()
    {
        if (companyDirectory is null || !HasMoreCompanies || IsLoading)
        {
            return;
        }

        IsLoading = true;
        try
        {
            var cursor = Companies[^1];
            var next = await Task.Run(() => companyDirectory.ReadAsync(cursor));
            var selection = SelectedCompany;
            Companies = Companies.Concat(next).ToArray();
            SelectedCompany = selection;
            HasMoreCompanies = next.Count == 100;
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Could not load more companies");
            CompanySetupStatus = "Could not load more companies. Try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [ObservableProperty]
    private string companyName = "";

    [ObservableProperty]
    private string yearStart = "";

    [ObservableProperty]
    private string yearEnd = "";

    [ObservableProperty]
    private string companySetupStatus = "";

    [RelayCommand]
    private async Task CreateCompanyAsync()
    {
        if (companySetup is null)
        {
            return;
        }

        var name = CompanyName.Trim();
        if (name.Length is 0 or > 200 ||
            !DateOnly.TryParseExact(YearStart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) ||
            !DateOnly.TryParseExact(YearEnd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end) ||
            end < start)
        {
            CompanySetupStatus = "Enter a company name (up to 200 characters) and a valid year date range.";
            return;
        }

        try
        {
            await Task.Run(() => companySetup.CreateAsync(name, start, end));
            CompanySetupStatus = "Company and first financial year saved.";
            CompanyName = "";
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Company setup failed");
            CompanySetupStatus = "Could not save the company. Check the encrypted workspace and try again.";
        }
    }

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
            if (companyDirectory is not null)
            {
                var selectedId = SelectedCompany?.Id;
                Companies = await Task.Run(() => companyDirectory.ReadAsync());
                SelectedCompany = Companies.FirstOrDefault(item => item.Id == selectedId)
                    ?? (Companies.Count > 0 ? Companies[0] : null);
                HasMoreCompanies = Companies.Count == 100;
            }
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
