using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty]
    private string trialBalanceDate = "";

    [ObservableProperty]
    private string trialBalanceStatus = "";

    [ObservableProperty]
    private IReadOnlyList<TrialBalanceDisplayRow> trialBalanceRows = [];

    private DateOnly loadedThroughDate;
    private AccountLedgerPosition? ledgerCursor;

    [ObservableProperty]
    private TrialBalanceDisplayRow? ledgerAccount;

    [ObservableProperty]
    private IReadOnlyList<string> ledgerLines = [];

    [ObservableProperty]
    private string ledgerStatus = "";

    [ObservableProperty]
    private bool hasOlderLedgerLines;

    partial void OnLedgerAccountChanged(TrialBalanceDisplayRow? value)
    {
        ledgerCursor = null;
        LedgerLines = [];
        LedgerStatus = "";
        HasOlderLedgerLines = false;
    }

    [RelayCommand]
    private async Task ReadLedgerAsync(bool older)
    {
        if (accountLedger is null || SelectedCompany is not { } company || LedgerAccount is not { } account ||
            (older && ledgerCursor is null))
        {
            return;
        }

        var through = loadedThroughDate;
        var cursor = older ? ledgerCursor : null;
        try
        {
            var rows = await Task.Run(() => accountLedger.ReadAsync(company.Id, account.Id, through, cursor));
            if (!ReferenceEquals(company, SelectedCompany) || !ReferenceEquals(account, LedgerAccount))
            {
                return;
            }

            LedgerLines = rows.Select(row => string.Create(CultureInfo.InvariantCulture,
                $"{row.Position.PostingDate:yyyy-MM-dd} · {row.Side} · {FormatRupees(row.AmountInPaise)} · {row.Position.JournalId:D}")).ToArray();
            ledgerCursor = rows.Count == 100 ? rows[^1].Position : null;
            HasOlderLedgerLines = ledgerCursor is not null;
            LedgerStatus = rows.Count == 0 ? "No more journal lines." : $"Journal lines through {through:yyyy-MM-dd}";
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Account ledger read failed");
            if (ReferenceEquals(company, SelectedCompany) && ReferenceEquals(account, LedgerAccount))
            {
                LedgerStatus = "Could not read the account ledger.";
            }
        }
    }

    [RelayCommand]
    private Task LoadLedgerAsync() => ReadLedgerAsync(older: false);

    [RelayCommand]
    private Task LoadOlderLedgerAsync() => ReadLedgerAsync(older: true);

    [RelayCommand]
    private async Task LoadTrialBalanceAsync()
    {
        if (trialBalance is null || SelectedCompany is not { } company)
        {
            TrialBalanceStatus = "Select a company first.";
            return;
        }

        LedgerAccount = null;
        TrialBalanceRows = [];
        if (!DateOnly.TryParseExact(TrialBalanceDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var throughDate))
        {
            TrialBalanceStatus = "Enter a valid cutoff date.";
            return;
        }

        TrialBalanceStatus = "Reading trial balance…";
        try
        {
            var rows = await Task.Run(() => trialBalance.ReadAsync(company.Id, throughDate));
            if (!ReferenceEquals(company, SelectedCompany))
            {
                return;
            }

            loadedThroughDate = throughDate;
            TrialBalanceRows = rows.Select(row => new TrialBalanceDisplayRow(row.AccountId,
                row.AccountCode is null ? row.AccountId.ToString("D") : $"{row.AccountCode} · {row.AccountName}",
                FormatRupees(row.NetDebitInPaise), FormatRupees(row.NetCreditInPaise))).ToArray();
            var debit = rows.Sum(row => (decimal)row.NetDebitInPaise);
            var credit = rows.Sum(row => (decimal)row.NetCreditInPaise);
            TrialBalanceStatus = rows.Count == 0 ? "No posted amounts through this date." :
                $"Through {throughDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} · Debit {FormatRupees(debit)} · Credit {FormatRupees(credit)}";
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Trial balance read failed");
            if (ReferenceEquals(company, SelectedCompany))
            {
                TrialBalanceStatus = "Could not read the trial balance.";
            }
        }
    }

    private static string FormatRupees(decimal paise) =>
        string.Create(CultureInfo.GetCultureInfo("en-IN"), $"₹{paise / 100m:N2}");
}

public sealed record TrialBalanceDisplayRow(Guid Id, string Account, string Debit, string Credit);
