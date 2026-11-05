param(
    [ValidateSet('Portable', 'Genuine')]
    [string] $Implementation = 'Portable',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot "$Implementation/$Implementation.csproj"
$artifactsName = if ($Implementation -eq 'Portable') { 'artifacts-rpf' } else { 'artifacts-genuine' }
$artifactsPath = Join-Path $PSScriptRoot $artifactsName
$generatorPath = Join-Path $PSScriptRoot 'generators'
if (-not $NoBuild) {
    & dotnet build $projectPath --artifacts-path $artifactsPath "-p:RPFWpfGeneratorRoot=$generatorPath" -v:q
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $Implementation" }
}

$executable = Join-Path $artifactsPath "bin/$Implementation/debug/$Implementation.dll"
$variableNames = @('RPF_PACKAGE_BOUNDARY_SCENARIO', 'RPF_PACKAGE_BOUNDARY_OPTOUT', 'RPF_PACKAGE_BOUNDARY_FLIP_SWITCH')
$previousValues = @{}
foreach ($name in $variableNames) { $previousValues[$name] = [Environment]::GetEnvironmentVariable($name) }
try {
    foreach ($scenario in @('relationship', 'required-resource', 'getstream', 'dispose', 'document-relationship', 'document-getstream', 'document-dispose')) {
        foreach ($optOut in @('0', '1')) {
            $env:RPF_PACKAGE_BOUNDARY_SCENARIO = $scenario
            $env:RPF_PACKAGE_BOUNDARY_OPTOUT = $optOut
            $env:RPF_PACKAGE_BOUNDARY_FLIP_SWITCH = '0'
            & dotnet $executable --minimum-expected-tests 1 --output Detailed
            if ($LASTEXITCODE -ne 0) { throw "Failed: $Implementation $scenario optOut=$optOut" }
        }
    }

    foreach ($scenario in @('relationship', 'required-resource')) {
        foreach ($optOut in @('0', '1')) {
            $env:RPF_PACKAGE_BOUNDARY_SCENARIO = $scenario
            $env:RPF_PACKAGE_BOUNDARY_OPTOUT = $optOut
            $env:RPF_PACKAGE_BOUNDARY_FLIP_SWITCH = '1'
            & dotnet $executable --minimum-expected-tests 1 --output Detailed
            if ($LASTEXITCODE -ne 0) { throw "Failed cached setting: $Implementation $scenario optOut=$optOut" }
        }
    }
}
finally {
    foreach ($name in $variableNames) { [Environment]::SetEnvironmentVariable($name, $previousValues[$name]) }
}
