param([string] $Configuration = 'Debug')

$ErrorActionPreference = 'Stop'
$testAssembly = Join-Path $PSScriptRoot "bin/$Configuration/net10.0/ColdDictionaryConverterRpf.dll"
if (-not (Test-Path -LiteralPath $testAssembly)) {
    throw "Build the test project first: $testAssembly was not found."
}

$cases = @(
    @{ Location = 'file'; Format = 'xaml'; Initialized = '0'; Missing = '0' }
    @{ Location = 'file'; Format = 'xaml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'file'; Format = 'baml'; Initialized = '0'; Missing = '0' }
    @{ Location = 'file'; Format = 'baml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'file'; Format = 'xaml'; Initialized = '0'; Missing = '1' }
    @{ Location = 'file'; Format = 'baml'; Initialized = '1'; Missing = '1' }
    @{ Location = 'package'; Format = 'xaml'; Initialized = '0'; Missing = '0' }
    @{ Location = 'package'; Format = 'xaml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'baml'; Initialized = '0'; Missing = '0' }
    @{ Location = 'package'; Format = 'baml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'stream'; Initialized = '0'; Missing = '0' }
    @{ Location = 'package'; Format = 'stream'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'dispose'; Initialized = '0'; Missing = '0' }
    @{ Location = 'package'; Format = 'dispose'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'dispose-baml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'dispose-xaml'; Initialized = '1'; Missing = '0' }
    @{ Location = 'package'; Format = 'dispose-valid'; Initialized = '1'; Missing = '0' }
)
$original = @{}
foreach ($name in @('RPF_PROBE_LOCATION', 'RPF_PROBE_FORMAT', 'RPF_PROBE_INITIALIZED', 'RPF_PROBE_MISSING', 'RPF_PROBE_DIRECTORY')) {
    $original[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}
$failures = @()
try {
    foreach ($case in $cases) {
        $directory = Join-Path ([IO.Path]::GetTempPath()) "rpf-converter-$([guid]::NewGuid().ToString('N'))"
        [IO.Directory]::CreateDirectory($directory) | Out-Null
        try {
            $env:RPF_PROBE_LOCATION = $case.Location
            $env:RPF_PROBE_FORMAT = $case.Format
            $env:RPF_PROBE_INITIALIZED = $case.Initialized
            $env:RPF_PROBE_MISSING = $case.Missing
            $env:RPF_PROBE_DIRECTORY = $directory
            Write-Host "Scenario: $($case.Location) $($case.Format), initialized=$($case.Initialized), missing=$($case.Missing)"
            & dotnet $testAssembly --minimum-expected-tests 1
            if ($LASTEXITCODE -ne 0) { $failures += "$($case.Location)/$($case.Format)/$($case.Initialized)/$($case.Missing)" }
        }
        finally {
            $sourcePath = Join-Path $directory "source.$($case.Format)"
            if (Test-Path -LiteralPath $sourcePath) {
                Remove-Item -LiteralPath $sourcePath -Force
            }
            [IO.Directory]::Delete($directory)
        }
    }
}
finally {
    foreach ($name in $original.Keys) {
        [Environment]::SetEnvironmentVariable($name, $original[$name], 'Process')
    }
}
if ($failures.Count -ne 0) { throw "Failed scenarios: $($failures -join ', ')" }
