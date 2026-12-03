[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

Push-Location $root
try {
    dotnet test SaraswatiLedger.sln --configuration $Configuration --no-build --logger 'console;verbosity=normal'
}
finally {
    Pop-Location
}
