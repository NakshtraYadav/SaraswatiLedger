using Microsoft.Data.Sqlite;
using SaraswatiLedger.Infrastructure;
using System.Security.Cryptography;
using System.Runtime.Versioning;

var directory = Directory.CreateTempSubdirectory("ledger-sqlcipher-probe-");
try
{
    var path = Path.Combine(directory.FullName, "probe.db");
    var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    await VerifiedSqlCipherConnection.CreateAsync(path, key);
    await using (var connection = await VerifiedSqlCipherConnection.OpenExistingAsync(path, key))
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Companies VALUES ('probe', 'Synthetic company', '2026-12-03T00:00:00Z');
            INSERT INTO FinancialYears VALUES ('probe', '2026-04-01', '2027-03-31', 0);
            """;
        await command.ExecuteNonQueryAsync();
    }

    await using (var opened = await VerifiedSqlCipherConnection.OpenExistingAsync(path, key))
    {
        await using var command = opened.CreateCommand();
        command.CommandText = "SELECT StartsOn FROM FinancialYears WHERE CompanyId = 'probe';";
        if (await command.ExecuteScalarAsync() is not string start || start != "2026-04-01")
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
        // An incorrect key must fail schema access.
    }

    try
    {
        await using var unkeyed = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false,
        }.ToString());
        await unkeyed.OpenAsync();
        await using var command = unkeyed.CreateCommand();
        command.CommandText = "SELECT StartsOn FROM FinancialYears;";
        await command.ExecuteScalarAsync();
        throw new InvalidOperationException("An unkeyed connection read the encrypted record.");
    }
    catch (SqliteException exception) when (exception.SqliteErrorCode == 26)
    {
        Console.WriteLine("SQLCipher round-trip passed. Incorrect and missing keys were rejected.");
    }

    if (OperatingSystem.IsWindows())
    {
        await VerifyWindowsWorkspaceAsync(directory.FullName);
    }
}
finally
{
    directory.Delete(recursive: true);
}

[SupportedOSPlatform("windows")]
static async Task VerifyWindowsWorkspaceAsync(string directoryPath)
{
    var databasePath = Path.Combine(directoryPath, "workspace", "ledger.db");
    var keyPath = Path.Combine(directoryPath, "workspace", "ledger.key");
    var workspace = new WindowsEncryptedDatabase(databasePath, new WindowsDatabaseKeyStore(keyPath));
    await workspace.ProvisionAsync();
    await using (var connection = await workspace.OpenAsync())
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE WorkspaceProbe (Id INTEGER PRIMARY KEY); INSERT INTO WorkspaceProbe VALUES (42);";
        await command.ExecuteNonQueryAsync();
    }

    var reopened = new WindowsEncryptedDatabase(databasePath, new WindowsDatabaseKeyStore(keyPath));
    await using var verified = await reopened.OpenAsync();
    await using var read = verified.CreateCommand();
    read.CommandText = "SELECT Id FROM WorkspaceProbe;";
    if (await read.ExecuteScalarAsync() is not long id || id != 42)
    {
        throw new InvalidDataException("Opening the workspace with its protected key did not return the expected record.");
    }

    Console.WriteLine("Windows protected-key workspace provisioning and reopening passed.");
}
