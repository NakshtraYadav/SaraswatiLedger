using Microsoft.Data.Sqlite;
using Xunit;

namespace SaraswatiLedger.Infrastructure.Tests;

public sealed class SqlCipherGuardTests
{
    [Fact]
    public async Task RefusesPlaintextDatabaseWithStockProvider()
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

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using var unexpected = await VerifiedSqlCipherConnection.OpenExistingAsync(path, Guid.NewGuid().ToString());
            });
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
