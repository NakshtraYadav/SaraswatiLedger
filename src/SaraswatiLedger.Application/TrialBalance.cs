namespace SaraswatiLedger.Application;

public sealed record TrialBalanceRow(Guid AccountId, long DebitInPaise, long CreditInPaise);

public interface ITrialBalanceQuery
{
    Task<IReadOnlyList<TrialBalanceRow>> ReadAsync(Guid companyId, DateOnly throughDate,
        CancellationToken cancellationToken = default);
}
