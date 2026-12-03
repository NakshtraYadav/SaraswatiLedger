using Dapper;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class DapperDashboardQuery(SqliteConnectionFactory connections, IAppDataPaths paths) : IDashboardQuery
{
    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = connections.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var companyCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                "SELECT COUNT(*) FROM Companies;",
                cancellationToken: cancellationToken));

        return new DashboardSnapshot(
            IsDatabaseAvailable: File.Exists(paths.DatabasePath),
            CompanyCount: companyCount,
            DataFilePath: paths.DatabasePath,
            SecurityNotice: "Development database: SQLite encryption is not enabled. Do not enter real business data until the planned SQLCipher-compatible provider is verified.",
            ReadAtUtc: DateTimeOffset.UtcNow);
    }
}
