using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaraswatiLedger.Application;
using SaraswatiLedger.Desktop.ViewModels;
using SaraswatiLedger.Desktop.Views;
using SaraswatiLedger.Infrastructure;
using Serilog;
using System.Globalization;

namespace SaraswatiLedger.Desktop;

public partial class App : Avalonia.Application
{
    private ServiceProvider? serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        var paths = new AppDataPaths();
        Directory.CreateDirectory(paths.LogDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(paths.LogDirectory, "saraswati-ledger-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                fileSizeLimitBytes: 5_000_000,
                rollOnFileSizeLimit: true,
                shared: false,
                formatProvider: CultureInfo.InvariantCulture)
            .CreateLogger();

        services.AddLogging(builder => builder.AddSerilog(dispose: false));
        services.AddSingleton<IAppDataPaths>(paths);
        services.AddSingleton<IApplicationSettingsStore, JsonFileApplicationSettingsStore>();
        ConfigureStorage(services, paths);
        services.AddSingleton<DashboardViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddSingleton<Func<SettingsViewModel>>(provider => () => provider.GetRequiredService<SettingsViewModel>());
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainWindow>();

        serviceProvider = services.BuildServiceProvider(validateScopes: true);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = serviceProvider.GetRequiredService<MainWindow>();
            desktop.Exit += OnDesktopExit;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureStorage(IServiceCollection services, AppDataPaths paths)
    {
#if EXPERIMENTAL_SQLCIPHER
        if (OperatingSystem.IsWindows())
        {
            var restoredId = Environment.GetEnvironmentVariable("SARASWATI_RESTORED_WORKSPACE");
            var directory = Path.Combine(paths.RootDirectory, "encrypted-preview");
            if (!string.IsNullOrEmpty(restoredId))
            {
                if (!Guid.TryParseExact(restoredId, "N", out var id))
                {
                    throw new InvalidOperationException("SARASWATI_RESTORED_WORKSPACE must be a restored workspace ID.");
                }

                directory = Path.Combine(paths.RootDirectory, "restored-previews", id.ToString("N"));
            }
            var path = Path.Combine(directory, "ledger.db");
            var keyStore = new WindowsDatabaseKeyStore(Path.Combine(directory, "ledger.key"));
            var database = new WindowsEncryptedDatabase(path, keyStore);
            services.AddSingleton<IWorkspaceBackup>(database);
            services.AddSingleton<IWorkspaceRecovery>(new WindowsWorkspaceRecovery(paths.RootDirectory));
            var dashboard = new WindowsEncryptedDashboard(path, database, allowProvisioning: string.IsNullOrEmpty(restoredId));
            var companies = new SqliteCompanySetup(database.OpenAsync);
            services.AddSingleton<ICompanySetup>(companies);
            services.AddSingleton<ICompanyDirectory>(companies);
            services.AddSingleton<IChartOfAccounts>(new SqliteAccountSetup(database.OpenAsync));
            services.AddSingleton(new JournalPostingService(new SqliteJournalPostingStore(database.OpenAsync)));
            services.AddSingleton<IJournalHistoryQuery>(new SqliteJournalHistoryQuery(database.OpenAsync));
            services.AddSingleton<ITrialBalanceQuery>(new SqliteTrialBalanceQuery(database.OpenAsync));
            services.AddSingleton<IAccountLedgerQuery>(new SqliteAccountLedgerQuery(database.OpenAsync));
            var years = new SqliteFinancialYearClosing(database.OpenAsync);
            services.AddSingleton<IFinancialYearDirectory>(years);
            services.AddSingleton<IFinancialYearClosing>(years);
            services.AddSingleton<IDatabaseInitializer>(dashboard);
            services.AddSingleton<IDashboardQuery>(dashboard);
            return;
        }
#endif
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddDbContextFactory<SaraswatiLedgerDbContext>((provider, options) =>
            options.UseSqlite(provider.GetRequiredService<SqliteConnectionFactory>().ConnectionString));
        services.AddSingleton<IDatabaseInitializer, SqliteDatabaseInitializer>();
        services.AddSingleton<IDashboardQuery, DapperDashboardQuery>();
    }

    private void OnDesktopExit(object? sender, ControlledApplicationLifetimeExitEventArgs eventArgs)
    {
        serviceProvider?.Dispose();
    }
}
