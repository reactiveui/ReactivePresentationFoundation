param([string]$Output = "$PSScriptRoot/genuine.json")
$ErrorActionPreference = 'Stop'
dotnet run --project "$PSScriptRoot/Genuine.csproj" -c Release -- $Output
if ($LASTEXITCODE -ne 0) { throw 'Genuine WPF execution failed.' }
