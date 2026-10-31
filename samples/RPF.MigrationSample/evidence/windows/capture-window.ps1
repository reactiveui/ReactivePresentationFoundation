param(
  [Parameter(Mandatory)][string]$TitleLike,
  [Parameter(Mandatory)][string]$Out,
  [int]$ClickX = -1,
  [int]$ClickY = -1,
  [int]$ProcessId = 0,
  [int]$ShowMs = 0
)
# Captures a top-level window's client area as PNG and optionally left-clicks a client-relative point.
# Coordinates are physical pixels (the process is per-monitor DPI aware), so they match the saved PNG.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class W9Win {
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
}
'@
[void][W9Win]::SetProcessDPIAware()
$candidates = Get-Process | Where-Object { $_.MainWindowHandle -ne 0 -and $_.MainWindowTitle -like $TitleLike }
if ($ProcessId -ne 0) { $candidates = $candidates | Where-Object { $_.Id -eq $ProcessId } }
$proc = $candidates | Select-Object -First 1
if (-not $proc) { throw "No window matching '$TitleLike' (pid $ProcessId)." }
$hwnd = $proc.MainWindowHandle
[void][W9Win]::ShowWindow($hwnd, 9)
[void][W9Win]::SetForegroundWindow($hwnd)
Start-Sleep -Milliseconds 700
$rect = New-Object W9Win+RECT
[void][W9Win]::GetClientRect($hwnd, [ref]$rect)
$origin = New-Object W9Win+POINT
$origin.X = 0; $origin.Y = 0
[void][W9Win]::ClientToScreen($hwnd, [ref]$origin)
$width = $rect.Right - $rect.Left
$height = $rect.Bottom - $rect.Top
if ($ClickX -ge 0 -and $ClickY -ge 0) {
  $x = $origin.X + $ClickX
  $y = $origin.Y + $ClickY
  [void][W9Win]::SetCursorPos($x, $y)
  Start-Sleep -Milliseconds 300
  [W9Win]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
  Start-Sleep -Milliseconds 80
  [W9Win]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
  Write-Output "CLICK client=($ClickX,$ClickY) screen=($x,$y)"
}
Start-Sleep -Milliseconds ([Math]::Max($ShowMs, 900))
$bitmap = New-Object System.Drawing.Bitmap $width, $height
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.CopyFromScreen($origin.X, $origin.Y, 0, 0, (New-Object System.Drawing.Size $width, $height))
$dir = Split-Path -Parent $Out
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
$bitmap.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose(); $bitmap.Dispose()
Write-Output "CAPTURED pid=$($proc.Id) title='$($proc.MainWindowTitle)' client=${width}x${height} out=$Out"
