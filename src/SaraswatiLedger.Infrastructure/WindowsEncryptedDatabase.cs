using System.Runtime.Versioning;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

/// <summary>Opens a provisioned business database using its current-user protected key.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsEncryptedDatabase(string databasePath, WindowsDatabaseKeyStore keyStore) : IWorkspaceBackup
{
    private readonly string path = Path.GetFullPath(databasePath);

    public Task ProvisionAsync(CancellationToken cancellationToken = default) =>
        CreateWorkspaceAsync(
            (key, token) => VerifiedSqlCipherConnection.CreateAsync(path, key, token), cancellationToken);

    public async Task RestoreAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(backupKey);
        EnsureDestinationIsNew();
        await VerifiedSqlCipherConnection.VerifyIntegrityAsync(backupPath, backupKey, cancellationToken)
            .ConfigureAwait(false);
        await CreateWorkspaceAsync((key, token) =>
            VerifiedSqlCipherConnection.ExportBackupAsync(backupPath, backupKey, path, key, token), cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task BackupAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = keyStore.Load();
        try
        {
            await VerifiedSqlCipherConnection.ExportBackupAsync(path, Convert.ToHexString(key), backupPath,
                backupKey, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private async Task CreateWorkspaceAsync(Func<string, CancellationToken, Task> create,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureDestinationIsNew();
        var key = LoadOrCreateKey();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await create(Convert.ToHexString(key), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private void EnsureDestinationIsNew()
    {
        if (File.Exists(path))
        {
            throw new IOException("A database already exists at this location.");
        }
    }

    private byte[] LoadOrCreateKey()
    {
        try
        {
            return keyStore.Load();
        }
        catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            keyStore.Create();
            return keyStore.Load();
        }
    }

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = keyStore.Load();
        try
        {
            return await VerifiedSqlCipherConnection.OpenExistingAsync(
                path, Convert.ToHexString(key), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }
}
