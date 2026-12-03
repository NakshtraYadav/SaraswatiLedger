using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty]
    private IReadOnlyList<JournalHistoryCursor> historyEntries = [];

    [ObservableProperty]
    private JournalHistoryCursor? selectedJournal;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNextJournalPage))]
    private JournalHistoryCursor? nextJournal;

    [ObservableProperty]
    private IReadOnlyList<string> journalDetails = [];

    [ObservableProperty]
    private string historyStatus = "";

    public bool HasNextJournalPage => NextJournal is not null;

    partial void OnSelectedJournalChanged(JournalHistoryCursor? value) => JournalDetails = [];

    [RelayCommand]
    private Task LoadHistoryAsync() => ReadHistoryAsync(null);

    [RelayCommand]
    private Task NextHistoryPageAsync() => NextJournal is { } cursor ? ReadHistoryAsync(cursor) : Task.CompletedTask;

    private async Task ReadHistoryAsync(JournalHistoryCursor? cursor)
    {
        if (journalHistory is null || SelectedCompany is not { } company)
        {
            return;
        }

        try
        {
            var page = await Task.Run(() => journalHistory.ReadAsync(company.Id, 50, cursor));
            if (ReferenceEquals(company, SelectedCompany))
            {
                SelectedJournal = null;
                HistoryEntries = page.Entries;
                NextJournal = page.Next;
                HistoryStatus = page.Entries.Count == 0 ? "No journals on this page." : "Select a journal to view its lines.";
            }
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Journal history read failed");
            if (ReferenceEquals(company, SelectedCompany))
            {
                HistoryStatus = "Could not read journal history.";
            }
        }
    }

    [RelayCommand]
    private async Task OpenJournalAsync()
    {
        if (journalHistory is null || SelectedCompany is not { } company || SelectedJournal is not { } selected)
        {
            return;
        }

        try
        {
            var entry = await Task.Run(() => journalHistory.FindAsync(company.Id, selected.JournalId));
            if (ReferenceEquals(company, SelectedCompany) && ReferenceEquals(selected, SelectedJournal))
            {
                JournalDetails = entry?.Lines.Select(line =>
                {
                    var account = Accounts.FirstOrDefault(item => item.Id == line.AccountId);
                    var label = account is null ? line.AccountId.ToString("D") : $"{account.Code} {account.Name}";
                    return string.Create(CultureInfo.CurrentCulture,
                        $"{line.Side} · ₹{line.AmountInPaise / 100m:N2} · {label}");
                }).ToArray() ?? [];
                HistoryStatus = entry is null ? "The journal could not be found." : $"Journal {selected.JournalId:D}";
            }
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Journal detail read failed");
            if (ReferenceEquals(company, SelectedCompany) && ReferenceEquals(selected, SelectedJournal))
            {
                HistoryStatus = "Could not open the selected journal.";
            }
        }
    }
}
