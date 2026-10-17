param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'Windows native capture only; Linux evidence remains HOLD.' }
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path $output) { throw 'Use a new capture output directory.' }
New-Item -ItemType Directory -Path $output | Out-Null
$project = Join-Path $PSScriptRoot 'BitmapWindowsCapture.csproj'
Push-Location $PSScriptRoot
try {
    $inputs = Join-Path $output 'build-inputs'
    New-Item -ItemType Directory -Path $inputs | Out-Null
    foreach ($name in @('capture.ps1', 'Program.cs', 'BitmapWindowsCapture.csproj', 'Directory.Build.props', 'Directory.Build.targets', 'global.json')) {
        Copy-Item (Join-Path $PSScriptRoot $name) $inputs
    }
    Copy-Item (Join-Path $PSScriptRoot '../BitmapSizeOptionsParityV552/GenuineCaller/Calls.cs') $inputs
    & dotnet --info *> (Join-Path $output 'dotnet-info.txt')
    if ($LASTEXITCODE -ne 0) { throw 'SDK inventory failed.' }
    & dotnet --list-sdks *> (Join-Path $output 'dotnet-sdks.txt')
    if ($LASTEXITCODE -ne 0) { throw 'SDK inventory failed.' }
    & dotnet --list-runtimes *> (Join-Path $output 'dotnet-runtimes.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Runtime inventory failed.' }
    & dotnet build $project -c Release --no-incremental "-bl:$output/build.binlog" *> (Join-Path $output 'build.log')
    if ($LASTEXITCODE -ne 0) { throw 'Proof compile failed; no Windows behavioral evidence.' }
    $binary = Join-Path $PSScriptRoot 'bin/Release/net10.0-windows/BitmapWindowsCapture.dll'
    & dotnet $binary $output *> (Join-Path $output 'capture.log')
    if ($LASTEXITCODE -ne 0) { throw 'Capture failed; retain HOLD and original failure evidence.' }
} catch {
    if (-not (Test-Path (Join-Path $output 'receipt.json'))) {
        @{ status='HOLD'; diagnostic=$_.ToString(); os=[Runtime.InteropServices.RuntimeInformation]::OSDescription; utc=[DateTimeOffset]::UtcNow.ToString('O') } | ConvertTo-Json | Set-Content (Join-Path $output 'receipt.json')
    }
    throw
} finally {
    Pop-Location
    # Hash only after native processes exit and PowerShell closes redirected logs.
    $manifest = @(Get-ChildItem -LiteralPath $output -File -Recurse | Sort-Object FullName | ForEach-Object {
        @{ path=[IO.Path]::GetRelativePath($output, $_.FullName); bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
    })
    ConvertTo-Json -InputObject $manifest -Depth 4 | Set-Content (Join-Path $output 'artifact-manifest.json')
}
