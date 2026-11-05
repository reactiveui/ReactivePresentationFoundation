$ErrorActionPreference = 'Stop'
$directory = Join-Path ([System.IO.Path]::GetTempPath()) ("rpf-finite-alias-" + [guid]::NewGuid().ToString('N'))
$subdirectory = Join-Path $directory 'sub'
New-Item -ItemType Directory -Path (Join-Path $subdirectory 'sub') | Out-Null
$first = Join-Path $directory 'dict.xaml'
$alias = Join-Path $subdirectory 'dict.xaml'
New-Item -ItemType File -Path $first | Out-Null
New-Item -ItemType HardLink -Path $alias -Target $first | Out-Null
$env:RPF_ALIAS_DIRECTORY = $directory
dotnet build (Join-Path $PSScriptRoot 'Oracle.csproj')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet (Join-Path $PSScriptRoot 'bin/Debug/net10.0-windows/Oracle.dll') --minimum-expected-tests 1
exit $LASTEXITCODE
