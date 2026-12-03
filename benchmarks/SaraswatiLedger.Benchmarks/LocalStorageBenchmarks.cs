using BenchmarkDotNet.Attributes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SaraswatiLedger.Application;
using SaraswatiLedger.Infrastructure;

namespace SaraswatiLedger.Benchmarks;

[MemoryDiagnoser]
public class LocalStorageBenchmarks
{
    private string temporaryDirectory = string.Empty;
    private DapperDashboardQuery query = null!;

    [GlobalSetup]
    public async Task SetUpAsync()
    {
        temporaryDirectory = Path.Combine(Path.GetTempPath(), "SaraswatiLedger.Benchmarks", Guid.NewGuid().ToString("N"));
        IAppDataPaths paths = new AppDataPaths(temporaryDirectory);
        var connections = new SqliteConnectionFactory(paths);
        var factory = new BenchmarkDbContextFactory(connections);
        await new SqliteDatabaseInitializer(factory, paths, NullLogger<SqliteDatabaseInitializer>.Instance).InitializeAsync();
        query = new DapperDashboardQuery(connections, paths);
    }

    [GlobalCleanup]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(temporaryDirectory) && Directory.Exists(temporaryDirectory))
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Benchmark(Description = "Read empty local dashboard snapshot")]
    public Task<DashboardSnapshot> ReadEmptyDashboardAsync() => query.GetSnapshotAsync();

    private sealed class BenchmarkDbContextFactory(SqliteConnectionFactory connections) : IDbContextFactory<SaraswatiLedgerDbContext>
    {
        public SaraswatiLedgerDbContext CreateDbContext() => new(
            new DbContextOptionsBuilder<SaraswatiLedgerDbContext>()
                .UseSqlite(connections.ConnectionString)
                .Options);

        public Task<SaraswatiLedgerDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}
