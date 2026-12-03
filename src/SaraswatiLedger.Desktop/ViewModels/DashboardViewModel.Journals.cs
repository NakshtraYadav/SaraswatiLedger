using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty]
    private ChartAccount? debitAccount;

    [ObservableProperty]
    private ChartAccount? creditAccount;

    [ObservableProperty]
    private string journalDate = "";

    [ObservableProperty]
    private string journalAmount = "";

    [ObservableProperty]
    private string journalStatus = "";

    [RelayCommand]
    private async Task PostJournalAsync()
    {
        if (journalPosting is null || SelectedCompany is not { } company)
        {
            JournalStatus = "Select a company before posting.";
            return;
        }

        if (DebitAccount is not { IsPostingEnabled: true } debit ||
            CreditAccount is not { IsPostingEnabled: true } credit || debit.Id == credit.Id)
        {
            JournalStatus = "Choose two different enabled accounts.";
            return;
        }

        if (!DateOnly.TryParseExact(JournalDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
            !decimal.TryParse(JournalAmount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount <= 0 || amount > long.MaxValue / 100m || decimal.Round(amount, 2) != amount)
        {
            JournalStatus = "Enter a valid date and a positive rupee amount with up to two decimal places.";
            return;
        }

        var paise = (long)(amount * 100m);
        var entry = new JournalEntry(company.Id, date,
            [new(debit.Id, JournalSide.Debit, paise), new(credit.Id, JournalSide.Credit, paise)]);
        try
        {
            var id = await Task.Run(() => journalPosting.PostAsync(entry));
            if (ReferenceEquals(company, SelectedCompany))
            {
                JournalAmount = "";
                JournalStatus = $"Journal posted. Reference {id:D}";
            }
        }
        catch (InvalidOperationException exception)
        {
            if (ReferenceEquals(company, SelectedCompany))
            {
                JournalStatus = exception.Message;
            }
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Journal posting failed");
            if (ReferenceEquals(company, SelectedCompany))
            {
                JournalStatus = "Could not post the journal. Check the encrypted workspace and try again.";
            }
        }
    }
}
