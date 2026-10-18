# Primitive retained geometry parity — 2026-10-18

This record validates one shared `RetainedDrawingParitySample` source tree against native Microsoft WPF and Portable RPF on Windows, WSL2 X11/XWayland, and WSL2 native Wayland. The increment closes the first general 2D retained-geometry gap with WPF-shaped `EllipseGeometry`, `DrawingContext.DrawGeometry`, live Freezable geometry identity, shape-aware bounds and point hits, ellipse drawing clips, and Skia fill/stroke rasterization.

## Semantic contract

- `EllipseGeometry` exposes the WPF center/radius dependency properties, bounds and constructors, plus independent `Clone`, `CloneCurrentValue`, `CanFreeze`, and `Freeze` behavior.
- `DrawGeometry` retains the geometry, fill brush, and pen brush by identity. Mutating the live ellipse center or radii refreshes `DrawingVisual.ContentBounds`, hit regions, invalidation, and subsequent pixels without reopening the drawing.
- Ellipse fill, stroke bands, and clips reject bounding-box corners while accepting their curved interior. Rectangle geometry continues to preserve rounded-corner behavior.
- The shared sample reports `live-geometry=True` and `geometry-clone-freeze=True` alongside all pre-existing retained drawing, gradient, DynamicResource, and controllable animation-clock checks.

The API shape and native behavior were compared with Microsoft WPF using the official [DrawingContext.DrawGeometry documentation](https://learn.microsoft.com/dotnet/api/system.windows.media.drawingcontext.drawgeometry) and [WPF samples repository](https://github.com/microsoft/WPF-Samples).

## Four-host result

| Host | Backend | Result |
| --- | --- | --- |
| Windows 11 | Microsoft WPF | PASS |
| Windows 11 | Portable RPF + Skia | PASS |
| WSL2 | Portable RPF + X11/XWayland | PASS |
| WSL2 | Portable RPF + native Wayland | PASS |

Every host displayed `Full retained drawing and linear-gradient scenario: PASS` with the same named checks. The native WPF oracle and all Portable RPF hosts showed the same moved teal ellipse with a dark stroke, the same curved silhouette, and the same exact semantic receipt. Font rasterization and edge antialiasing remain expected renderer-level visual differences.

Screenshots:

- `windows-wpf.png`
- `windows-rpf.png`
- `wsl2-x11.png`
- `wsl2-wayland.png`

## Automated verification

Focused TUnit gates after the final upstream synchronization:

- `DrawingVisualInkTests`: 16 passed, 0 failed, 0 skipped.
- `RetainedGeometryRenderingTests`: 6 passed, 0 failed, 0 skipped.

Mtpunittestmcp read the focused Cobertura reports and confirmed:

- `EllipseGeometry`: 43/43 executable lines and 6/6 branches (100%).
- `GeometryDrawCommand`: 1/1 executable line, with no branch denominator (100% line coverage).
- `SkiaVisualRenderer.DrawGeometry`: 14/14 executable lines and all reported branches (100%).
- `SkiaVisualRenderer.DrawGeometryShape`: 7/7 executable lines and all reported branches (100%).

The final Windows .NET 10 serial regression closure passed:

- `RPF.Presentation.Tests`: 2,364 passed, 0 failed, 0 skipped.
- `RPF.Wpf.Skia.Tests`: 197 passed, 0 failed, 0 skipped.
- `RPF.WindowsBase.Tests`: 759 passed, 0 failed, 0 skipped.
- `RPF.Sdk.Tests`: 609 passed, 0 failed, with the existing platform-directed symbolic-link fixture skipped on Windows.

The focused Linux-native closure, built with isolated `/tmp` intermediates under WSL2, passed all 16 `DrawingVisualInkTests` and all 6 `RetainedGeometryRenderingTests`. All TUnit assertions are awaited.

## Compatibility boundary

Path/line geometry, transforms, group opacity, radial/image/visual brushes, `DrawingGroup`, `ContainerVisual`, and advanced mutable pens remain ordinary cross-platform compatibility work. They are not Windows-only.

`D3DImage`, HWND/`VisualTarget` hosting, Direct3D device sharing, Windows shell integration, COM/OLE, and Windows automation remain explicitly Windows-only because they depend on Windows operating-system facilities rather than WPF drawing semantics.
