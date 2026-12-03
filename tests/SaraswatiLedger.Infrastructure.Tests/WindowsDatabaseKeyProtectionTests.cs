using System.Security.Cryptography;
using System.Runtime.Versioning;
using Xunit;

namespace SaraswatiLedger.Infrastructure.Tests;

public sealed class WindowsDatabaseKeyProtectionTests
{
    [WindowsFact]
    public void WindowsUserCanRecoverKeyAndTamperingIsRejected()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        VerifyProtection();
    }

    [SupportedOSPlatform("windows")]
    private static void VerifyProtection()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var protectedKey = WindowsDatabaseKeyProtection.Protect(key);
        Assert.False(key.AsSpan().SequenceEqual(protectedKey));
        Assert.Equal(key, WindowsDatabaseKeyProtection.Unprotect(protectedKey));
        protectedKey[^1] ^= 1;
        Assert.Throws<CryptographicException>(() => WindowsDatabaseKeyProtection.Unprotect(protectedKey));
    }

    [WindowsFact]
    public void KeyStorePreservesExistingKeyAndRefusesToRecoverMissingKey()
    {
        if (OperatingSystem.IsWindows())
        {
            VerifyStore();
        }
    }

    [SupportedOSPlatform("windows")]
    private static void VerifyStore()
    {
        var directory = Directory.CreateTempSubdirectory("ledger-key-");
        try
        {
            var path = Path.Combine(directory.FullName, "ledger.key");
            var store = new WindowsDatabaseKeyStore(path);
            Assert.Throws<FileNotFoundException>(() => store.Load());
            Assert.False(File.Exists(path));
            store.Create();
            var original = store.Load();
            Assert.Equal(32, original.Length);
            Assert.Throws<IOException>(store.Create);
            Assert.Equal(original, new WindowsDatabaseKeyStore(path).Load());
            Assert.Single(directory.GetFiles());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [WindowsFact]
    public async Task OpeningWorkspaceWithoutKeyLeavesFilesUnchanged()
    {
        if (OperatingSystem.IsWindows())
        {
            await VerifyMissingWorkspaceKeyAsync();
        }
    }

    [SupportedOSPlatform("windows")]
    private static async Task VerifyMissingWorkspaceKeyAsync()
    {
        var directory = Directory.CreateTempSubdirectory("ledger-workspace-key-");
        try
        {
            var databasePath = Path.Combine(directory.FullName, "ledger.db");
            var keyPath = Path.Combine(directory.FullName, "ledger.key");
            var original = RandomNumberGenerator.GetBytes(32);
            await File.WriteAllBytesAsync(databasePath, original);
            var workspace = new WindowsEncryptedDatabase(databasePath, new WindowsDatabaseKeyStore(keyPath));

            await Assert.ThrowsAsync<FileNotFoundException>(async () =>
            {
                await using var unexpected = await workspace.OpenAsync();
            });
            Assert.False(File.Exists(keyPath));
            Assert.Equal(original, await File.ReadAllBytesAsync(databasePath));
            Assert.Single(directory.GetFiles());

            await Assert.ThrowsAsync<IOException>(() => workspace.ProvisionAsync());
            Assert.False(File.Exists(keyPath));
            Assert.Equal(original, await File.ReadAllBytesAsync(databasePath));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class WindowsFactAttribute : FactAttribute
    {
        public WindowsFactAttribute()
        {
            if (!OperatingSystem.IsWindows())
            {
                Skip = "Windows DPAPI is required.";
            }
        }
    }
}
