[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

Push-Location $root
try {
    dotnet restore SaraswatiLedger.sln
    dotnet build SaraswatiLedger.sln --configuration $Configuration --no-restore
}
finally {
    Pop-Location
}
