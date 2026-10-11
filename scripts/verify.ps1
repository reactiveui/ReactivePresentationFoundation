#Requires -Version 7.0
[CmdletBinding()]
param([string]$RustToolchain, [switch]$SkipNativeBuild, [switch]$SkipPack, [switch]$AllowPartialNativeAssets)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
Push-Location $repository
try {
    if (!$SkipNativeBuild) { & ./scripts/build-native.ps1 -Toolchain $RustToolchain }
    & dotnet build RPF.slnx -c Release --disable-build-servers
    if ($LASTEXITCODE) { throw 'Solution build failed.' }
    foreach ($name in 'RPF.Core.Tests', 'RPF.Native.Tests', 'RPF.Sdk.Tests', 'RPF.Rendering.Skia.Tests', 'RPF.Wpf.Skia.Tests', 'RPF.Platform.Rust.Tests') {
        & dotnet run --project "tests/$name/$name.csproj" -c Release --no-build -- --coverage --coverage-output-format cobertura --results-directory "artifacts/test-results/$name"
        if ($LASTEXITCODE) { throw "$name failed." }
    }
    if (!$SkipPack) { & ./scripts/pack-sdk.ps1 -AllowPartialNativeAssets:$AllowPartialNativeAssets }
    $previousPackages = $env:NUGET_PACKAGES
    try {
        $env:NUGET_PACKAGES = Join-Path $repository 'artifacts/verification-packages'
        & dotnet run --project samples/ReactiveFrame -c Release -- artifacts/reactive-frame.png
        if ($LASTEXITCODE) { throw 'Package-only SDK sample failed.' }
        & dotnet build samples/WpfSdkSwitch/WpfSdkSwitch.csproj -c Release --disable-build-servers
        if ($LASTEXITCODE) { throw 'Package-only WPF SDK sample build failed.' }
        & ./scripts/test-wpf-smoke.ps1
    } finally { $env:NUGET_PACKAGES = $previousPackages }
} finally { Pop-Location }
