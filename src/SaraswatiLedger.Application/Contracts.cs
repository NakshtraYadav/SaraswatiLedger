namespace SaraswatiLedger.Application;

public interface IApplicationSettingsStore
{
    Task<ApplicationSettings> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

public interface IDashboardQuery
{
    Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}

public interface IAppDataPaths
{
    string RootDirectory { get; }

    string DatabasePath { get; }

    string SettingsPath { get; }

    string LogDirectory { get; }
}

public sealed record DashboardSnapshot(
    bool IsDatabaseAvailable,
    int CompanyCount,
    string DataFilePath,
    string SecurityNotice,
    DateTimeOffset ReadAtUtc);
