#Requires -Version 7.0
[CmdletBinding()]
param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$probe = Join-Path $PSScriptRoot 'WpfSmokeProbe.cs'
$previousApp = $env:RPF_SMOKE_APP
Push-Location $repository
try {
    & dotnet build samples/WpfSdkSwitch/WpfSdkSwitch.csproj -c $Configuration "-p:RPFTestProbeSource=$probe" --disable-build-servers
    if ($LASTEXITCODE) { throw 'Building the unmodified WPF fixture with the test probe failed.' }
    $env:RPF_SMOKE_APP = Join-Path $repository "samples/WpfSdkSwitch/bin/$Configuration/net10.0-windows/WpfSdkSwitch.dll"
    & dotnet run --project tests/RPF.App.Smoke.Tests -c $Configuration -- --coverage --coverage-output-format cobertura --results-directory artifacts/test-results/RPF.App.Smoke.Tests
    if ($LASTEXITCODE) { throw 'The packaged WPF application smoke test failed.' }
} finally {
    $env:RPF_SMOKE_APP = $previousApp
    Pop-Location
}
