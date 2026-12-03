using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty] private IReadOnlyList<FinancialYear> financialYears = [];
    [ObservableProperty] private FinancialYear? selectedYear;
    [ObservableProperty] private string newYearStart = "";
    [ObservableProperty] private string newYearEnd = "";
    [ObservableProperty] private string yearStatus = "";
    [ObservableProperty] private bool confirmYearClose;
    [ObservableProperty] private bool hasOlderYears;
    [ObservableProperty] private bool isYearBusy;

    partial void OnSelectedYearChanged(FinancialYear? value) => ConfirmYearClose = false;

    [RelayCommand]
    private Task LoadYearsAsync() => RunYearActionAsync(async company =>
    {
        await ReadYearsAsync(company, null);
        return "Financial years loaded.";
    });

    [RelayCommand]
    private Task LoadOlderYearsAsync() => RunYearActionAsync(async company =>
    {
        if (FinancialYears.Count > 0)
        {
            await ReadYearsAsync(company, FinancialYears[^1].StartsOn);
        }

        return "Older financial years loaded.";
    });

    [RelayCommand]
    private Task OpenYearAsync() => RunYearActionAsync(async company =>
    {
        if (!ParseYearDate(NewYearStart, out var start) || !ParseYearDate(NewYearEnd, out var end) || end < start)
        {
            return "Enter a valid start and end date.";
        }

        await Task.Run(() => yearClosing!.OpenAsync(company.Id, start, end));
        await ReadYearsAsync(company, null);
        return "Financial year opened.";
    });

    [RelayCommand]
    private Task CloseYearAsync() => RunYearActionAsync(async company =>
    {
        if (!ConfirmYearClose || SelectedYear is not { IsClosed: false } year || year.CompanyId != company.Id)
        {
            return "Select an open year and confirm before closing.";
        }

        var closed = await Task.Run(() => yearClosing!.CloseAsync(company.Id, year.StartsOn));
        await ReadYearsAsync(company, null);
        return closed ? "Financial year closed." : "The selected year was already closed or unavailable.";
    });

    private async Task RunYearActionAsync(Func<CompanyListItem, Task<string>> action)
    {
        if (IsYearBusy || yearDirectory is null || yearClosing is null || SelectedCompany is not { } company)
        {
            return;
        }

        IsYearBusy = true;
        try
        {
            var status = await action(company);
            if (ReferenceEquals(company, SelectedCompany))
            {
                YearStatus = status;
            }
        }
        catch (Exception exception)
        {
            Serilog.Log.Warning(exception, "Financial year operation failed");
            if (ReferenceEquals(company, SelectedCompany))
            {
                YearStatus = "Could not complete the operation. Check the dates for overlap and reload the list.";
            }
        }
        finally
        {
            IsYearBusy = false;
        }
    }

    private async Task ReadYearsAsync(CompanyListItem company, DateOnly? before)
    {
        var years = await Task.Run(() => yearDirectory!.ReadAsync(company.Id, before));
        if (ReferenceEquals(company, SelectedCompany))
        {
            SelectedYear = null;
            FinancialYears = years;
            HasOlderYears = years.Count == 100;
        }
    }

    private static bool ParseYearDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
