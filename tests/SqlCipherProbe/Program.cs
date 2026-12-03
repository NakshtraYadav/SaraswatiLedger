using Microsoft.Data.Sqlite;
using SaraswatiLedger.Infrastructure;
using System.Security.Cryptography;

var directory = Directory.CreateTempSubdirectory("ledger-sqlcipher-probe-");
try
{
    var path = Path.Combine(directory.FullName, "probe.db");
    var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    await using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = path, Password = key, Pooling = false,
    }.ToString()))
    {
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Probe (Id INTEGER PRIMARY KEY); INSERT INTO Probe VALUES (42);";
        await command.ExecuteNonQueryAsync();
    }

    await using (var opened = await VerifiedSqlCipherConnection.OpenExistingAsync(path, key))
    {
        await using var command = opened.CreateCommand();
        command.CommandText = "SELECT Id FROM Probe;";
        if (await command.ExecuteScalarAsync() is not long id || id != 42)
        {
            throw new InvalidDataException("The keyed database did not return the expected record.");
        }
    }

    try
    {
        await using var unexpected = await VerifiedSqlCipherConnection.OpenExistingAsync(path, "incorrect");
        throw new InvalidOperationException("The provider accepted an incorrect key.");
    }
    catch (SqliteException exception) when (exception.SqliteErrorCode == 26)
    {
        Console.WriteLine("SQLCipher round-trip passed and the wrong key was rejected.");
    }
}
finally
{
    directory.Delete(recursive: true);
}
