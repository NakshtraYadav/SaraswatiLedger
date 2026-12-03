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
            SELECT l.AccountId, a.Code, a.Name,
                   SUM(CASE WHEN l.Side = 0 THEN l.AmountInPaise ELSE 0 END) AS Debit,
                   SUM(CASE WHEN l.Side = 1 THEN l.AmountInPaise ELSE 0 END) AS Credit
            FROM Journals j
            JOIN JournalLines l ON l.CompanyId = j.CompanyId AND l.JournalId = j.Id
            LEFT JOIN AccountLabels a ON a.CompanyId = l.CompanyId AND a.AccountId = l.AccountId
            WHERE j.CompanyId = @Company AND j.PostingDate <= @Through
            GROUP BY l.AccountId, a.Code, a.Name
            ORDER BY a.Code IS NULL, a.Code COLLATE NOCASE, l.AccountId
            """,
            new
            {
                Company = SqliteJournalPostingStore.Key(companyId),
                Through = throughDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return Array.AsReadOnly(rows.Select(row => new TrialBalanceRow(
            Guid.Parse(row.AccountId), row.Debit, row.Credit, row.Code, row.Name)).ToArray());
    }

    private sealed class BalanceRow
    {
        public string AccountId { get; set; } = "";
        public string? Code { get; set; }
        public string? Name { get; set; }
        public long Debit { get; set; }
        public long Credit { get; set; }
    }
}
