# Live viewport/video frames in visual tiles — 22 October 2026

VisualBrush playback now borrows the active SkiaVisualRenderer, including its explicit viewport provider and current outer-root ownership scope. The ambient renderer restores in finally across failures and reentrant renders. Tiles do not establish their own viewport roots or add focus adorners. Direct VideoDrawCommand and nested VideoDrawing/DrawingImage playback use the existing independently acquired frame-copy lease path. See [behavior](../../visual-tile-live-frames.md).

Linux net10.0 builds pass with zero warnings/errors. Forty selected tests pass: VisualBrushLiveFrameTests 3, MediaVideoRenderingTests 8 (including two new direct/nested visual-tile cases), VisualBrushRenderingTests 10, DrawingBrushRenderingTests 8, ViewportRetirementRenderingTests 10 and ViewportEarlyRetirementRenderingTests 1. Receipts accompany this file. The final test-only build follows product compilation through the project graph.

Tests use actual Skia pixel playback with bounded fixture-native frame buffers and the managed viewport/media event and ownership protocols. They prove pixels, alpha, lease return, source closure, omission retirement, failed-tile recovery and reentrant same-root generation fencing. They do not certify a hardware GPU driver, external decoder, or macOS compositor. Unopened-video tests now check transparent output; the new media fixture cases verify real supplied video pixels rather than merely removing the old rejection assertion.

The [scoped VisualBrush declaration audit](surface.json) retains zero missing/extra symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 using the [existing C# auditor](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs). No public API or signing changes are introduced. Most attributes, recursive annotations, physical identity and runtime equivalence remain outside that comparison.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/VisualBrushLiveFrameTests/*'
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/MediaVideoRenderingTests/*'
```

Other selected classes use the same filter structure. Product changes use C# and preserve SDK/settings-only migration, existing Rust/native frame-provider contracts and raster budgets. Bounds, visual effects, retained OnRender and platform/binary compatibility limits remain as documented in the bounds and rendering deliveries. Historical inventory totals are unchanged.
