# DrawingBrush playback — 22 October 2026

The Skia backend now renders supported live DrawingBrush graphs using the existing drawing walker and shared TileBrush mapping. See [behavior and limits](../../drawing-brush-rendering.md).

Linux net10.0 validation passes with zero build warnings/errors and 43 selected tests: DrawingBrushRenderingTests 8, ImageBrushRenderingTests 5, ImageBrushBitmapTests 4, DrawingImageRenderingTests 5, ImageRenderingTests 7 and RgbaImageRenderingTests 14. Receipts are stored alongside this file. New cases cover nonzero drawing origins, cropping, padding, mirroring, transforms and alpha composition, transparent empty content, cyclic graph rejection, aggregate allocation rejection and successful recovery after failure.

The [scoped declared-symbol comparison](surface.json) retains zero missing/extra symbols for TileBrush, DrawingBrush, ImageBrush and RenderOptions against Microsoft.WindowsDesktop.App.Ref 10.0.13. It uses the existing [C# audit](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs); most attributes, recursive annotations, physical assembly identity and runtime equivalence are outside that audit. No new public declarations are needed for backend playback.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/DrawingBrushRenderingTests/*'
```

Other classes use the same filter structure. Builds were serialized; test processes used separate result directories. Implementation changes are C# and preserve SDK/settings-only migration. Sampling is bounded raster playback, with explicit rejection of unsupported composition, deep/cyclic graphs and excessive nested raster allocation; full WPF rendering/binary parity is not established. Historical inventory totals remain unchanged.
