# Captures the sample window before and after a click on its Press me button. Usage: run-sample-capture.ps1 -Exe <exe> -Label <name> -OutDir <dir>
param(
  [Parameter(Mandatory)][string]$Exe,
  [Parameter(Mandatory)][string]$Label,
  [Parameter(Mandatory)][string]$OutDir
)
# Starts the sample, captures the window, clicks the Press me button found in the capture, captures again, then stops the sample.
$ErrorActionPreference = 'Stop'
$cap = Join-Path $PSScriptRoot 'capture-window.ps1'
$tools = Join-Path $PSScriptRoot 'png-locate-button.ps1'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$proc = Start-Process -FilePath $Exe -PassThru
try {
  $ready = $false
  for ($i = 0; $i -lt 40 -and -not $ready; $i++) {
    Start-Sleep -Milliseconds 500
    $ready = [bool](Get-Process -Id $proc.Id -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 })
  }
  Write-Output "WINDOW_READY=$ready after_ms=$($i * 500)"
  $before = "$OutDir\$Label-before-click.png"
  & pwsh -NoProfile -File $cap -TitleLike 'RPF migration sample' -ProcessId $proc.Id -Out $before 2>&1 | Out-String | Write-Output
  $info = (& pwsh -NoProfile -File $tools -Png $before -CropOut "$OutDir\$Label-before-click.cropped.png" 2>&1 | Out-String)
  Write-Output $info
  $m = [regex]::Match($info, 'BUTTON_CENTER=(\d+),(\d+)')
  if (-not $m.Success) { throw "Button not found in $before" }
  $x = $m.Groups[1].Value; $y = $m.Groups[2].Value
  $after = "$OutDir\$Label-after-click.png"
  & pwsh -NoProfile -File $cap -TitleLike 'RPF migration sample' -ProcessId $proc.Id -ClickX $x -ClickY $y -ShowMs 1500 -Out $after 2>&1 | Out-String | Write-Output
  & pwsh -NoProfile -File $tools -Png $after -CropOut "$OutDir\$Label-after-click.cropped.png" 2>&1 | Out-String | Write-Output
  Write-Output "ALIVE_AFTER_CLICK=$(-not $proc.HasExited)"
} finally {
  if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force }
  Write-Output "STOPPED pid=$($proc.Id)"
}

