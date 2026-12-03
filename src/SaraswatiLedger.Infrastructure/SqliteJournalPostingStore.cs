using System.Globalization;
using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteJournalPostingStore(Func<CancellationToken, Task<SqliteConnection>> openConnection) : IJournalPostingStore
{
    public SqliteJournalPostingStore(SqliteConnectionFactory connections)
        : this(_ => Task.FromResult(connections.CreateConnection()))
    {
    }

    public async Task<IJournalPostingTransaction> BeginAsync(CancellationToken cancellationToken)
    {
        var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        try
        {
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return new PostingTransaction(connection, connection.BeginTransaction(deferred: false));
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class PostingTransaction(SqliteConnection connection, SqliteTransaction transaction)
        : IJournalPostingTransaction
    {
        public async Task<FinancialYear?> FindFinancialYearAsync(Guid companyId, DateOnly postingDate,
            CancellationToken cancellationToken)
        {
            var year = await connection.QuerySingleOrDefaultAsync<YearRow>(Command(
                """
                SELECT StartsOn, EndsOn, IsClosed FROM FinancialYears
                WHERE CompanyId = @Company AND @PostingDate BETWEEN StartsOn AND EndsOn
                """, new { Company = Key(companyId), PostingDate = DateKey(postingDate) }, cancellationToken))
                .ConfigureAwait(false);
            return year is null ? null : new FinancialYear(companyId,
                DateOnly.ParseExact(year.StartsOn, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                DateOnly.ParseExact(year.EndsOn, "yyyy-MM-dd", CultureInfo.InvariantCulture), year.IsClosed);
        }

        public async Task<IReadOnlyList<PostingAccount>> FindAccountsAsync(Guid companyId,
            IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken)
        {
            var accounts = new List<PostingAccount>(accountIds.Count);
            foreach (var batch in accountIds.Select(Key).Chunk(500))
            {
                var rows = await connection.QueryAsync<AccountRow>(Command(
                    "SELECT Id, IsPostingEnabled FROM PostingAccounts WHERE CompanyId = @Company AND Id IN @Ids",
                    new { Company = Key(companyId), Ids = batch }, cancellationToken)).ConfigureAwait(false);
                accounts.AddRange(rows.Select(row => new PostingAccount(Guid.Parse(row.Id), companyId, row.IsPostingEnabled)));
            }

            return accounts;
        }

        public async Task InsertAsync(Guid journalId, JournalEntry entry, CancellationToken cancellationToken)
        {
            var id = Key(journalId);
            var company = Key(entry.CompanyId);
            await connection.ExecuteAsync(Command(
                "INSERT INTO Journals (Id, CompanyId, PostingDate) VALUES (@Id, @Company, @PostingDate)",
                new { Id = id, Company = company, PostingDate = DateKey(entry.PostingDate) }, cancellationToken))
                .ConfigureAwait(false);
            await connection.ExecuteAsync(Command(
                """
                INSERT INTO JournalLines (JournalId, CompanyId, LineNumber, AccountId, Side, AmountInPaise)
                VALUES (@Id, @Company, @LineNumber, @Account, @Side, @AmountInPaise)
                """, entry.Lines.Select((line, index) => new
                {
                    Id = id, Company = company, LineNumber = index + 1, Account = Key(line.AccountId),
                    Side = (int)line.Side, line.AmountInPaise,
                }), cancellationToken)).ConfigureAwait(false);
        }

        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public async ValueTask DisposeAsync()
        {
            try
            {
                await transaction.DisposeAsync().ConfigureAwait(false);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }

        private CommandDefinition Command(string sql, object parameters, CancellationToken cancellationToken) =>
            new(sql, parameters, transaction, cancellationToken: cancellationToken);
    }

    internal static string Key(Guid value) => value.ToString("D").ToUpperInvariant();

    private static string DateKey(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private sealed class YearRow
    {
        public string StartsOn { get; set; } = "";
        public string EndsOn { get; set; } = "";
        public bool IsClosed { get; set; }
    }

    private sealed class AccountRow
    {
        public string Id { get; set; } = "";
        public bool IsPostingEnabled { get; set; }
    }
}
