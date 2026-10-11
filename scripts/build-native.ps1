#Requires -Version 7.0
[CmdletBinding()]
param([string]$RuntimeIdentifier, [string]$Toolchain, [string]$Configuration = 'Release', [switch]$Test)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
if (!$RuntimeIdentifier) {
    $os = if ($IsWindows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }
    $arch = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    $RuntimeIdentifier = "$os-$arch"
}
$targets = @{
    'win-x64' = 'x86_64-pc-windows-msvc'; 'win-arm64' = 'aarch64-pc-windows-msvc'
    'linux-x64' = 'x86_64-unknown-linux-gnu'; 'linux-arm64' = 'aarch64-unknown-linux-gnu'
    'osx-x64' = 'x86_64-apple-darwin'; 'osx-arm64' = 'aarch64-apple-darwin'
}
if (!$targets.ContainsKey($RuntimeIdentifier)) { throw "Unsupported native RID: $RuntimeIdentifier" }
$target = $targets[$RuntimeIdentifier]
if ($Toolchain -like '*windows-gnu*') {
    if ($RuntimeIdentifier -ne 'win-x64') { throw 'The GNU Windows toolchain supports win-x64 in this script.' }
    $target = 'x86_64-pc-windows-gnu'
}
if ($IsWindows -and $target -like '*msvc' -and !(Get-Command link.exe -ErrorAction SilentlyContinue)) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (Test-Path $vswhere) {
        $vsPath = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        if ($vsPath) { & (Join-Path $vsPath 'Common7/Tools/Launch-VsDevShell.ps1') -Arch $(if ($RuntimeIdentifier -eq 'win-arm64') { 'arm64' } else { 'amd64' }) -HostArch amd64 -SkipAutomaticLocation }
    }
}
$extension = if ($RuntimeIdentifier.StartsWith('win-')) { '.dll' } elseif ($RuntimeIdentifier.StartsWith('osx-')) { '.dylib' } else { '.so' }
$prefix = if ($RuntimeIdentifier.StartsWith('win-')) { '' } else { 'lib' }
$destination = Join-Path $repoRoot "artifacts/native/$RuntimeIdentifier"
New-Item -ItemType Directory -Force $destination | Out-Null
foreach ($crate in 'rpf-native', 'rpf-window') {
    $arguments = @('build', '--locked', '--manifest-path', (Join-Path $repoRoot "native/$crate/Cargo.toml"), '--target', $target)
    if ($Configuration -eq 'Release') { $arguments += '--release' }
    if ($Toolchain) { $arguments = @("+$Toolchain") + $arguments }
    & cargo @arguments
    if ($LASTEXITCODE) { throw "Native $crate build for $RuntimeIdentifier failed: $LASTEXITCODE" }
    $profile = if ($Configuration -eq 'Release') { 'release' } else { 'debug' }
    $filename = $prefix + $crate.Replace('-', '_') + $extension
    $source = Join-Path $repoRoot "native/$crate/target/$target/$profile/$filename"
    if (!(Test-Path $source)) { throw "The real native output is missing: $source" }
    Copy-Item -LiteralPath $source -Destination (Join-Path $destination $filename)
}
if ($Test) {
    & dotnet run --project (Join-Path $repoRoot 'tests/RPF.Native.Tests/RPF.Native.Tests.csproj') -c $Configuration -- --coverage --coverage-output-format cobertura
    if ($LASTEXITCODE) { throw "Native integration tests failed: $LASTEXITCODE" }
}
Write-Output "Native $RuntimeIdentifier assets ready in $destination"
