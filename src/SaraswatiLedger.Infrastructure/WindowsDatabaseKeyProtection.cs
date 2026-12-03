using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace SaraswatiLedger.Infrastructure;

/// <summary>Protects a 256-bit database key for the current Windows user.</summary>
[SupportedOSPlatform("windows")]
public static class WindowsDatabaseKeyProtection
{
    private const int KeySize = 32;

    public static byte[] Protect(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeySize)
        {
            throw new ArgumentException("The database key must contain 32 bytes.", nameof(key));
        }

        return ProtectedData.Protect(key, optionalEntropy: null, DataProtectionScope.CurrentUser);
    }

    public static byte[] Unprotect(byte[] protectedKey)
    {
        ArgumentNullException.ThrowIfNull(protectedKey);
        var key = ProtectedData.Unprotect(protectedKey, optionalEntropy: null, DataProtectionScope.CurrentUser);
        if (key.Length != KeySize)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new CryptographicException("The protected value does not contain a database key.");
        }

        return key;
    }
}
