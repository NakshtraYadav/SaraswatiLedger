[CmdletBinding()]
param(
    [switch]$Quick
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$arguments = @('--configuration', 'Release', '--', '--filter', '*')
if ($Quick) { $arguments += '--job'; $arguments += 'short' }

Push-Location $root
try {
    dotnet run --project benchmarks/SaraswatiLedger.Benchmarks @arguments
}
finally {
    Pop-Location
}
