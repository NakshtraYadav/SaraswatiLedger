namespace SaraswatiLedger.Domain;

public enum JournalSide
{
    Debit,
    Credit,
}

public sealed record JournalLine(Guid AccountId, JournalSide Side, long AmountInPaise);

public sealed class JournalEntry
{
    public JournalEntry(Guid companyId, DateOnly postingDate, IEnumerable<JournalLine> lines)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(lines);
        var postingLines = lines.ToArray();
        long debits = 0;
        long credits = 0;
        foreach (var line in postingLines)
        {
            if (line is null || line.AccountId == Guid.Empty || line.AmountInPaise <= 0)
            {
                throw new ArgumentException("Each line needs an account and a positive amount.", nameof(lines));
            }

            switch (line.Side)
            {
                case JournalSide.Debit:
                    debits = checked(debits + line.AmountInPaise);
                    break;
                case JournalSide.Credit:
                    credits = checked(credits + line.AmountInPaise);
                    break;
                default:
                    throw new ArgumentException("Each line must be a debit or credit.", nameof(lines));
            }
        }

        if (debits == 0 || debits != credits)
        {
            throw new ArgumentException("A journal entry must have equal, nonzero debits and credits.", nameof(lines));
        }

        CompanyId = companyId;
        PostingDate = postingDate;
        Lines = Array.AsReadOnly(postingLines);
        TotalInPaise = debits;
    }

    public Guid CompanyId { get; }
    public DateOnly PostingDate { get; }
    public IReadOnlyList<JournalLine> Lines { get; }
    public long TotalInPaise { get; }
}
