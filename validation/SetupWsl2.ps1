#Requires -Version 7.2
# Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
# Licensed under the MIT license; see LICENSE in the repository root.
<#
.SYNOPSIS
Creates or imports an isolated Fedora 45 KDE RPF testing distribution.
.EXAMPLE
pwsh -File validation/SetupWsl2.ps1 -BundlePath D:\RpfImages\fedora45-kde.tar
.EXAMPLE
pwsh -File validation/SetupWsl2.ps1 -Action Import -BundlePath D:\RpfImages\fedora45-kde.tar -ManifestSha256 $trustedManifestSha256
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('Create', 'Import', 'Verify')][string]$Action = 'Create',
    [ValidatePattern('^RPF-[A-Za-z0-9][A-Za-z0-9_.-]{0,50}$')][string]$DistroName = 'RPF-Fedora45-Dev',
    [string]$InstallLocation,
    [string]$ImagePath,
    [string]$BundlePath,
    [string]$ManifestPath,
    [ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ManifestSha256
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'Run this script in PowerShell 7 on Windows.' }
$setupRoot = $PSScriptRoot
$profilePath = Join-Path $setupRoot 'wsl2/profile.json'
$setupProfile = Get-Content -LiteralPath $profilePath -Raw | ConvertFrom-Json
$profileHash = (Get-FileHash -LiteralPath $profilePath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($setupProfile.schemaVersion -ne 1 -or $setupProfile.architecture -ne 'x86_64' -or $setupProfile.fedora.version -ne '45') {
    throw 'Unsupported Fedora setup profile.'
}
if ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64') {
    throw 'This reference profile requires an x64 Windows host.'
}

function Assert-OrdinaryPath([string]$Path) {
    for ($cursor = [IO.Path]::GetFullPath($Path); $cursor; $cursor = [IO.Path]::GetDirectoryName($cursor)) {
        if (Test-Path -LiteralPath $cursor) {
            if ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Refusing a linked path: $cursor"
            }
        }
    }
}

function Invoke-Wsl([string[]]$WslArguments) {
    & wsl.exe @WslArguments
    if ($LASTEXITCODE -ne 0) { throw "wsl.exe failed (exit $LASTEXITCODE): $($WslArguments -join ' ')" }
}

function Get-Distros {
    @(Invoke-Wsl -WslArguments @('--list', '--quiet') | ForEach-Object { $_.Replace([string][char]0, '').Trim() } | Where-Object { $_ })
}

function Read-LinuxText([string]$Path) {
    (Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'rpf', '--exec', 'cat', '--', $Path)) -join "`n"
}

