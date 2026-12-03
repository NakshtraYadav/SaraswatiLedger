using Microsoft.Data.Sqlite;

namespace SaraswatiLedger.Infrastructure;

public static class VerifiedSqlCipherConnection
{
    public static async Task ExportBackupAsync(string sourcePath, string sourceKey, string destinationPath,
        string backupKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(backupKey);
        cancellationToken.ThrowIfCancellationRequested();
        destinationPath = Path.GetFullPath(destinationPath);
        var temporaryPath = $"{destinationPath}.{Guid.NewGuid():N}.tmp";
        using (new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        try
        {
            await using (var source = await OpenExistingAsync(sourcePath, sourceKey, cancellationToken).ConfigureAwait(false))
            {
                await using var command = source.CreateCommand();
                command.CommandText = "ATTACH DATABASE $path AS backup KEY $key;";
                command.Parameters.AddWithValue("$path", temporaryPath);
                command.Parameters.AddWithValue("$key", backupKey);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                command.Parameters.Clear();
                command.CommandText = "SELECT sqlcipher_export('backup');";
                await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                command.CommandText = "PRAGMA backup.user_version = 2; DETACH DATABASE backup;";
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await VerifyIntegrityAsync(temporaryPath, backupKey, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, destinationPath, overwrite: false);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    public static async Task VerifyIntegrityAsync(string path, string key, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenExistingAsync(path, key, cancellationToken).ConfigureAwait(false);
        await using var transaction = connection.BeginTransaction(deferred: true);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA cipher_integrity_check;";
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidDataException("The business database failed its encrypted page integrity check.");
            }
        }

        command.CommandText = "PRAGMA integrity_check;";
        await using var structure = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await structure.ReadAsync(cancellationToken).ConfigureAwait(false) ||
            !string.Equals(structure.GetString(0), "ok", StringComparison.Ordinal) ||
            await structure.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidDataException("The business database failed its SQLite structure integrity check.");
        }
    }

    public static async Task CreateAsync(string path, string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();
        path = Path.GetFullPath(path);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        using (new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        try
        {
            await using (var connection = CreateConnection(temporaryPath, key))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                await RequireCipherAsync(connection, cancellationToken).ConfigureAwait(false);
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE Companies (
                        Id TEXT NOT NULL PRIMARY KEY,
                        Name TEXT NOT NULL CHECK (length(trim(Name)) BETWEEN 1 AND 200),
                        CreatedAtUtc TEXT NOT NULL
                    );
                    CREATE INDEX IX_Companies_Name ON Companies(Name);
                    """ + "\n" + JournalSqliteSchema.CreateTables + "\nPRAGMA user_version = 2;";
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (await OpenExistingAsync(temporaryPath, key, cancellationToken).ConfigureAwait(false))
            {
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path, overwrite: false);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>Opens an existing keyed database and verifies provider support and schema access.</summary>
    public static async Task<SqliteConnection> OpenExistingAsync(string path, string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();
        await RejectPlaintextOrTruncatedFileAsync(path, cancellationToken).ConfigureAwait(false);
        var connection = CreateConnection(path, key);

        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await RequireCipherAsync(connection, cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT count(*) FROM sqlite_master;";
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            await EnsureCurrentSchemaAsync(connection, cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task EnsureCurrentSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        var version = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (version is 2L)
        {
            return;
        }

        if (version is not 1L)
        {
            throw new InvalidDataException("This business database schema version is unsupported.");
        }

        await using var migration = connection.BeginTransaction(deferred: false);
        command.Transaction = migration;
        command.CommandText = JournalSqliteSchema.CreateTables + "\nPRAGMA user_version = 2;";
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        await migration.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static SqliteConnection CreateConnection(string path, string key) =>
        new(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Password = key,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false,
            ForeignKeys = true,
        }.ToString());

    private static async Task RequireCipherAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA cipher_version;";
        if (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not string version ||
            string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidOperationException("SQLCipher support is required to open the business database.");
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
