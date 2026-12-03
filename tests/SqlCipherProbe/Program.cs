using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;
using SaraswatiLedger.Domain;
using SaraswatiLedger.Infrastructure;
using System.Security.Cryptography;
using System.Runtime.Versioning;

var directory = Directory.CreateTempSubdirectory("ledger-sqlcipher-probe-");
try
{
    var path = Path.Combine(directory.FullName, "probe.db");
    var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    await VerifiedSqlCipherConnection.CreateAsync(path, key);
    var setup = new SqliteCompanySetup(token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var company = (await setup.CreateAsync("Synthetic company", new DateOnly(2026, 4, 1),
        new DateOnly(2027, 3, 31))).Id;
    var duplicateName = await setup.CreateAsync("Synthetic company", new DateOnly(2026, 4, 1),
        new DateOnly(2027, 3, 31));
    var companies = await setup.ReadAsync();
    if (companies.Count != 2 || !companies.Any(item => item.Id == company) ||
        !companies.Any(item => item.Id == duplicateName.Id) ||
        !(await setup.ReadAsync(companies[0])).SequenceEqual(companies.Skip(1)))
    {
        throw new InvalidDataException("The encrypted company directory did not page correctly across identical names.");
    }
    await using (var oldWorkspace = await VerifiedSqlCipherConnection.OpenExistingAsync(path, key))
    {
        await using var downgrade = oldWorkspace.CreateCommand();
        downgrade.CommandText = "DROP TABLE AccountLabels; PRAGMA user_version = 1;";
        await downgrade.ExecuteNonQueryAsync();
    }
    var accounts = new SqliteAccountSetup(token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var debit = await accounts.CreateAsync(company, "1000", "Cash");
    var credit = await accounts.CreateAsync(company, "3000", "Owner capital");
    var chart = await accounts.ReadAsync(company);
    var remainder = await accounts.ReadAsync(company, "1000");
    if (chart.Count != 2 || chart[0] != new ChartAccount(debit, "1000", "Cash", true) ||
        remainder.Count != 1 || remainder[0].Id != credit || (await accounts.ReadAsync(Guid.NewGuid())).Count != 0)
    {
        throw new InvalidDataException("The encrypted chart did not return the expected company accounts.");
    }

    var posting = new JournalPostingService(new SqliteJournalPostingStore(
        token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token)));
    var entry = new JournalEntry(company, new DateOnly(2026, 12, 3),
        [new(debit, JournalSide.Debit, 1250), new(credit, JournalSide.Credit, 1250)]);
    var journal = await posting.PostAsync(entry);
    var closing = new SqliteFinancialYearClosing(
        token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var yearStart = new DateOnly(2026, 4, 1);
    if (await closing.CloseAsync(Guid.NewGuid(), yearStart) ||
        !await closing.CloseAsync(company, yearStart) || await closing.CloseAsync(company, yearStart))
    {
        throw new InvalidDataException("Financial year closing did not update exactly the requested open year.");
    }

    try
    {
        await posting.PostAsync(entry);
        throw new InvalidDataException("A posting succeeded after the financial year was closed.");
    }
    catch (InvalidOperationException exception) when (exception.Message.Contains("open financial year", StringComparison.Ordinal))
    {
        // History below must still contain the original posting.
    }
    var history = new SqliteJournalHistoryQuery(
        token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var trialBalance = new SqliteTrialBalanceQuery(
        token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var postingDate = new DateOnly(2026, 12, 3);
    var balances = await trialBalance.ReadAsync(company, postingDate);
    if (balances.Count != 2 || balances[0] != new TrialBalanceRow(debit, 1250, 0, "1000", "Cash") ||
        balances[1] != new TrialBalanceRow(credit, 0, 1250, "3000", "Owner capital") ||
        balances.Sum(row => row.NetDebitInPaise) != 1250 ||
        balances.Sum(row => row.NetCreditInPaise) != 1250 ||
        (await trialBalance.ReadAsync(company, postingDate.AddDays(-1))).Count != 0 ||
        (await trialBalance.ReadAsync(Guid.NewGuid(), postingDate)).Count != 0)
    {
        throw new InvalidDataException("The encrypted trial balance returned unexpected account totals.");
    }
    var page = await history.ReadAsync(company, 10);
    var detail = await history.FindAsync(company, journal);
    if (page.Entries.Count != 1 || page.Entries[0].JournalId != journal ||
        detail is null || detail.TotalInPaise != 1250 || detail.Lines.Count != 2)
    {
        throw new InvalidDataException("Encrypted history did not return the posted journal and its lines.");
    }

    await using (var opened = await VerifiedSqlCipherConnection.OpenExistingAsync(path, key))
    {
        await using var command = opened.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM JournalLines WHERE JournalId = @Journal;";
        command.Parameters.AddWithValue("@Journal", SqliteJournalPostingStore.Key(journal));
        if (await command.ExecuteScalarAsync() is not long count || count != 2)
        {
            throw new InvalidDataException("The keyed database did not return the expected record.");
        }
    }

    var nextStart = new DateOnly(2027, 4, 1);
    await closing.OpenAsync(company, nextStart, nextStart.AddYears(1).AddDays(-1));
    var years = await closing.ReadAsync(company);
    var olderYears = await closing.ReadAsync(company, nextStart);
    var otherYears = await closing.ReadAsync(duplicateName.Id);
    if (years.Count != 2 || years[0].StartsOn != nextStart || years[0].IsClosed ||
        olderYears.Count != 1 || olderYears[0].StartsOn != yearStart || !olderYears[0].IsClosed ||
        otherYears.Count != 1 || otherYears[0].IsClosed)
    {
        throw new InvalidDataException("The financial year directory returned unexpected dates or close states.");
    }
    var nextJournal = await posting.PostAsync(new JournalEntry(company, nextStart, entry.Lines));
    var afterRollover = await history.ReadAsync(company, 10);
    var ledger = new SqliteAccountLedgerQuery(token => VerifiedSqlCipherConnection.OpenExistingAsync(path, key, token));
    var debitLines = await ledger.ReadAsync(company, debit, nextStart);
    if (debitLines.Count != 2 || debitLines[0].Position.JournalId != nextJournal ||
        debitLines.Any(line => line.Side != JournalSide.Debit || line.AmountInPaise != 1250) ||
        !(await ledger.ReadAsync(company, debit, nextStart, debitLines[0].Position)).SequenceEqual(debitLines.Skip(1)) ||
        (await ledger.ReadAsync(duplicateName.Id, debit, nextStart)).Count != 0)
    {
        throw new InvalidDataException("The encrypted account ledger returned unexpected journal lines.");
    }
    if (afterRollover.Entries.Count != 2 || afterRollover.Entries[0].JournalId != nextJournal ||
        afterRollover.Entries[1].JournalId != journal)
    {
        throw new InvalidDataException("Financial year rollover did not preserve the journal history.");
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
        command.CommandText = "SELECT AmountInPaise FROM JournalLines;";
        await command.ExecuteScalarAsync();
        throw new InvalidOperationException("An unkeyed connection read the encrypted record.");
    }
    catch (SqliteException exception) when (exception.SqliteErrorCode == 26)
    {
        Console.WriteLine("SQLCipher round-trip passed. Incorrect and missing keys were rejected.");
    }

    var backupPath = Path.Combine(directory.FullName, "backup.db");
    var backupKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    await VerifiedSqlCipherConnection.ExportBackupAsync(path, key, backupPath, backupKey);
    var backupHistory = new SqliteJournalHistoryQuery(
        token => VerifiedSqlCipherConnection.OpenExistingAsync(backupPath, backupKey, token));
    var backedUp = await backupHistory.ReadAsync(company, 10);
    if (!backedUp.Entries.SequenceEqual(afterRollover.Entries))
    {
        throw new InvalidDataException("The encrypted backup did not preserve journal history.");
    }

    await VerifiedSqlCipherConnection.VerifyIntegrityAsync(path, key);
    var damagedPath = Path.Combine(directory.FullName, "damaged.db");
    var damaged = await File.ReadAllBytesAsync(path);
    damaged[^64] ^= 1;
    await File.WriteAllBytesAsync(damagedPath, damaged);
    try
    {
        await VerifiedSqlCipherConnection.VerifyIntegrityAsync(damagedPath, key);
        throw new InvalidOperationException("A damaged database passed integrity verification.");
    }
    catch (InvalidDataException)
    {
        Console.WriteLine("SQLCipher integrity check rejected an altered encrypted page.");
    }

    if (OperatingSystem.IsWindows())
    {
        await VerifyWindowsWorkspaceAsync(directory.FullName);
        var restoreDirectory = Path.Combine(directory.FullName, "restore");
        var restored = new WindowsEncryptedDatabase(Path.Combine(restoreDirectory, "ledger.db"),
            new WindowsDatabaseKeyStore(Path.Combine(restoreDirectory, "ledger.key")));
        await restored.RestoreAsync(backupPath, backupKey);
        var restoredHistory = new SqliteJournalHistoryQuery(restored.OpenAsync);
        if (!(await restoredHistory.ReadAsync(company, 10)).Entries.SequenceEqual(backedUp.Entries))
        {
            throw new InvalidDataException("The restored Windows workspace did not preserve journal history.");
        }

        Console.WriteLine("Encrypted backup restored to a new Windows protected-key workspace.");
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
