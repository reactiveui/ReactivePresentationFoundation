# Retained DrawingVisual parity validation

Validated on 2026-10-18 from one shared XAML/C# source tree. The scenario follows the custom visual ownership and visual-layer hit-testing patterns demonstrated by Microsoft's [DrawingVisual](https://github.com/microsoft/WPF-Samples/tree/main/Visual%20Layer/DrawingVisual) and [VisualsHitTesting](https://github.com/microsoft/WPF-Samples/tree/main/Visual%20Layer/VisualsHitTesting) samples, then adds deterministic cross-platform receipts.

## Contract exercised

- three stable `DrawingVisual` children with explicit visual ownership and painter order;
- retained rectangles, rounded rectangles, strokes and current `FormattedText` construction;
- live `SolidColorBrush.Color` and `Opacity` mutation without reopening a drawing;
- live rounded `RectangleGeometry` clips, balanced `PushClip`/`Pop`, and clip mutation invalidation;
- stroke-aware `ContentBounds` and rounded-shape-aware point hits;
- atomic command-list replacement and empty publication while retaining visual identity.

The full scenario resets, mutates the retained brush, replaces the front drawing, clears it, and restores the scene. Every host reported:

```text
Full retained drawing scenario: PASS
baseline=True | live-paint=True | replaced=True | cleared=True | restored=True
```

## Host matrix

| Host | Build | Result | Evidence |
|---|---|---:|---|
| Windows, Microsoft WPF | `RPFBackend=WindowsWpf` | PASS | [windows-wpf.png](windows-wpf.png) |
| Windows, Portable RPF | `RPFBackend=Portable` | PASS | [windows-portable-rpf.png](windows-portable-rpf.png) |
| WSL2, Portable RPF over X11 | `DISPLAY=:0`, Wayland unset | PASS | [wsl-x11.png](wsl-x11.png) |
| WSL2, Portable RPF over native Wayland | `WAYLAND_DISPLAY=wayland-0`, X11 unset | PASS | [wsl-wayland.png](wsl-wayland.png) |

The WSL build used isolated intermediates under `/tmp/rpf-retained-drawing` and completed with zero warnings and zero errors. The freshly built native window library was copied beside the application and matched SHA-256 `7a762c95dc58cfe534b873c3da8f8a4a8bb2fb13e7e4f303c8cb718f1391649a` at both locations.

Windows builds also completed with zero warnings and zero errors. The serial regression gates passed 2,009/2,009 `RPF.Presentation.Tests` and 179/179 `RPF.Wpf.Skia.Tests` using TUnit. `RectangleGeometry` reached 37/37 covered lines and 4/4 covered branches.

## Defects resolved

Portable retained visuals previously used layout bounds for content queries and pointer picking, so zero-layout `DrawingVisual` content could not be selected. Retained commands now publish stroke-aware content bounds and shape-aware ink regions, and platform picking uses those regions.

The canonical WPF `DrawingContext.PushClip(Geometry)` path and current pixels-per-DIP `FormattedText` constructor were absent. `Geometry`/`RectangleGeometry`, live geometry subscriptions, rounded Skia clipping and the constructor overload now cover the shared scenario. Rounded clip corners affect both pixels and hit testing.

Aggregate Skia text-blob bounds included advance-only whitespace and therefore overstated retained text ink. Ink measurement now unions the positioned native bounds of each shaped glyph, preserving fallback and complex shaping while making whitespace correctly publish no ink or hit region.

The recently added project-runtime-identity bootstrap rebuilt a task DLL after MSBuild had loaded it, producing repeatable Windows file-lock failures in multi-project builds. The explicit fallback build now runs only when the helper assembly is absent; normal `ProjectReference` graph construction remains authoritative.

## Compatibility boundary

Primitive rectangle and ellipse geometry are covered by the later [primitive geometry parity record](../primitive-geometry-parity-2026-10-18/README.md). Path/line geometry, transforms, group opacity, radial/image/visual brushes, `DrawingGroup`, `ContainerVisual` and advanced pens remain ordinary Portable RPF compatibility work. They are not classified as Windows-only.

`D3DImage`, HWND/`VisualTarget` hosting, Direct3D device sharing, Windows shell integration, COM/OLE and Windows automation integrations depend on Windows platform facilities and are documented as Windows-only.
