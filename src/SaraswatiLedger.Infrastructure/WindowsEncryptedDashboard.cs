using System.Runtime.Versioning;
using Dapper;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

[SupportedOSPlatform("windows")]
public sealed class WindowsEncryptedDashboard(string path, WindowsEncryptedDatabase database, bool allowProvisioning = true)
    : IDatabaseInitializer, IDashboardQuery
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (allowProvisioning && !File.Exists(path))
        {
            await database.ProvisionAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM Companies;", cancellationToken: cancellationToken)).ConfigureAwait(false);
        return new DashboardSnapshot(true, count, path,
            "Experimental encrypted workspace. Use synthetic data while Windows acceptance testing is pending.",
            DateTimeOffset.UtcNow);
    }
}
