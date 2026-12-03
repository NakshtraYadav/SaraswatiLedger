namespace SaraswatiLedger.Application;

public interface IWorkspaceBackup
{
    Task BackupAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default);
}
