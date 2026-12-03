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
