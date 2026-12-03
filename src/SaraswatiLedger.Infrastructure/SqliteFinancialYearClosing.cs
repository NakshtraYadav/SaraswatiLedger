using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteFinancialYearClosing(Func<CancellationToken, Task<SqliteConnection>> openConnection)
    : IFinancialYearClosing
{
    public async Task OpenAsync(Guid companyId, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var year = new FinancialYear(companyId, yearStart, yearEnd, isClosed: false);
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO FinancialYears (CompanyId, StartsOn, EndsOn, IsClosed)
            VALUES (@Company, @StartsOn, @EndsOn, 0)
            """,
            new
            {
                Company = SqliteJournalPostingStore.Key(year.CompanyId),
                StartsOn = year.StartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EndsOn = year.EndsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            }, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<bool> CloseAsync(Guid companyId, DateOnly yearStart, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(companyId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await openConnection(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE FinancialYears SET IsClosed = 1
            WHERE CompanyId = @Company AND StartsOn = @StartsOn AND IsClosed = 0
            """,
            new
            {
                Company = SqliteJournalPostingStore.Key(companyId),
                StartsOn = yearStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            }, cancellationToken: cancellationToken)).ConfigureAwait(false) == 1;
    }
}
