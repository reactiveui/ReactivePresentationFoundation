$ErrorActionPreference = 'Stop'
$directory = Join-Path ([System.IO.Path]::GetTempPath()) ("rpf-finite-alias-" + [guid]::NewGuid().ToString('N'))
$subdirectory = Join-Path $directory 'sub'
New-Item -ItemType Directory -Path (Join-Path $subdirectory 'sub') | Out-Null
$first = Join-Path $directory 'dict.xaml'
$alias = Join-Path $subdirectory 'dict.xaml'
New-Item -ItemType File -Path $first | Out-Null
New-Item -ItemType HardLink -Path $alias -Target $first | Out-Null
$env:RPF_ALIAS_DIRECTORY = $directory
$artifacts = Join-Path $PSScriptRoot 'artifacts-windows'
dotnet run --project (Join-Path $PSScriptRoot 'FiniteAliasRpf.csproj') --configuration Release "-p:UseArtifactsOutput=true" "-p:ArtifactsPath=$artifacts" -- --minimum-expected-tests 1
exit $LASTEXITCODE
