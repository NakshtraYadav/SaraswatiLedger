namespace SaraswatiLedger.Application;

public sealed record JournalHistoryCursor(DateOnly PostingDate, Guid JournalId);

public sealed record JournalHistoryPage(
    IReadOnlyList<JournalHistoryCursor> Entries,
    JournalHistoryCursor? Next);

public interface IJournalHistoryQuery
{
    Task<JournalHistoryPage> ReadAsync(Guid companyId, int pageSize, JournalHistoryCursor? after = null,
        CancellationToken cancellationToken = default);
}
