namespace SaraswatiLedger.Application;

public interface IWorkspaceBackup
{
    Task BackupAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default);
}

public interface IWorkspaceRecovery
{
    Task<string> RestoreAsync(string backupPath, string backupKey, CancellationToken cancellationToken = default);
}
