using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public sealed record AccountLedgerPosition(DateOnly PostingDate, Guid JournalId, int LineNumber);
public sealed record AccountLedgerLine(AccountLedgerPosition Position, JournalSide Side, long AmountInPaise);

public interface IAccountLedgerQuery
{
    Task<IReadOnlyList<AccountLedgerLine>> ReadAsync(Guid companyId, Guid accountId, DateOnly throughDate,
        AccountLedgerPosition? after = null, CancellationToken cancellationToken = default);
}
