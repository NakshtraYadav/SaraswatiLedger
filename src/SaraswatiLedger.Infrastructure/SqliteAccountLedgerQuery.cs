using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteAccountLedgerQuery(Func<CancellationToken, Task<SqliteConnection>> openConnection)
    : IAccountLedgerQuery
{
    public async Task<IReadOnlyList<AccountLedgerLine>> ReadAsync(Guid companyId, Guid accountId, DateOnly throughDate,
        AccountLedgerPosition? after = null, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(accountId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<LedgerRow>(new CommandDefinition(
            """
            SELECT j.PostingDate, l.JournalId, l.LineNumber, l.Side, l.AmountInPaise
            FROM Journals j
            JOIN JournalLines l ON l.CompanyId = j.CompanyId AND l.JournalId = j.Id
            WHERE j.CompanyId = @Company AND l.AccountId = @Account AND j.PostingDate <= @Through
                AND (@BeforeDate IS NULL OR
                    (j.PostingDate, j.Id, l.LineNumber) < (@BeforeDate, @BeforeId, @BeforeLine))
            ORDER BY j.PostingDate DESC, j.Id DESC, l.LineNumber DESC
            LIMIT 100
            """,
            new
            {
                Company = SqliteJournalPostingStore.Key(companyId),
                Account = SqliteJournalPostingStore.Key(accountId),
                Through = DateKey(throughDate),
                BeforeDate = after is null ? null : DateKey(after.PostingDate),
                BeforeId = after is null ? null : SqliteJournalPostingStore.Key(after.JournalId),
                BeforeLine = after?.LineNumber,
            }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return Array.AsReadOnly(rows.Select(row => new AccountLedgerLine(new AccountLedgerPosition(
            DateOnly.ParseExact(row.PostingDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Guid.Parse(row.JournalId), row.LineNumber), (JournalSide)row.Side, row.AmountInPaise)).ToArray());
    }

    private static string DateKey(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private sealed class LedgerRow
    {
        public string PostingDate { get; set; } = "";
        public string JournalId { get; set; } = "";
        public int LineNumber { get; set; }
        public int Side { get; set; }
        public long AmountInPaise { get; set; }
    }
}
