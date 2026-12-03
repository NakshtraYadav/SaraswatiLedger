using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteDatabaseInitializer(
    IDbContextFactory<SaraswatiLedgerDbContext> contextFactory,
    IAppDataPaths paths,
    ILogger<SqliteDatabaseInitializer> logger) : IDatabaseInitializer
{
    private static readonly Action<ILogger, string, Exception?> LogDatabaseInitialized = LoggerMessage.Define<string>(
        LogLevel.Information,
        new EventId(1, nameof(LogDatabaseInitialized)),
        "Local SQLite storage initialized at {DatabasePath}");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(paths.DatabasePath)!);
        Directory.CreateDirectory(paths.LogDirectory);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await context.Database.EnsureCreatedAsync(cancellationToken);
        await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys=ON;", cancellationToken);

        LogDatabaseInitialized(logger, paths.DatabasePath, null);
    }
}
