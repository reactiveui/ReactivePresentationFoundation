# Linear-gradient parity validation — 2026-10-18

The source-backed `RetainedDrawingParitySample` uses one mutable
`LinearGradientBrush` graph shared by an ordinary `Border.Background` and a
retained `DrawingVisual`. The extended full scenario now finishes with an inset
absolute Pad axis containing `Red@-1`, `Lime@1`, and `Blue@1`. This makes WPF's
interpolated out-of-range boundary color and duplicate-end hard transition
visible on every host, after also exercising mutation, Repeat, Reflect,
absolute/relative mapping, sRGB/scRGB interpolation, clone, and deep freeze.

## Result

All four hosts displayed `Full retained drawing and linear-gradient scenario: PASS`
and `Independent clone and deep freeze: PASS` with the same receipt:

```text
gradient-boundary-stress=True | gradient-frozen-clone=True |
shared=True; stops=3; offsets=-1.00,1.00,1.00; mapping=Absolute;
spread=Pad; interpolation=SRgbLinearInterpolation; opacity=1.00
```

| Host | Backend path | Evidence |
| --- | --- | --- |
| Windows | Native WPF | [windows-wpf-full.png](windows-wpf-full.png) |
| Windows | Portable RPF/Skia | [windows-portable-full.png](windows-portable-full.png) |
| WSL2 | Portable RPF/Skia through X11 | [wsl2-x11-full.png](wsl2-x11-full.png) |
| WSL2 | Portable RPF/Skia through native Wayland | [wsl2-wayland-full.png](wsl2-wayland-full.png) |

The control and retained paths show the same olive interpolated padding before
the axis, lime interior, and hard blue transition at the duplicate endpoint.
The same state and shape are visible on native WPF, Windows Portable RPF, WSL2
X11, and WSL2 native Wayland. Window chrome, font rasterization, and edge
antialiasing remain visual comparison boundaries rather than pixel-exact gates.

## Automated verification

- Windows WPF source-backed build: 0 warnings, 0 errors.
- Windows Portable source-backed build: 0 warnings, 0 errors.
- WSL2 Portable source-backed build with isolated intermediates: 0 warnings,
  0 errors.
- Presentation TUnit suite: 2,232 passed, 0 failed, 0 skipped.
- WindowsBase TUnit suite: 759 passed, 0 failed, 0 skipped.
- Skia TUnit suite: 189 passed, 0 failed, 0 skipped.
- SDK TUnit suite on both `net10.0` and `net11.0`: 513 passed, 0 failed,
  1 expected Windows symbolic-link fixture skip per target framework.
- Focused linear-gradient raster suite: 10 passed with coverage enabled.
- Focused `SkiaBrushPaintFactory` coverage: 90.97% lines and 80.00% branches.
- Full Presentation coverage reports `BindingValueObserver` at 95.40% lines
  and 93.62% branches.

Raster tests cover relative and absolute coordinate mapping, pad/reflect/repeat
spread modes, brush opacity, empty/single/unsorted stops, null collections,
out-of-range offsets, duplicate boundary groups, and distinct sRGB/scRGB
interpolation. Native WPF oracle pixels established the expected encoded-sRGB
midpoint, duplicate-start/end transitions, and near-black scRGB samples. Those
checks exposed and corrected byte-channel saturation, discarded exact-boundary
stop groups, and insufficient near-black linear-light sampling. Presentation
tests additionally verify a nested `GradientStop.Offset` binding follows a
brush's inherited `DataContext`, preserves its last value while detached, and
resumes from a new owner. Bound Freezables reject freezing, base clones retain
independent live bindings, and current-value clones retain only the effective
snapshot, matching native WPF.

## Evidence integrity

```text
459a97b33dfcdc7c2329a56971a50904cfd8d18a25e42dca584b32b367206f55  windows-wpf-full.png
32c9dcab140ae7a3c33bc07c4c53a2330310cc3a21793d86bea0bdd938d280d6  windows-portable-full.png
614999558ab71b213efe7a9fbd627d82ee19ae9334329d2e00dcf838928b4b90  wsl2-x11-full.png
2d514a2e9a7e0df2897ae8cc454934bfdd963737f616b702a4330073c5f60023  wsl2-wayland-full.png
```

## Platform boundary

This feature has no Windows-only dependency. OS integrations such as `D3DImage`,
HWND/`VisualTarget`, Direct3D device sharing, Windows shell, COM/OLE, and Windows
automation remain explicitly Windows-only. They are not portable rendering
compatibility targets.
