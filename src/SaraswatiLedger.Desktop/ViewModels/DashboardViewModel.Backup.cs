using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SaraswatiLedger.Desktop.ViewModels;

public sealed partial class DashboardViewModel
{
    [ObservableProperty] private string backupPath = "";
    [ObservableProperty] private string backupPassword = "";
    [ObservableProperty] private string backupConfirmation = "";
    [ObservableProperty] private string backupStatus = "";
    [ObservableProperty] private string restorePath = "";
    [ObservableProperty] private string restorePassword = "";
    [ObservableProperty] private string restoreStatus = "";

    public bool CanExportBackup => workspaceBackup is not null;

    [RelayCommand]
    private async Task RestoreBackupAsync()
    {
        if (workspaceRecovery is null)
        {
            return;
        }

        var source = RestorePath?.Trim();
        var password = RestorePassword;
        if (string.IsNullOrWhiteSpace(source) || !Path.IsPathFullyQualified(source) ||
            string.IsNullOrWhiteSpace(password) || password.Contains('\0'))
        {
            RestoreStatus = "Enter the full backup file path and its password.";
            return;
        }

        RestorePassword = "";
        RestoreStatus = "Verifying and restoring to a separate workspace…";
        try
        {
            var restored = await Task.Run(() => workspaceRecovery.RestoreAsync(source, password));
            RestoreStatus = $"Restored workspace ID {Path.GetFileName(restored)}. Set SARASWATI_RESTORED_WORKSPACE to this ID before launching the preview.";
        }
        catch (Exception)
        {
            RestoreStatus = "Could not restore the backup. Check the file and password and try again.";
        }
    }

    [RelayCommand]
    private async Task ExportBackupAsync()
    {
        if (workspaceBackup is null)
        {
            return;
        }

        var destination = BackupPath?.Trim();
        if (string.IsNullOrWhiteSpace(destination) || !Path.IsPathFullyQualified(destination))
        {
            BackupStatus = "Enter the full path for a new backup file.";
            return;
        }

        var password = BackupPassword;
        if (string.IsNullOrWhiteSpace(password) || password.Length < 16 || password.Contains('\0') ||
            !string.Equals(password, BackupConfirmation, StringComparison.Ordinal))
        {
            BackupStatus = "Enter matching backup passwords of at least 16 characters.";
            return;
        }

        BackupPassword = "";
        BackupConfirmation = "";
        BackupStatus = "Creating and verifying the encrypted backup…";
        try
        {
            await Task.Run(() => workspaceBackup.BackupAsync(destination, password));
            BackupStatus = "Backup verified and saved. Keep its password somewhere safe.";
        }
        catch (Exception)
        {
            BackupStatus = "Could not export the backup. Choose a new file in a writable folder and try again.";
        }
    }
}
