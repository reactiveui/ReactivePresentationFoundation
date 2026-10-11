#Requires -Version 7.0
[CmdletBinding()]
param([string]$Configuration = 'Release', [switch]$AllowPartialNativeAssets)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$feed = Join-Path $repository 'artifacts/packages'
$found = 0
foreach ($rid in 'win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'osx-x64', 'osx-arm64') {
    $prefix = if ($rid.StartsWith('win-')) { '' } else { 'lib' }
    $extension = if ($rid.StartsWith('win-')) { '.dll' } elseif ($rid.StartsWith('osx-')) { '.dylib' } else { '.so' }
    foreach ($library in 'rpf_native', 'rpf_window') {
        $path = Join-Path $repository "artifacts/native/$rid/$prefix$library$extension"
        if (!(Test-Path $path)) {
            if (!$AllowPartialNativeAssets) { throw "Full packages require the real native artifact $path. Build every RID, or use -AllowPartialNativeAssets for an explicit development subset." }
        } else {
            $bytes = [System.IO.File]::ReadAllBytes($path)
            $valid = if ($extension -eq '.dll') { $bytes.Length -gt 2 -and $bytes[0] -eq 0x4d -and $bytes[1] -eq 0x5a } elseif ($extension -eq '.so') { $bytes.Length -gt 4 -and $bytes[0] -eq 0x7f -and $bytes[1] -eq 0x45 -and $bytes[2] -eq 0x4c -and $bytes[3] -eq 0x46 } else { $bytes.Length -gt 4 -and [BitConverter]::ToUInt32($bytes, 0) -in @(4277009103L, 3489328638L, 3405691582L, 3199925962L) }
            if (!$valid) { throw "Native artifact has the wrong binary format for $rid`: $path" }
            $found++
        }
    }
}
if (!$found) { throw 'No native assets were found; build native outputs before packing.' }
if ($AllowPartialNativeAssets) { Write-Warning "Packing a development subset with $found of 12 native libraries." }
foreach ($required in 'lib/net10.0/PresentationFramework.dll', 'tools/net10.0/PresentationBuildTasks.dll', 'source-manifest.json') {
    if (!(Test-Path (Join-Path $repository "artifacts/transport/$required"))) { throw "Portable transport payload missing: $required" }
}
New-Item -ItemType Directory -Force $feed | Out-Null
foreach ($name in 'RPF.Core', 'RPF.Native', 'RPF.Rendering', 'RPF.Rendering.Skia', 'RPF.Wpf.Skia', 'RPF.Platform.Rust', 'RPF.Sdk') {
    & dotnet pack (Join-Path $repository "src/$name/$name.csproj") -c $Configuration -o $feed --disable-build-servers
    if ($LASTEXITCODE) { throw "Packing $name failed with exit code $LASTEXITCODE." }
}
Write-Output "Packages ready in $feed"
