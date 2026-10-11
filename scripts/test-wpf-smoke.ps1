#Requires -Version 7.0
[CmdletBinding()]
param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$probe = Join-Path $PSScriptRoot 'WpfSmokeProbe.cs'
$appOutput = Join-Path $repository "artifacts/smoke-app/$Configuration/"
$previousApp = $env:RPF_SMOKE_APP
$previousOutput = $env:RPF_SMOKE_OUTPUT
Push-Location $repository
try {
    & dotnet build samples/WpfSdkSwitch/WpfSdkSwitch.csproj -c $Configuration "-p:RPFTestProbeSource=$probe" "-p:OutputPath=$appOutput" --disable-build-servers
    if ($LASTEXITCODE) { throw 'Building the unmodified WPF fixture with the test probe failed.' }
    $env:RPF_SMOKE_APP = Join-Path $appOutput 'WpfSdkSwitch.dll'
    $env:RPF_SMOKE_OUTPUT = Join-Path $repository 'artifacts/test-results/RPF.App.Smoke.Tests'
    & dotnet run --project tests/RPF.App.Smoke.Tests -c $Configuration -- --coverage --coverage-output-format cobertura --results-directory artifacts/test-results/RPF.App.Smoke.Tests
    if ($LASTEXITCODE) { throw 'The packaged WPF application smoke test failed.' }
} finally {
    $env:RPF_SMOKE_APP = $previousApp
    $env:RPF_SMOKE_OUTPUT = $previousOutput
    Pop-Location
}
