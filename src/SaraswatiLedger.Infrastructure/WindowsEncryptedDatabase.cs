using System.Runtime.Versioning;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace SaraswatiLedger.Infrastructure;

/// <summary>Opens a provisioned business database using its current-user protected key.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsEncryptedDatabase(string databasePath, WindowsDatabaseKeyStore keyStore)
{
    private readonly string path = Path.GetFullPath(databasePath);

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
