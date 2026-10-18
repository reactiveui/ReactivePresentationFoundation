# Linear-gradient parity validation — 2026-10-18

The source-backed `RetainedDrawingParitySample` was extended with one mutable
`LinearGradientBrush` graph shared by an ordinary `Border.Background` and a
retained `DrawingVisual`. The full scenario mutates nested stops and the axis,
selects reflect spread, verifies relative coordinate mapping and opacity, then
clones and deep-freezes the complete graph.

## Result

All four hosts displayed `Full retained drawing and linear-gradient scenario: PASS`
and `Independent clone and deep freeze: PASS` with the same receipt:

```text
shared=True; stops=3; middle=0.68; mapping=RelativeToBoundingBox;
spread=Reflect; interpolation=ScRgbLinearInterpolation; opacity=0.86
```

| Host | Backend path | Evidence |
| --- | --- | --- |
| Windows | Native WPF | [windows-wpf-full.png](windows-wpf-full.png) |
| Windows | Portable RPF/Skia | [windows-portable-full.png](windows-portable-full.png) |
| WSL2 | Portable RPF/Skia through X11 | [wsl2-x11-full.png](wsl2-x11-full.png) |
| WSL2 | Portable RPF/Skia through native Wayland | [wsl2-wayland-full.png](wsl2-wayland-full.png) |

The control and retained paths show the same stop positions, diagonal axis,
reflect tiling, and effective opacity. Window chrome, font rasterization, and
edge antialiasing remain visual comparison boundaries rather than pixel-exact
gates.

## Automated verification

- Windows WPF source-backed build: 0 warnings, 0 errors.
- Windows Portable source-backed build: 0 warnings, 0 errors.
- WSL2 Portable source-backed build with isolated intermediates: 0 warnings,
  0 errors.
- Presentation TUnit suite: 2,038 passed after integrating upstream main.
- Skia TUnit suite: 186 passed.
- Focused `GradientStopCollection` coverage: 92.95% lines and 94.74% branches.
- Focused `GradientBrush` coverage: 95.24% lines and 100% branches.
- Focused `SkiaBrushPaintFactory` coverage: 92.91% lines and 83.87% branches.

Raster tests cover relative and absolute coordinate mapping, pad/reflect/repeat
spread modes, brush opacity, empty/single/unsorted stops, and distinct sRGB and
scRGB interpolation, null collections, and out-of-range offsets. The scRGB
checks exposed and corrected encoded-sRGB interpolation and loss of unbounded
linear channels. Collection coverage exposed and corrected a WPF text
round-trip defect; canonical, whitespace-separated, and comma-only stop forms
are now parsed.

## Platform boundary

This feature has no Windows-only dependency. OS integrations such as `D3DImage`,
HWND/`VisualTarget`, Direct3D device sharing, Windows shell, COM/OLE, and Windows
automation remain explicitly Windows-only. They are not portable rendering
compatibility targets.
