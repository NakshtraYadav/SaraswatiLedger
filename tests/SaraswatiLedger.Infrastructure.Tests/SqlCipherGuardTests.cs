using Microsoft.Data.Sqlite;
using Xunit;

namespace SaraswatiLedger.Infrastructure.Tests;

public sealed class SqlCipherGuardTests
{
    [Fact]
    public async Task LoadsTheConfiguredNativeProvider()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA cipher_version;";
        var version = await command.ExecuteScalarAsync();
#if EXPERIMENTAL_SQLCIPHER
        Assert.False(string.IsNullOrWhiteSpace(Assert.IsType<string>(version)));
#else
        Assert.Null(version);
#endif
    }

    [Fact]
    public async Task RefusesPlaintextDatabaseWithoutChangingIt()
    {
        var directory = Directory.CreateTempSubdirectory("ledger-cipher-");
        try
        {
            var path = Path.Combine(directory.FullName, "plaintext.db");
            await using (var plain = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Pooling = false,
            }.ToString()))
            {
                await plain.OpenAsync();
                await using var command = plain.CreateCommand();
                command.CommandText = "CREATE TABLE SyntheticData (Id INTEGER PRIMARY KEY);";
                await command.ExecuteNonQueryAsync();
            }

            var original = await File.ReadAllBytesAsync(path);
            await Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                await using var unexpected = await VerifiedSqlCipherConnection.OpenExistingAsync(path, Guid.NewGuid().ToString());
            });
            Assert.Equal(original, await File.ReadAllBytesAsync(path));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task RefusesEmptyDatabaseWithoutInitializingIt()
    {
        var directory = Directory.CreateTempSubdirectory("ledger-cipher-");
        try
        {
            var path = Path.Combine(directory.FullName, "empty.db");
            await File.WriteAllBytesAsync(path, []);
            await Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                await using var unexpected = await VerifiedSqlCipherConnection.OpenExistingAsync(path, Guid.NewGuid().ToString());
            });
            Assert.Equal(0L, new FileInfo(path).Length);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
