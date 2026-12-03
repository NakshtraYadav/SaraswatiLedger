using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public sealed record JournalHistoryCursor(DateOnly PostingDate, Guid JournalId);

public sealed record JournalHistoryPage(
    IReadOnlyList<JournalHistoryCursor> Entries,
    JournalHistoryCursor? Next);

public interface IJournalHistoryQuery
{
    Task<JournalEntry?> FindAsync(Guid companyId, Guid journalId, CancellationToken cancellationToken = default);

    Task<JournalHistoryPage> ReadAsync(Guid companyId, int pageSize, JournalHistoryCursor? after = null,
        CancellationToken cancellationToken = default);
}
