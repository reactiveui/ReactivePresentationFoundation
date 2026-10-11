#Requires -Version 7.0
[CmdletBinding()]
param(
    [string] $SourcePath,
    [string] $Configuration = 'Release',
    [string] $PerlCommand,
    [switch] $SkipBuild
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$revision = 'e8856cb71d4e348a52dafa8a565e19324df85418'
if (!$SourcePath) {
    $SourcePath = Join-Path $repoRoot 'artifacts/source/LibreWPF'
    if (!(Test-Path (Join-Path $SourcePath '.git'))) {
        New-Item -ItemType Directory (Split-Path -Parent $SourcePath) -Force | Out-Null
        & git clone --no-checkout https://github.com/wieslawsoltes/LibreWPF.git $SourcePath
        if ($LASTEXITCODE) { throw 'Cloning LibreWPF failed.' }
        & git -C $SourcePath checkout --detach $revision
        if ($LASTEXITCODE) { throw 'Checking out the pinned LibreWPF revision failed.' }
        & git -C $SourcePath submodule update --init --recursive
        if ($LASTEXITCODE) { throw 'Restoring pinned LibreWPF submodules failed.' }
    }
}
$SourcePath = (Resolve-Path $SourcePath).Path
$actualRevision = & git -C $SourcePath rev-parse HEAD
if ($LASTEXITCODE -or $actualRevision -ne $revision) { throw "LibreWPF must be pinned to $revision." }
$patch = Join-Path $repoRoot 'managed/portable-transport.patch'
& git -C $SourcePath apply --reverse --check $patch 2>$null
if ($LASTEXITCODE) {
    & git -C $SourcePath apply --check $patch
    if ($LASTEXITCODE) { throw 'The transport source patch does not apply cleanly.' }
    & git -C $SourcePath apply $patch
    if ($LASTEXITCODE) { throw 'Applying the transport source patch failed.' }
}
if (!$SkipBuild) {
    if (!$PerlCommand) {
        $perl = Get-Command perl -ErrorAction SilentlyContinue
        if ($perl) { $PerlCommand = $perl.Source }
        elseif (Test-Path 'C:/Progra~1/Git/usr/bin/perl.exe') { $PerlCommand = 'C:/Progra~1/Git/usr/bin/perl.exe' }
        else { throw 'Perl is required for the source-generated WindowsBase packaging string table.' }
    }
    if ($PerlCommand.Contains(' ')) { $PerlCommand = '"' + $PerlCommand + '"' }
    $packageRoot = (& dotnet nuget locals global-packages --list).Split(': ', 2)[1].Trim()
    $graph = Join-Path $SourcePath 'eng/ProGPU.Wpf.ValidationGraphs.proj'
    $properties = @("-p:Configuration=$Configuration", '-p:OS=Unix', '-p:BuildWithNetFrameworkHostedCompiler=false', "-p:PerlCommand=$PerlCommand", "-p:NuGetPackageRoot=$packageRoot")
    # The outer repository pins the build SDK. OS=Unix selects upstream's real
    # portable managed sources even when the build machine runs Windows.
    Push-Location $repoRoot
    try {
        foreach ($target in 'RestoreManagedTransport', 'BuildManagedTransport', 'RestoreThemes', 'BuildThemes') {
            & dotnet msbuild $graph "-t:$target" @properties -v:minimal
            if ($LASTEXITCODE) { throw "Portable transport $target failed." }
        }
    }
    finally { Pop-Location }
}
$destination = Join-Path $repoRoot 'artifacts/transport'
foreach ($folder in 'lib/net10.0', 'ref/net10.0', 'tools/net10.0', 'notices') {
    New-Item -ItemType Directory (Join-Path $destination $folder) -Force | Out-Null
}
$assemblies = @('System.Windows.Primitives','Microsoft.Win32.SystemEvents','WindowsBase','System.Xaml','UIAutomationTypes','UIAutomationProvider','System.Windows.Input.Manipulations','System.Windows.Presentation','PresentationCore','ReachFramework','PresentationFramework','PresentationUI','System.Windows.Controls.Ribbon','PresentationFramework.Aero','PresentationFramework.Aero2','PresentationFramework.AeroLite','PresentationFramework.Classic','PresentationFramework.Fluent','PresentationFramework.Luna','PresentationFramework.Royale')
foreach ($assembly in $assemblies) {
    $output = Join-Path $SourcePath "artifacts/bin/$assembly/$Configuration/net10.0"
    if (!(Test-Path "$output/$assembly.dll")) { throw "The real source-built $assembly.dll is missing." }
    Copy-Item "$output/$assembly.dll" (Join-Path $destination 'lib/net10.0')
    $reference = Join-Path $SourcePath "artifacts/bin/$assembly-ref/$Configuration/net10.0/$assembly.dll"
    if (!(Test-Path $reference)) { $reference = "$output/$assembly.dll" }
    Copy-Item $reference (Join-Path $destination 'ref/net10.0')
}
foreach ($assembly in 'ProGPU.Wpf.Interop','ProGPU.WinRT') {
    Copy-Item (Join-Path $SourcePath "external/ProGPU/src/$assembly/bin/$Configuration/net10.0/$assembly.dll") (Join-Path $destination 'lib/net10.0')
}
Copy-Item (Join-Path $SourcePath "artifacts/bin/PresentationBuildTasks/$Configuration/net10.0/PresentationBuildTasks.dll") (Join-Path $destination 'tools/net10.0')
Copy-Item (Join-Path $SourcePath "artifacts/bin/PresentationBuildTasks/$Configuration/net10.0/PresentationBuildTasks.deps.json") (Join-Path $destination 'tools/net10.0')
Copy-Item (Join-Path $SourcePath "artifacts/bin/PresentationBuildTasks/$Configuration/net10.0/Accessibility.dll") (Join-Path $destination 'tools/net10.0')
Copy-Item (Join-Path $SourcePath 'LICENSE.TXT') (Join-Path $destination 'notices/LibreWPF-LICENSE.TXT')
Copy-Item (Join-Path $SourcePath 'THIRD-PARTY-NOTICES.TXT') (Join-Path $destination 'notices/LibreWPF-THIRD-PARTY-NOTICES.TXT')
Copy-Item (Join-Path $SourcePath 'external/ProGPU/LICENSE') (Join-Path $destination 'notices/ProGPU-LICENSE')
Copy-Item (Join-Path $repoRoot 'managed/Transport.Dependencies.props') $destination
@{ source = 'https://github.com/wieslawsoltes/LibreWPF'; revision = $revision; patchSha256 = (Get-FileHash $patch -Algorithm SHA256).Hash; configuration = $Configuration; portableSources = $true; windowsDesktopRuntime = $false } | ConvertTo-Json | Set-Content (Join-Path $destination 'source-manifest.json')
Write-Host "Source-built portable WPF transport: $destination"
