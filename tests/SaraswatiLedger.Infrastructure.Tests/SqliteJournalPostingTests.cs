using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;
using Xunit;

namespace SaraswatiLedger.Infrastructure.Tests;

public sealed class SqliteJournalPostingTests
{
    [Fact]
    public async Task FinancialYearsAllowAdjacentDatesButRejectOverlap()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await connection.ExecuteAsync("CREATE TABLE Companies (Id TEXT PRIMARY KEY);");
        await connection.ExecuteAsync(JournalSqliteSchema.CreateTables);
        await connection.ExecuteAsync("""
            INSERT INTO Companies VALUES ('a'), ('b');
            INSERT INTO FinancialYears VALUES
                ('a', '2025-04-01', '2026-03-31', 1),
                ('a', '2026-04-01', '2027-03-31', 0),
                ('b', '2026-04-01', '2027-03-31', 0);
            """);
        await Assert.ThrowsAsync<SqliteException>(() => connection.ExecuteAsync(
            "INSERT INTO FinancialYears VALUES ('a', '2027-03-31', '2028-03-30', 0);"));
        await Assert.ThrowsAsync<SqliteException>(() => connection.ExecuteAsync(
            "UPDATE FinancialYears SET StartsOn = '2026-03-31' WHERE CompanyId = 'a' AND IsClosed = 0;"));
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM FinancialYears"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostsAllLinesOrRollsBack(bool rejectSecondLine)
    {
        var directory = Directory.CreateTempSubdirectory("ledger-journal-");
        try
        {
            var paths = new AppDataPaths(directory.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(paths.DatabasePath)!);
            var factory = new SqliteConnectionFactory(paths);
            await using var connection = factory.CreateConnection();
            await connection.OpenAsync();
            await connection.ExecuteAsync("CREATE TABLE Companies (Id TEXT PRIMARY KEY);");
            await connection.ExecuteAsync(JournalSqliteSchema.CreateTables);
            var company = Guid.NewGuid();
            var debit = Guid.NewGuid();
            var credit = Guid.NewGuid();
            await connection.ExecuteAsync(
                """
                INSERT INTO Companies VALUES (@Company);
                INSERT INTO FinancialYears VALUES (@Company, '2026-04-01', '2027-03-31', 0);
                INSERT INTO PostingAccounts VALUES (@Company, @Debit, 1), (@Company, @Credit, 1);
                """, new { Company = Key(company), Debit = Key(debit), Credit = Key(credit) });
            if (rejectSecondLine)
            {
                await connection.ExecuteAsync(
                    """
                    CREATE TRIGGER RejectSecondLine BEFORE INSERT ON JournalLines WHEN NEW.LineNumber = 2
                    BEGIN SELECT RAISE(ABORT, 'test write failure'); END;
                    """);
            }

            var service = new JournalPostingService(new SqliteJournalPostingStore(factory));
            var entry = new JournalEntry(company, new DateOnly(2026, 12, 3),
                [new(debit, JournalSide.Debit, 1250), new(credit, JournalSide.Credit, 1250)]);
            if (rejectSecondLine)
            {
                await Assert.ThrowsAsync<SqliteException>(() => service.PostAsync(entry));
            }
            else
            {
                var id = await service.PostAsync(entry);
                Assert.Equal(Key(id), await connection.ExecuteScalarAsync<string>("SELECT Id FROM Journals"));
            }

            Assert.Equal(rejectSecondLine ? 0 : 1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Journals"));
            Assert.Equal(rejectSecondLine ? 0 : 2, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM JournalLines"));
            if (!rejectSecondLine)
            {
                var second = await service.PostAsync(entry);
                var history = new SqliteJournalHistoryQuery(factory);
                var detail = await history.FindAsync(company, second);
                Assert.NotNull(detail);
                Assert.Equal(entry.PostingDate, detail.PostingDate);
                Assert.Equal(entry.Lines.ToArray(), detail.Lines.ToArray());
                Assert.Null(await history.FindAsync(Guid.NewGuid(), second));
                var firstPage = await history.ReadAsync(company, 1);
                Assert.NotNull(firstPage.Next);
                var secondPage = await history.ReadAsync(company, 1, firstPage.Next);
                Assert.Null(secondPage.Next);
                var ids = firstPage.Entries.Concat(secondPage.Entries).Select(item => item.JournalId).ToArray();
                Assert.Contains(second, ids);
                Assert.Equal(2, ids.Distinct().Count());
                Assert.Empty((await history.ReadAsync(Guid.NewGuid(), 1)).Entries);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }

    private static string Key(Guid value) => value.ToString("D").ToUpperInvariant();
}
