using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteCompanySetup(Func<CancellationToken, Task<SqliteConnection>> openConnection)
    : ICompanySetup, ICompanyDirectory
{
    public async Task<IReadOnlyList<CompanyListItem>> ReadAsync(CompanyListItem? after = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<CompanyRow>(new CommandDefinition(
            """
            SELECT Id, Name FROM Companies
            WHERE @AfterName IS NULL OR (Name, Id) > (@AfterName, @AfterId)
            ORDER BY Name, Id
            LIMIT 100
            """,
            new { AfterName = after?.Name, AfterId = after is null ? null : SqliteJournalPostingStore.Key(after.Id) },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return Array.AsReadOnly(rows.Select(row => new CompanyListItem(Guid.Parse(row.Id), row.Name)).ToArray());
    }

    public async Task<Company> CreateAsync(string name, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var company = new Company(Guid.NewGuid(), name, DateTimeOffset.UtcNow);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(company.Name.Length, 200, nameof(name));
        var year = new FinancialYear(company.Id, yearStart, yearEnd, isClosed: false);

        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        await using var transaction = connection.BeginTransaction(deferred: false);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO Companies (Id, Name, CreatedAtUtc) VALUES (@Id, @Name, @CreatedAtUtc);
            INSERT INTO FinancialYears (CompanyId, StartsOn, EndsOn, IsClosed)
            VALUES (@Id, @StartsOn, @EndsOn, 0);
            """,
            new
            {
                Id = SqliteJournalPostingStore.Key(company.Id),
                company.Name,
                CreatedAtUtc = company.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture),
                StartsOn = year.StartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EndsOn = year.EndsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return company;
    }

    private sealed record CompanyRow(string Id, string Name);
}
