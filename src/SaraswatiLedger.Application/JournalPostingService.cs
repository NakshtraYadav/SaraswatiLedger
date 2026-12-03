using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public interface IJournalPostingStore
{
    Task<IJournalPostingTransaction> BeginAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Holds a consistent write transaction through validation and commit. Disposing an
/// uncommitted transaction must roll back staged writes.
/// </summary>
public interface IJournalPostingTransaction : IAsyncDisposable
{
    Task<FinancialYear?> FindFinancialYearAsync(Guid companyId, DateOnly postingDate, CancellationToken cancellationToken);
    Task<IReadOnlyList<PostingAccount>> FindAccountsAsync(Guid companyId, IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken);
    Task InsertAsync(Guid journalId, JournalEntry entry, CancellationToken cancellationToken);
    Task CommitAsync(CancellationToken cancellationToken);
}

public sealed class JournalPostingService(IJournalPostingStore store)
{
    public async Task<Guid> PostAsync(JournalEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();
        await using var transaction = await store.BeginAsync(cancellationToken).ConfigureAwait(false);
        var year = await transaction.FindFinancialYearAsync(entry.CompanyId, entry.PostingDate, cancellationToken)
            .ConfigureAwait(false);
        if (year is null)
        {
            throw new InvalidOperationException("No financial year covers the posting date for this company.");
        }

        var ids = entry.Lines.Select(line => line.AccountId).Distinct().ToArray();
        var accounts = await transaction.FindAccountsAsync(entry.CompanyId, ids, cancellationToken).ConfigureAwait(false);
        JournalPosting.Validate(entry, year, accounts);

        var journalId = Guid.NewGuid();
        await transaction.InsertAsync(journalId, entry, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return journalId;
    }
}
