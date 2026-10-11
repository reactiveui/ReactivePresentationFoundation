param(
    [Parameter(Mandatory = $true)]
    [string] $ScratchRoot,
    [string] $BaselineRevision = 'HEAD',
    [string] $Sdk10Version = '10.0.404',
    [string] $Sdk11Version = '11.0.100'
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$resolvedScratch = [IO.Path]::GetFullPath($ScratchRoot)
if ($resolvedScratch.StartsWith($repository + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Keep benchmark snapshots and raw results outside the repository.'
}

$baselineTargets = & git -C $repository show "${BaselineRevision}:Directory.Build.targets"
if ($LASTEXITCODE -ne 0) { throw 'Could not read baseline targets.' }

foreach ($runtime in @(10, 11)) {
    foreach ($variant in @('baseline', 'candidate')) {
        $snapshot = Join-Path $resolvedScratch "net$runtime/$variant"
        if (Test-Path -LiteralPath $snapshot) { throw "Snapshot already exists: $snapshot. Use a fresh scratch directory." }
        New-Item -ItemType Directory -Force (Join-Path $snapshot 'tools') | Out-Null
        Copy-Item -LiteralPath (Join-Path $repository 'schema') -Destination $snapshot -Recurse
        Copy-Item -LiteralPath (Join-Path $repository 'tools/GenerateWpfEventApi.cs') -Destination (Join-Path $snapshot 'tools')
        if ($variant -eq 'baseline') {
            [IO.File]::WriteAllLines((Join-Path $snapshot 'Directory.Build.targets'), $baselineTargets)
        } else {
            Copy-Item -LiteralPath (Join-Path $repository 'Directory.Build.targets') -Destination $snapshot
        }

        $sdkVersion = if ($runtime -eq 10) { $Sdk10Version } else { $Sdk11Version }
        [IO.File]::WriteAllText((Join-Path $snapshot 'global.json'), ('{"sdk":{"version":"' + $sdkVersion + '","rollForward":"disable"}}'))
        # Both variants isolate unrelated repository build/analyzer hooks from the nested file app.
        [IO.File]::WriteAllText((Join-Path $snapshot 'Directory.Build.props'), '<Project />')
        $artifactRoot = Join-Path $snapshot 'artifacts'
        New-Item -ItemType Directory -Force $artifactRoot | Out-Null
        [IO.File]::WriteAllText((Join-Path $artifactRoot 'Directory.Build.targets'), '<Project />')
        [IO.File]::WriteAllText((Join-Path $artifactRoot 'Directory.Build.props'), '<Project />')
        foreach ($owner in @('RPF.WindowsBase', 'RPF.PresentationFramework')) {
            $projectText = '<Project><PropertyGroup><GenerateWpfApi>true</GenerateWpfApi><TargetFramework>net' + $runtime + '.0</TargetFramework><Configuration>Release</Configuration><IntermediateOutputPath>obj/' + $owner + '/</IntermediateOutputPath><UseSharedCompilation>false</UseSharedCompilation></PropertyGroup><Import Project="Directory.Build.targets" /></Project>'
            [IO.File]::WriteAllText((Join-Path $snapshot ($owner + '.proj')), $projectText)
        }
    }
}

Write-Output "Set RPF_GENERATOR_BENCHMARK_ROOT=$resolvedScratch before running the benchmark."
