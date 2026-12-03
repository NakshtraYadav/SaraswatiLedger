namespace SaraswatiLedger.Domain;

public sealed record PostingAccount(Guid Id, Guid CompanyId, bool IsPostingEnabled);

public sealed class FinancialYear
{
    public FinancialYear(Guid companyId, DateOnly startsOn, DateOnly endsOn, bool isClosed)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfLessThan(endsOn, startsOn);
        CompanyId = companyId;
        StartsOn = startsOn;
        EndsOn = endsOn;
        IsClosed = isClosed;
    }

    public Guid CompanyId { get; }
    public DateOnly StartsOn { get; }
    public DateOnly EndsOn { get; }
    public bool IsClosed { get; }
}

public static class JournalPosting
{
    public static void Validate(JournalEntry entry, FinancialYear financialYear, IEnumerable<PostingAccount> accounts)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(financialYear);
        ArgumentNullException.ThrowIfNull(accounts);

        if (financialYear.CompanyId != entry.CompanyId || financialYear.IsClosed ||
            entry.PostingDate < financialYear.StartsOn || entry.PostingDate > financialYear.EndsOn)
        {
            throw new InvalidOperationException("The posting date must be inside an open financial year for this company.");
        }

        var accountsById = accounts.ToDictionary(account => account.Id);
        foreach (var line in entry.Lines)
        {
            if (!accountsById.TryGetValue(line.AccountId, out var account) ||
                account.CompanyId != entry.CompanyId || !account.IsPostingEnabled)
            {
                throw new InvalidOperationException("Each line must use an enabled posting account for this company.");
            }
        }
    }
}
