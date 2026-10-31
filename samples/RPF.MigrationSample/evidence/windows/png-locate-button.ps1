param(
  [Parameter(Mandatory)][string]$Png,
  [string]$CropOut = ''
)
# Finds the ActionBrush button (#BE5AA0) centroid and the SurfaceBrush panel (#1F2A36) bounding box in a PNG.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$bmp = [System.Drawing.Bitmap]::FromFile((Resolve-Path $Png).Path)
try {
  function Near([System.Drawing.Color]$c, [int]$r, [int]$g, [int]$b, [int]$tol) {
    return ([Math]::Abs($c.R - $r) -le $tol) -and ([Math]::Abs($c.G - $g) -le $tol) -and ([Math]::Abs($c.B - $b) -le $tol)
  }
  $sx = 0; $sy = 0; $sn = 0
  $minX = [int]::MaxValue; $minY = [int]::MaxValue; $maxX = -1; $maxY = -1
  $px = 0; $py = 0; $pn = 0
  for ($y = 0; $y -lt $bmp.Height; $y += 1) {
    for ($x = 0; $x -lt $bmp.Width; $x += 1) {
      $c = $bmp.GetPixel($x, $y)
      if (Near $c 190 90 160 12) { $px += $x; $py += $y; $pn++ }
      if (Near $c 31 42 54 6) {
        $sn++
        if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
        if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
      }
    }
  }
  Write-Output "SIZE=$($bmp.Width)x$($bmp.Height)"
  if ($pn -gt 0) { Write-Output ("BUTTON_CENTER=" + [int][Math]::Round($px / $pn) + "," + [int][Math]::Round($py / $pn) + " pixels=$pn") } else { Write-Output 'BUTTON_CENTER=none' }
  if ($sn -gt 0) { Write-Output "SURFACE_BBOX=$minX,$minY,$maxX,$maxY" } else { Write-Output 'SURFACE_BBOX=none' }
  if ($CropOut -and $sn -gt 0) {
    $m = 8
    $x0 = [Math]::Max(0, $minX - $m); $y0 = [Math]::Max(0, $minY - $m)
    $w = [Math]::Min($bmp.Width - $x0, $maxX - $minX + 1 + 2 * $m)
    $h = [Math]::Min($bmp.Height - $y0, $maxY - $minY + 1 + 2 * $m)
    $rect = New-Object System.Drawing.Rectangle $x0, $y0, $w, $h
    $crop = $bmp.Clone($rect, $bmp.PixelFormat)
    $crop.Save($CropOut, [System.Drawing.Imaging.ImageFormat]::Png)
    $crop.Dispose()
    Write-Output "CROPPED=$CropOut size=${w}x${h}"
  }
} finally {
  $bmp.Dispose()
}