function Verify-Distribution {
    $defaultUser = ((Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--exec', 'id', '-un')) -join '').Trim()
    if ($defaultUser -ne 'rpf') { throw "Expected default user rpf, found $defaultUser" }
    Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'rpf', '--exec', 'bash', '/opt/rpf/setup/VerifyWsl2.sh',
        '--profile', '/opt/rpf/setup/wsl2/profile.json', '--output', '/home/rpf/rpf-setup/verification.json',
        '--session-runner', '/opt/rpf/setup/RunLinuxSession.sh') | Out-Host
    $verification = Read-LinuxText '/home/rpf/rpf-setup/verification.json' | ConvertFrom-Json
    if (-not $verification.passed -or $verification.profileSha256 -ne $profileHash) {
        throw 'The imported distribution does not pass the bundled profile verification.'
    }
    return $verification
}

function Assert-NewOutput([string]$Path) {
    Assert-OrdinaryPath $Path
    if (Test-Path -LiteralPath $Path) { throw "Output already exists; it will not be overwritten: $Path" }
}

if (-not (Get-Command wsl.exe -ErrorAction SilentlyContinue)) {
    throw 'Install current WSL first: wsl --install --no-distribution. Restart Windows if requested, then rerun.'
}
if (-not $InstallLocation) { $InstallLocation = Join-Path $env:LOCALAPPDATA "RPF/WSL/$DistroName" }
$InstallLocation = [IO.Path]::GetFullPath($InstallLocation)
Assert-OrdinaryPath $InstallLocation
$repoRoot = [IO.Path]::GetFullPath((Split-Path $setupRoot -Parent)).TrimEnd('\', '/')
if ($InstallLocation.StartsWith($repoRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or $InstallLocation -eq $repoRoot) {
    throw 'Keep WSL disks outside the repository checkout.'
}
if ($BundlePath) {
    $BundlePath = [IO.Path]::GetFullPath($BundlePath)
    Assert-OrdinaryPath $BundlePath
    if (-not $ManifestPath) { $ManifestPath = "$BundlePath.manifest.json" }
}
if ($ManifestPath) { $ManifestPath = [IO.Path]::GetFullPath($ManifestPath); Assert-OrdinaryPath $ManifestPath }
if ($ManifestPath -and -not $BundlePath) { throw 'ManifestPath requires BundlePath.' }
if ($BundlePath) {
    if ($BundlePath.Equals($ManifestPath, [StringComparison]::OrdinalIgnoreCase)) { throw 'Bundle and manifest must be different files.' }
    foreach ($outputPath in @($BundlePath, $ManifestPath)) {
        if ($outputPath -eq $InstallLocation -or $outputPath.StartsWith($InstallLocation + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Bundle and manifest must be outside the distribution installation directory.'
        }
    }
}
if ($Action -ne 'Import' -and $ManifestSha256) { throw 'ManifestSha256 is only valid with Import.' }
if ($Action -ne 'Create' -and $ImagePath) { throw 'ImagePath is only valid with Create.' }
if ($Action -eq 'Verify' -and $BundlePath) { throw 'Verify does not accept a bundle.' }

$bundleManifest = $null
if ($Action -eq 'Import') {
    if (-not $BundlePath -or -not (Test-Path -LiteralPath $BundlePath -PathType Leaf) -or
        -not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) { throw 'Import requires an existing bundle and its manifest.' }
    if (-not $ManifestSha256) { throw 'Import requires ManifestSha256 obtained through a trusted channel.' }
    if ((Get-FileHash -LiteralPath $ManifestPath -Algorithm SHA256).Hash -ne $ManifestSha256) { throw 'Manifest checksum mismatch.' }
    $bundleManifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
    if ($bundleManifest.schemaVersion -ne 1 -or $bundleManifest.profileSha256 -ne $profileHash -or
        $bundleManifest.imageSha256 -notmatch '^[a-f0-9]{64}$' -or $bundleManifest.rpmInventorySha256 -notmatch '^[a-f0-9]{64}$') {
        throw 'Bundle manifest does not match this setup profile.'
    }
    if ((Get-FileHash -LiteralPath $BundlePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $bundleManifest.imageSha256) {
        throw 'Bundle checksum mismatch. No distribution was imported.'
    }
} elseif ($Action -eq 'Create' -and $BundlePath) {
    Assert-NewOutput $BundlePath
    Assert-NewOutput $ManifestPath
}

$distros = @(Get-Distros)
if ($Action -eq 'Verify') {
    if ($DistroName -notin $distros) { throw "Distribution not installed: $DistroName" }
    if ($PSCmdlet.ShouldProcess($DistroName, 'Verify Fedora profile and private native test session')) {
        Verify-Distribution | Select-Object profileId, passed, rpmInventorySha256,
            @{Name = 'PackageCount'; Expression = { $_.packages.Count }}, sdks, runtimes | ConvertTo-Json -Depth 6
    }
    return
}
if ($DistroName -in $distros) { throw "Distribution already exists; it will not be replaced: $DistroName" }
Assert-NewOutput $InstallLocation
if ($ImagePath) {
    $ImagePath = [IO.Path]::GetFullPath($ImagePath)
    Assert-OrdinaryPath $ImagePath
    if (-not (Test-Path -LiteralPath $ImagePath -PathType Leaf)) { throw 'ImagePath must name a downloaded Fedora WSL image.' }
    if ((Get-FileHash -LiteralPath $ImagePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $setupProfile.fedora.sha256) {
        throw 'Fedora image checksum mismatch. No distribution was imported.'
    }
}
if (-not $PSCmdlet.ShouldProcess("$DistroName at $InstallLocation", "$Action Fedora 45 KDE testing environment")) { return }

if ($Action -eq 'Create' -and -not $ImagePath) {
    $cache = Join-Path $env:LOCALAPPDATA 'RPF/Downloads'
    Assert-OrdinaryPath $cache
    [void][IO.Directory]::CreateDirectory($cache)
    $ImagePath = Join-Path $cache "$($setupProfile.id)-base.wsl"
    Assert-OrdinaryPath $ImagePath
    if (-not (Test-Path -LiteralPath $ImagePath)) {
        $partial = "$ImagePath.download-$([guid]::NewGuid().ToString('N'))"
        Invoke-WebRequest -Uri $setupProfile.fedora.imageUrl -OutFile $partial
        if ((Get-FileHash -LiteralPath $partial -Algorithm SHA256).Hash.ToLowerInvariant() -ne $setupProfile.fedora.sha256) {
            throw "Downloaded Fedora checksum mismatch (including possible HTML download denial). File retained: $partial. Use -ImagePath with a verified official download."
        }
        [IO.File]::Move($partial, $ImagePath, $false)
    }
    if ((Get-FileHash -LiteralPath $ImagePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $setupProfile.fedora.sha256) {
        throw 'Cached Fedora checksum mismatch; the existing file was preserved.'
    }
}

$parent = Split-Path $InstallLocation -Parent
[void][IO.Directory]::CreateDirectory($parent)
$importFile = if ($Action -eq 'Import') { $BundlePath } else { $ImagePath }
# No --unregister, --shutdown, --set-default or global .wslconfig changes.
Invoke-Wsl -WslArguments @('--import', $DistroName, $InstallLocation, $importFile, '--version', '2') | Out-Host

if ($Action -eq 'Create') {
    $linuxSources = ((Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'root', '--exec', 'wslpath', '-a', '-u', $setupRoot)) -join '').Trim()
    # Paths are positional bash arguments, never interpolated shell code.
    $copy = 'set -euo pipefail; install -d -m 755 /opt/rpf/setup/wsl2; for file in SetupWsl2.sh ConfigureWsl2.sh VerifyWsl2.sh RunLinuxSession.sh; do install -m 755 "$1/$file" "/opt/rpf/setup/$file"; done; install -m 755 "$1/wsl2/SealWsl2.sh" /opt/rpf/setup/wsl2/SealWsl2.sh; install -m 644 "$1/wsl2/profile.json" /opt/rpf/setup/wsl2/profile.json; install -m 644 "$1/../LICENSE" /opt/rpf/setup/LICENSE'
    Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'root', '--exec', 'bash', '-c', $copy, 'rpf-setup', $linuxSources) | Out-Host
    Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'root', '--exec', 'bash', '/opt/rpf/setup/ConfigureWsl2.sh',
        '--profile', '/opt/rpf/setup/wsl2/profile.json') | Out-Host
}

# Restart only this newly imported distribution to apply its systemd/default-user settings.
Invoke-Wsl -WslArguments @('--terminate', $DistroName) | Out-Host
Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'rpf', '--exec', 'mkdir', '-p', '/home/rpf/rpf-setup') | Out-Host
$inventory = Verify-Distribution
if ($Action -eq 'Import' -and $inventory.rpmInventorySha256 -ne $bundleManifest.rpmInventorySha256) {
    throw 'Imported package inventory differs from the reference bundle. The distribution was retained for inspection.'
}
if ($Action -eq 'Create' -and $BundlePath) {
    Assert-NewOutput $BundlePath
    Assert-NewOutput $ManifestPath
    # This path can only export the new distribution created by THIS invocation.
    Invoke-Wsl -WslArguments @('--distribution', $DistroName, '--user', 'root', '--exec', 'bash', '/opt/rpf/setup/wsl2/SealWsl2.sh') | Out-Host
    Invoke-Wsl -WslArguments @('--terminate', $DistroName) | Out-Host
    [void][IO.Directory]::CreateDirectory((Split-Path $BundlePath -Parent))
    [void][IO.Directory]::CreateDirectory((Split-Path $ManifestPath -Parent))
    Invoke-Wsl -WslArguments @('--export', $DistroName, $BundlePath) | Out-Host
    $manifest = [ordered]@{
        schemaVersion = 1; profileId = $setupProfile.id; profileSha256 = $profileHash
        imageSha256 = (Get-FileHash -LiteralPath $BundlePath -Algorithm SHA256).Hash.ToLowerInvariant()
        rpmInventorySha256 = $inventory.rpmInventorySha256; createdUtc = [DateTimeOffset]::UtcNow.ToString('O')
        softwareInventory = $inventory
    }
    $manifestBytes = [Text.UTF8Encoding]::new($false).GetBytes(($manifest | ConvertTo-Json -Depth 20) + "`n")
    $manifestStream = [IO.File]::Open($ManifestPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $manifestStream.Write($manifestBytes) } finally { $manifestStream.Dispose() }
    Write-Host "Reference bundle: $BundlePath"
    Write-Host "Manifest: $ManifestPath (share its checksum through a trusted channel)"
    Write-Host "Manifest SHA256: $((Get-FileHash -LiteralPath $ManifestPath -Algorithm SHA256).Hash.ToLowerInvariant())"
}
Write-Host "Ready: wsl --distribution $DistroName --user rpf"
Write-Host 'Clone the repository inside /home/rpf, then run bash validation/RunLinuxSession.sh dotnet run tools/Build.cs -- verify'
