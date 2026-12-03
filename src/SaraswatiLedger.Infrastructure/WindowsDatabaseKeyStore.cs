using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace SaraswatiLedger.Infrastructure;

[SupportedOSPlatform("windows")]
public sealed class WindowsDatabaseKeyStore(string keyFilePath)
{
    private readonly string path = Path.GetFullPath(keyFilePath);

    public byte[] Load() => WindowsDatabaseKeyProtection.Unprotect(File.ReadAllBytes(path));

    /// <summary>Creates the key for a new database. An existing key is never replaced.</summary>
    public void Create()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        var key = RandomNumberGenerator.GetBytes(32);
        try
        {
            var protectedKey = WindowsDatabaseKeyProtection.Protect(key);
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(protectedKey);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            File.Delete(temporaryPath);
        }
    }
}
