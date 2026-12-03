using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteJournalHistoryQuery(Func<CancellationToken, Task<SqliteConnection>> openConnection)
    : IJournalHistoryQuery
{
    public SqliteJournalHistoryQuery(SqliteConnectionFactory connections)
        : this(_ => Task.FromResult(connections.CreateConnection()))
    {
    }

    public async Task<JournalEntry?> FindAsync(Guid companyId, Guid journalId, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(journalId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var lines = (await connection.QueryAsync<DetailRow>(new CommandDefinition(
            """
            SELECT j.PostingDate, l.AccountId, l.Side, l.AmountInPaise
            FROM Journals j
            LEFT JOIN JournalLines l ON l.CompanyId = j.CompanyId AND l.JournalId = j.Id
            WHERE j.CompanyId = @Company AND j.Id = @Journal
            ORDER BY l.LineNumber
            """,
            new { Company = SqliteJournalPostingStore.Key(companyId), Journal = SqliteJournalPostingStore.Key(journalId) },
            cancellationToken: cancellationToken)).ConfigureAwait(false)).AsList();
        if (lines.Count == 0)
        {
            return null;
        }

        var date = DateOnly.ParseExact(lines[0].PostingDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new JournalEntry(companyId, date, lines.Where(line => line.AccountId is not null)
            .Select(line => new JournalLine(Guid.Parse(line.AccountId!), (JournalSide)line.Side, line.AmountInPaise)));
    }

    public async Task<JournalHistoryPage> ReadAsync(Guid companyId, int pageSize, JournalHistoryCursor? after = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, 200);
        cancellationToken.ThrowIfCancellationRequested();

        const string select = "SELECT PostingDate, Id FROM Journals WHERE CompanyId = @Company";
        const string cursor = " AND (PostingDate, Id) < (@BeforeDate, @BeforeId)";
        const string order = " ORDER BY PostingDate DESC, Id DESC LIMIT @Limit";
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<HistoryRow>(new CommandDefinition(
            after is null ? select + order : select + cursor + order,
            new
            {
                Company = SqliteJournalPostingStore.Key(companyId),
                BeforeDate = after?.PostingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                BeforeId = after is null ? null : SqliteJournalPostingStore.Key(after.JournalId),
                Limit = pageSize + 1,
            }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        var entries = rows.Take(pageSize).Select(row => new JournalHistoryCursor(
            DateOnly.ParseExact(row.PostingDate, "yyyy-MM-dd", CultureInfo.InvariantCulture), Guid.Parse(row.Id))).ToArray();
        return new JournalHistoryPage(Array.AsReadOnly(entries), rows.Count() > pageSize ? entries[^1] : null);
    }

    private sealed record HistoryRow(string PostingDate, string Id);

    private sealed class DetailRow
    {
        public string PostingDate { get; set; } = "";
        public string? AccountId { get; set; }
        public long Side { get; set; }
        public long AmountInPaise { get; set; }
    }
}
