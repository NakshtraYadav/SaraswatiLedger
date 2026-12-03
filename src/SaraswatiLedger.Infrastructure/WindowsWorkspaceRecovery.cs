using System.Runtime.Versioning;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

[SupportedOSPlatform("windows")]
public sealed class WindowsWorkspaceRecovery(string rootDirectory) : IWorkspaceRecovery
{
    public async Task<string> RestoreAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(rootDirectory, "restored-previews", Guid.NewGuid().ToString("N"));
        var workspace = new WindowsEncryptedDatabase(Path.Combine(directory, "ledger.db"),
            new WindowsDatabaseKeyStore(Path.Combine(directory, "ledger.key")));
        await workspace.RestoreAsync(backupPath, backupKey, cancellationToken).ConfigureAwait(false);
        return directory;
    }
}
