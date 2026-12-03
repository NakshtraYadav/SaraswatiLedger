using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using System.Diagnostics;
using System.Globalization;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel(IDashboardQuery dashboardQuery, IApplicationSettingsStore settingsStore,
    ICompanySetup? companySetup = null, ICompanyDirectory? companyDirectory = null,
    IChartOfAccounts? chart = null, JournalPostingService? journalPosting = null,
    IJournalHistoryQuery? journalHistory = null, ITrialBalanceQuery? trialBalance = null,
    IAccountLedgerQuery? accountLedger = null, IFinancialYearDirectory? yearDirectory = null,
    IFinancialYearClosing? yearClosing = null, IWorkspaceBackup? workspaceBackup = null,
    IWorkspaceRecovery? workspaceRecovery = null) : PageViewModel(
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
    private string accountCode = "";

    [ObservableProperty]
    private string accountName = "";

    [ObservableProperty]
    private string chartStatus = "";

    [ObservableProperty]
    private IReadOnlyList<ChartAccount> accounts = [];

    [ObservableProperty]
    private bool hasMoreAccounts;

    partial void OnSelectedCompanyChanged(CompanyListItem? value)
    {
        DebitAccount = null;
        CreditAccount = null;
        JournalAmount = "";
        JournalStatus = "";
        HistoryEntries = [];
        SelectedJournal = null;
        NextJournal = null;
        HistoryStatus = "";
        TrialBalanceRows = [];
        TrialBalanceStatus = "";
        LedgerAccount = null;
        FinancialYears = [];
        SelectedYear = null;
        YearStatus = "";
        HasOlderYears = false;
        Accounts = [];
        HasMoreAccounts = false;
        AccountCode = "";
        AccountName = "";
        ChartStatus = value is null ? "" : "Load accounts to view this company's chart.";
    }

    [RelayCommand]
    private Task LoadAccountsAsync() => ReadAccountsAsync(append: false);

    [RelayCommand]
    private Task LoadMoreAccountsAsync() => ReadAccountsAsync(append: true);

    private async Task ReadAccountsAsync(bool append)
    {
        if (chart is null || SelectedCompany is not { } company || (append && !HasMoreAccounts))
        {
            return;
        }

        try
        {
            var cursor = append ? Accounts[^1].Code : null;
            var page = await Task.Run(() => chart.ReadAsync(company.Id, cursor));
            if (ReferenceEquals(company, SelectedCompany))
            {
                Accounts = append ? Accounts.Concat(page).ToArray() : page;
                HasMoreAccounts = page.Count == 100;
                ChartStatus = Accounts.Count == 0 ? "No accounts yet." : $"Accounts loaded: {Accounts.Count}";
            }
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Could not load accounts");
            if (ReferenceEquals(company, SelectedCompany))
            {
                ChartStatus = "Could not load accounts. Try again.";
            }
        }
    }

    [RelayCommand]
    private async Task CreateAccountAsync()
    {
        if (chart is null || SelectedCompany is not { } company)
        {
            return;
        }

        var code = AccountCode;
        var name = AccountName;
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            ChartStatus = "Enter an account code and name.";
            return;
        }

        try
        {
            await Task.Run(() => chart.CreateAsync(company.Id, code, name));
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Account creation failed");
            if (ReferenceEquals(company, SelectedCompany))
            {
                ChartStatus = "Could not create the account. Check that the code is unique and try again.";
            }

            return;
        }

        if (ReferenceEquals(company, SelectedCompany))
        {
            AccountCode = "";
            AccountName = "";
            await ReadAccountsAsync(append: false);
        }
    }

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
