using System.Text.Json;
using SaraswatiLedger.Application;

namespace SaraswatiLedger.Infrastructure;

public sealed class JsonFileApplicationSettingsStore(IAppDataPaths paths) : IApplicationSettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public async Task<ApplicationSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(paths.SettingsPath))
        {
            return ApplicationSettings.Default;
        }

        await using var stream = new FileStream(paths.SettingsPath, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<ApplicationSettings>(stream, SerializerOptions, cancellationToken)
            ?? ApplicationSettings.Default;
    }

    public async Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(paths.SettingsPath)!);

        var temporaryPath = $"{paths.SettingsPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, paths.SettingsPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
