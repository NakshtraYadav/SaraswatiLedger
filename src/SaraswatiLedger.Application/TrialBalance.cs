namespace SaraswatiLedger.Application;

public sealed record TrialBalanceRow(Guid AccountId, long DebitInPaise, long CreditInPaise,
    string? AccountCode = null, string? AccountName = null)
{
    public long NetDebitInPaise => Math.Max(0, DebitInPaise - CreditInPaise);
    public long NetCreditInPaise => Math.Max(0, CreditInPaise - DebitInPaise);
}

public interface ITrialBalanceQuery
{
    Task<IReadOnlyList<TrialBalanceRow>> ReadAsync(Guid companyId, DateOnly throughDate,
        CancellationToken cancellationToken = default);
}
