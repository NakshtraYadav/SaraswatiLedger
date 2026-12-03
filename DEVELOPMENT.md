# Development guide

## Open a restored encrypted preview on Windows

After restoring a backup in the preview, copy its workspace ID. In PowerShell from the repository root, launch the preview with the restored ID:

```powershell
$env:SARASWATI_RESTORED_WORKSPACE = '<restored-workspace-id>'
try {
    dotnet run --project src/SaraswatiLedger.Desktop -c Release -p:UseExperimentalSqlCipher=true
}
finally {
    Remove-Item Env:SARASWATI_RESTORED_WORKSPACE
}
```

The restored workspace opens under the Windows account that restored it. Launching without the variable opens the default preview workspace.

## Prerequisites

- .NET 10 SDK
- A supported desktop OS for interactive Avalonia testing
- For Windows packaging only: Windows x64 and Inno Setup 6

No Node.js, browser runtime, web server, Docker installation, or client-side service is required.

## Common commands

```powershell
./scripts/Build.ps1
./scripts/Test.ps1
./scripts/Benchmark.ps1 -Quick
./scripts/Publish-Windows.ps1
./scripts/Package-Windows.ps1
```

`Publish-Windows.ps1` produces a self-contained x64 executable. It intentionally uses ReadyToRun, so it must be verified on Windows. The final package command fails fast if Inno Setup is missing or compilation fails.

## Acceptance checks for a Windows release

1. Run build and all tests in Release configuration.
2. Publish and start the self-contained executable on a clean Windows x64 test VM or PC.
3. Compile the Inno Setup installer; install, launch, uninstall, and confirm the Start-menu entry.
4. Confirm the app runs without a browser, localhost listener, Node.js runtime, or Windows service.
5. Record CPU, RAM, startup, installer size, and navigation measurements in `docs/PERFORMANCE.md`.
6. Do not enter real business data until the encryption gate in `SECURITY.md` is complete.

## Layer rules

- `Domain` has no infrastructure or UI dependencies.
- `Application` defines contracts and use-case-facing models.
- `Infrastructure` implements local storage and persistence details.
- `Desktop` is the composition root and contains AXAML views/view models only.
- `Modules` describes future features without eagerly loading their UI or data.

When a module needs a list, query by page and projection. Never bind an entire transaction history to an in-memory collection.
