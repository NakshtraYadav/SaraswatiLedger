using Dapper;
using Microsoft.Data.Sqlite;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteAccountSetup(Func<CancellationToken, Task<SqliteConnection>> openConnection)
{
    public async Task<Guid> CreateAsync(Guid companyId, string code, string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        code = code.Trim();
        name = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(code.Length, 32, nameof(code));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, 200, nameof(name));
        cancellationToken.ThrowIfCancellationRequested();

        var id = Guid.NewGuid();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        await using var transaction = connection.BeginTransaction(deferred: false);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO PostingAccounts (CompanyId, Id, IsPostingEnabled) VALUES (@Company, @Id, 1);
            INSERT INTO AccountLabels (CompanyId, AccountId, Code, Name) VALUES (@Company, @Id, @Code, @Name);
            """,
            new { Company = SqliteJournalPostingStore.Key(companyId), Id = SqliteJournalPostingStore.Key(id), Code = code, Name = name },
            transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }
}
