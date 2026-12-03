[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "artifacts/publish/$Runtime"

Push-Location $root
try {
    dotnet publish src/SaraswatiLedger.Desktop/SaraswatiLedger.Desktop.csproj `
        --configuration $Configuration `
        --runtime $Runtime `
        --self-contained true `
        --output $output `
        -p:PublishSingleFile=true `
        -p:PublishReadyToRun=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=None

    # Native packages can carry symbol files beside the single-file executable. They are not
    # required to run the release application and would inflate the installer unnecessarily.
    Get-ChildItem -Path $output -Filter '*.pdb' -File | Remove-Item -Force
}
finally {
    Pop-Location
}
