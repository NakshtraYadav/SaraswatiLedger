# Saraswati Ledger

Saraswati Ledger is a Windows-first, offline-first desktop foundation for a lightweight Indian business accounting and ERP application. It is a genuine .NET/Avalonia desktop program: there is no browser UI, embedded web runtime, local web server, Electron, or Tauri process.

## v0.0.1 status

This repository contains a working foundation rather than accounting features:

- Avalonia AXAML/MVVM desktop shell with on-demand navigation.
- Dashboard that initializes and reads a local SQLite database.
- Settings that persist the Balanced/Eco/Performance resource preference locally.
- Clean Architecture project boundaries and a small, declarative module catalog.
- EF Core limited to schema ownership; Dapper used for the dashboard read path.
- Rolling local file logs and SQLite WAL configuration.
- Unit and local-storage integration tests, benchmark harness, Windows publish scripts, Inno Setup definition, and Windows CI workflow.

The local database is **not encrypted in v0.0.1**. Do not use it for real business data. SQLCipher-compatible encryption, key handling, recovery, and security verification are mandatory before that milestone.

## Product constraints

| Topic | Decision |
| --- | --- |
| Primary target | Windows x64 desktop executable |
| Later target | macOS using the shared Avalonia codebase |
| Runtime | .NET 10 LTS, self-contained Windows deployment |
| Storage | Offline SQLite, local by default |
| Resource default | Balanced mode; no background service or continuous polling |
| Minimum design target | 2-core / 4 GB RAM / HDD-capable office PC |
| Core targets (to measure) | 80–150 MB idle RAM, 0–1% idle CPU, 1–3 second SSD startup, under 100 ms cached navigation |

These are performance budgets, not achieved claims. See [docs/PERFORMANCE.md](docs/PERFORMANCE.md) for measurement rules and the current evidence.

## Repository layout

```text
src/
  SaraswatiLedger.Domain/          Business entities and invariants
  SaraswatiLedger.Application/     Use-case contracts and settings models
  SaraswatiLedger.Infrastructure/  SQLite, EF schema setup, Dapper reads, local settings
  SaraswatiLedger.Modules/         Lightweight module descriptors
  SaraswatiLedger.Desktop/         Avalonia AXAML shell and view models
tests/                             Unit and local-storage integration tests
benchmarks/                        BenchmarkDotNet performance checks
installer/windows/                 Inno Setup installer definition
scripts/                           Repeatable build, test, publish, and package commands
```

## Develop

Install the .NET 10 SDK, then run from the repository root:

```powershell
dotnet restore SaraswatiLedger.sln
dotnet build SaraswatiLedger.sln --configuration Release
dotnet test SaraswatiLedger.sln --configuration Release
dotnet run --project src/SaraswatiLedger.Desktop
```

On Windows PowerShell, the same work is available through `./scripts/Build.ps1` and `./scripts/Test.ps1`.

The application stores development data below the current user's local application-data directory in `SaraswatiLedger`. Delete only that directory when intentionally resetting development data. Logs rotate daily and are bounded to seven files of 5 MB each.

## Windows release process

For updates from source, use **Windows updates** in the desktop window. It opens successful GitHub Actions builds from pushes to `main`. Sign in to GitHub, open the newest successful run, download the **SaraswatiLedger-Windows-Installer** artifact, extract it, close the app, and run the setup EXE. The installer uses the same application ID for in-place installation. GitHub Actions wraps artifact downloads in a ZIP. Local settings and database files live outside the installation directory.

On a Windows x64 build machine with .NET 10 SDK and Inno Setup 6:

```powershell
./scripts/Package-Windows.ps1
```

This publishes a self-contained, single-file `win-x64` executable with ReadyToRun enabled, then asks Inno Setup to compile `installer/windows/SaraswatiLedger.iss`. The expected installer output path is `artifacts/installers/SaraswatiLedger-Setup-0.0.1-win-x64.exe`.

The script and installer definition are committed, but no installer binary is committed or claimed as built until this command succeeds on Windows. See [DEVELOPMENT.md](DEVELOPMENT.md) for validation and signing requirements.

## Architecture choices

- **Lazy UI loading:** settings and planned pages are created only after navigation; the shell does not construct future ERP modules at startup.
- **One local process:** no auto-start, Windows service, local server, or continuous synchronization is included.
- **SQLite:** WAL plus foreign keys are enabled when the database opens. Tables are not bulk-loaded into the UI.
- **Dapper + selective EF Core:** EF owns the initial schema and eventual migrations; simple read models use parameterized Dapper commands.
- **No hidden telemetry:** diagnostics remain local; the preference only controls local diagnostic detail.

## Further reading

- [ROADMAP.md](ROADMAP.md)
- [CHANGELOG.md](CHANGELOG.md)
- [DEVELOPMENT.md](DEVELOPMENT.md)
- [docs/PERFORMANCE.md](docs/PERFORMANCE.md)
- [SECURITY.md](SECURITY.md)
