# VisualBrush raster playback — 22 October 2026

Skia now paints supported live VisualBrush content through its existing visual traversal, without focus adorners or an independent viewport lifetime scope. Source mapping preserves root/child positions and retained DrawingVisual ink. Empty container bounds do not expand child ink to the origin; visibility and local clipping follow the production traversal. See [behavior, budgets and remaining limits](../../visual-brush-rendering.md).

Linux net10.0 builds pass with zero warnings/errors. Seventy-five selected tests pass:

| Test class | Passed |
| --- | ---: |
| VisualBrushRenderingTests | 10 |
| VisualBrushBoundsTests | 4 |
| DrawingBrushRenderingTests | 8 |
| ImageBrushRenderingTests | 5 |
| ImageBrushBitmapTests | 4 |
| DrawingImageRenderingTests | 5 |
| ImageRenderingTests | 7 |
| RgbaImageRenderingTests | 14 |
| MediaVideoRenderingTests | 6 |
| ViewportRetirementRenderingTests | 10 |
| ViewportEarlyRetirementRenderingTests | 1 |
| FocusVisualRenderingTests | 1 |

The fourteen new cases cover mapping/crops, tile mirroring, detached UIElement clipping and opacity, cycles, shared allocation rejection/recovery, generic container and clipped bounds, and direct/nested video rejection. Existing reentrant same-root viewport rendering exposed a guard regression during development; independent root calls now have separate visual paths while brush playback shares its caller's path. The original viewport tests pass without assertion changes. Final receipts accompany this file.

The [scoped declaration audit](surface.json) retains zero missing/extra VisualBrush symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 using the [existing C# auditor](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs). No new public/protected API is introduced. The audit excludes most attributes, recursive annotations, physical owner identity and runtime equivalence.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/VisualBrushRenderingTests/*'
```

Other classes use the same filter structure. Builds were serialized and test processes used separate result directories. Product changes are C#; SDK/settings-only migration is unchanged. This is bounded raster playback, not complete WPF composition equivalence: UIElement bounds retain the existing arranged-size model, complete command-ink/effect/transform bounds remain open, and live viewport/video content is explicitly rejected inside visual tiles. Native working storage and shader references are additional to the tile rasterization budget. Historical inventory totals remain unchanged.
