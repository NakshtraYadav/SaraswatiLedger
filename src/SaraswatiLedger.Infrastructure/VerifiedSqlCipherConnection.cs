using Microsoft.Data.Sqlite;

namespace SaraswatiLedger.Infrastructure;

public static class VerifiedSqlCipherConnection
{
    /// <summary>Opens an existing keyed database and verifies provider support and schema access.</summary>
    public static async Task<SqliteConnection> OpenExistingAsync(string path, string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Password = key,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false,
            ForeignKeys = true,
        }.ToString());

        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA cipher_version;";
            if (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not string version ||
                string.IsNullOrWhiteSpace(version))
            {
                throw new InvalidOperationException("SQLCipher support is required to open the business database.");
            }

            command.CommandText = "SELECT count(*) FROM sqlite_master;";
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
