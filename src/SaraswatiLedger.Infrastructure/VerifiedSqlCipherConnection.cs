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
        cancellationToken.ThrowIfCancellationRequested();
        await RejectPlaintextOrTruncatedFileAsync(path, cancellationToken).ConfigureAwait(false);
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

    private static async Task RejectPlaintextOrTruncatedFileAsync(string path, CancellationToken cancellationToken)
    {
        // This application requires SQLCipher's default encrypted header.
        await using var stream = File.OpenRead(path);
        var header = new byte[16];
        if (stream.Length < header.Length)
        {
            throw new InvalidDataException("The business database header is missing or incomplete.");
        }

        await stream.ReadExactlyAsync(header, cancellationToken).ConfigureAwait(false);
        if (header.AsSpan().SequenceEqual("SQLite format 3\0"u8))
        {
            throw new InvalidDataException("The business database has a plaintext SQLite header.");
        }
    }
}
