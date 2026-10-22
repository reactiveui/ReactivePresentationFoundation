# BitmapCacheBrush Skia validation — 22 October 2026

The new renderer normalizes local source ink, bypasses target root renderer state,
maps cached pixels to zero-anchored destination dimensions and repeats the image.
Explicit/target/default resolution, rounded padding and shared brush allocation and
recursion guards follow the documented [behavior and limits](../../bitmap-cache-brush-rendering.md).
Disabled scales skip lazy bounds/render callbacks. Ordinary visual playback shares
the factored content walker without changing root clipping/opacity behavior.

The Linux net10.0 build passes with zero warnings/errors. All 86 selected tests
pass: BitmapCacheBrushRenderingTests 21, MediaVideoRenderingTests 8,
ViewportRetirementRenderingTests 10, ViewportEarlyRetirementRenderingTests 1,
VisualBrushRenderingTests 10, VisualBrushLiveFrameTests 3,
DrawingBrushRenderingTests 8, ImageBrushVectorTests 9, ImageBrushBitmapTests 4,
VisualBrushInkBoundsTests 7 and DrawingImageRenderingTests 5. Build and test receipts
accompany this file. A subsequent section adds cache-specific live-frame fixtures.

New pixel cases cover source/destination origin rules, repeat, root versus child
properties, fallback/explicit settings, positive/disabled/nonfinite scales, live
resource mutations, fractional edge padding and recovery after cycles, depth and
allocation rejection. These are actual Skia raster tests; they do not establish
native Windows compositor, GPU, decoder or macOS equivalence.

Product changes are C#, with no public/protected declaration or assembly identity
changes. Hidden root replay, native DPI/filtering, snapping/ClearType and persistent
cache invalidation remain open. SDK/settings-only migration and historical
inventory totals are unchanged; complete WPF API/runtime parity is not claimed.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/BitmapCacheBrushRenderingTests/*'
```
