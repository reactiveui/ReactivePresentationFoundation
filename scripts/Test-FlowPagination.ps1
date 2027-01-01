# Run the same bounded pagination suite on every desktop platform.
[CmdletBinding()]
param(
    [switch] $Coverage,
    [string] $TestAssembly = 'tests/RPF.Presentation.Tests/bin/Release/net11.0/RPF.Presentation.Tests.dll'
)

$ErrorActionPreference = 'Stop'
$results = Join-Path ([System.IO.Path]::GetTempPath()) ('rpf-flow-' + [guid]::NewGuid())
$arguments = @(
    '--treenode-filter', '/*/*/(FlowPagesChangedTests|FlowPagination*Tests|FlowColumnTests|FlowInlineContainerPaginationTests|FlowPaginator*Tests|FlowFigurePageTests|FlowFloaterTests)/*',
    '--minimum-expected-tests', '132',
    '--zero-tests-policy', 'strict',
    '--report-trx', '--results-directory', $results
)
if ($Coverage) {
    $arguments += '--coverage', '--coverage-output-format', 'cobertura'
}

dotnet $TestAssembly @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Pagination tests exited with code $LASTEXITCODE."
}

$reports = @(Get-ChildItem -LiteralPath $results -Filter '*.trx' -File)
if ($reports.Count -ne 1) {
    throw 'Expected one pagination test report.'
}
[xml]$report = Get-Content -LiteralPath $reports[0].FullName -Raw
$cases = @($report.TestRun.Results.UnitTestResult)
if ($cases.Count -lt 132 -or @($cases | Where-Object outcome -ne 'Passed').Count) {
    throw 'Every pagination case must run and pass.'
}

if ($Coverage) {
    $files = @(Get-ChildItem -LiteralPath $results -Filter '*.cobertura.xml' -File)
    if ($files.Count -ne 1) {
        throw 'Expected one pagination coverage report.'
    }

    $destination = Join-Path $env:RUNNER_TEMP 'presentation-coverage'
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Copy-Item -LiteralPath $files[0].FullName -Destination $destination
}
