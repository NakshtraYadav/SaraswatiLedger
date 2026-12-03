using System.Runtime.Versioning;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace SaraswatiLedger.Infrastructure;

/// <summary>Opens a provisioned business database using its current-user protected key.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsEncryptedDatabase(string databasePath, WindowsDatabaseKeyStore keyStore)
{
    private readonly string path = Path.GetFullPath(databasePath);

    public async Task ProvisionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(path))
        {
            throw new IOException("A database already exists at this location.");
        }

        var key = LoadOrCreateKey();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await VerifiedSqlCipherConnection.CreateAsync(path, Convert.ToHexString(key), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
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
