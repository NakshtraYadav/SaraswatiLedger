using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteAccountSetup(Func<CancellationToken, Task<SqliteConnection>> openConnection) : IChartOfAccounts
{
    public async Task<IReadOnlyList<ChartAccount>> ReadAsync(Guid companyId, string? afterCode = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<AccountRow>(new CommandDefinition(
            """
            SELECT a.AccountId, a.Code, a.Name, p.IsPostingEnabled
            FROM AccountLabels a
            JOIN PostingAccounts p ON p.CompanyId = a.CompanyId AND p.Id = a.AccountId
            WHERE a.CompanyId = @Company AND a.Code > @After
            ORDER BY a.Code
            LIMIT 100
            """,
            new { Company = SqliteJournalPostingStore.Key(companyId), After = afterCode ?? "" },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return Array.AsReadOnly(rows.Select(row => new ChartAccount(Guid.Parse(row.AccountId), row.Code, row.Name,
            row.IsPostingEnabled)).ToArray());
    }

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

    private sealed class AccountRow
    {
        public string AccountId { get; set; } = "";
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsPostingEnabled { get; set; }
    }
}
