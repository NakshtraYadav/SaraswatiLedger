using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class AppDataPaths : IAppDataPaths
{
    public AppDataPaths(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SaraswatiLedger");
        DatabasePath = Path.Combine(RootDirectory, "data", "ledger.db");
        SettingsPath = Path.Combine(RootDirectory, "settings.json");
        LogDirectory = Path.Combine(RootDirectory, "logs");
    }

    public string RootDirectory { get; }

    public string DatabasePath { get; }

    public string SettingsPath { get; }

    public string LogDirectory { get; }
}
