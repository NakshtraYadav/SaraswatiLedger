using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class SqliteConnectionFactory(IAppDataPaths paths)
{
    public string ConnectionString { get; } = new SqliteConnectionStringBuilder
    {
        DataSource = paths.DatabasePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared,
        Pooling = true,
        ForeignKeys = true,
    }.ToString();

    public SqliteConnection CreateConnection() => new(ConnectionString);
}
