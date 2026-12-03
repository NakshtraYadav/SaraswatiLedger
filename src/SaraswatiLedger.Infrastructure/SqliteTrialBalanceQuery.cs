using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteTrialBalanceQuery(Func<CancellationToken, Task<SqliteConnection>> openConnection)
    : ITrialBalanceQuery
{
    public async Task<IReadOnlyList<TrialBalanceRow>> ReadAsync(Guid companyId, DateOnly throughDate,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<BalanceRow>(new CommandDefinition(
            """
            SELECT l.AccountId,
                   SUM(CASE WHEN l.Side = 0 THEN l.AmountInPaise ELSE 0 END) AS Debit,
                   SUM(CASE WHEN l.Side = 1 THEN l.AmountInPaise ELSE 0 END) AS Credit
            FROM Journals j
            JOIN JournalLines l ON l.CompanyId = j.CompanyId AND l.JournalId = j.Id
            WHERE j.CompanyId = @Company AND j.PostingDate <= @Through
            GROUP BY l.AccountId
            ORDER BY l.AccountId
            """,
            new
            {
                Company = SqliteJournalPostingStore.Key(companyId),
                Through = throughDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return Array.AsReadOnly(rows.Select(row => new TrialBalanceRow(
            Guid.Parse(row.AccountId), row.Debit, row.Credit)).ToArray());
    }

    private sealed class BalanceRow
    {
        public string AccountId { get; set; } = "";
        public long Debit { get; set; }
        public long Credit { get; set; }
    }
}
