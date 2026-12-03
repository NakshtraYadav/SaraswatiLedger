using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SaraswatiLedger.Application;
using SaraswatiLedger.Infrastructure;
using Xunit;

namespace SaraswatiLedger.Infrastructure.Tests;

public sealed class LocalStorageTests
{
    [Fact]
    public async Task SettingsStoreRoundTripsBalancedPreferences()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            IAppDataPaths paths = new AppDataPaths(temporaryDirectory);
            var store = new JsonFileApplicationSettingsStore(paths);
            var expected = new ApplicationSettings(PerformanceMode.Eco, true, false);

            await store.SaveAsync(expected);

            Assert.Equal(expected, await store.LoadAsync());
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task InitializerCreatesLocalDatabaseAndDapperReadsIt()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            IAppDataPaths paths = new AppDataPaths(temporaryDirectory);
            var connections = new SqliteConnectionFactory(paths);
            var initializer = new SqliteDatabaseInitializer(
                new TestDbContextFactory(connections),
                paths,
                NullLogger<SqliteDatabaseInitializer>.Instance);

            await initializer.InitializeAsync();
            var snapshot = await new DapperDashboardQuery(connections, paths).GetSnapshotAsync();

            Assert.True(snapshot.IsDatabaseAvailable);
            Assert.Equal(0, snapshot.CompanyCount);
            Assert.Contains("encryption is not enabled", snapshot.SecurityNotice, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "SaraswatiLedger.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class TestDbContextFactory(SqliteConnectionFactory connections) : IDbContextFactory<SaraswatiLedgerDbContext>
    {
        public SaraswatiLedgerDbContext CreateDbContext() => new(
            new DbContextOptionsBuilder<SaraswatiLedgerDbContext>()
                .UseSqlite(connections.ConnectionString)
                .Options);

        public Task<SaraswatiLedgerDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}
