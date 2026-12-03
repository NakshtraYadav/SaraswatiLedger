using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty]
    private string trialBalanceDate = "";

    [ObservableProperty]
    private string trialBalanceStatus = "";

    [ObservableProperty]
    private IReadOnlyList<TrialBalanceDisplayRow> trialBalanceRows = [];

    [RelayCommand]
    private async Task LoadTrialBalanceAsync()
    {
        if (trialBalance is null || SelectedCompany is not { } company)
        {
            TrialBalanceStatus = "Select a company first.";
            return;
        }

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

            TrialBalanceRows = rows.Select(row => new TrialBalanceDisplayRow(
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

public sealed record TrialBalanceDisplayRow(string Account, string Debit, string Credit);
