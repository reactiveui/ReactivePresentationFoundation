# Vector ImageBrush validation — 22 October 2026

DrawingImage now uses the existing DrawingBrush vector tile path. Source bounds,
viewbox/viewport mapping, group and brush transforms/opacity, live mutations,
resource recursion and allocation recovery are exercised through production Skia
pixel playback. See [behavior and limits](../../image-brush-vector.md).

The Linux net10.0 build passes with zero warnings/errors. The 26 selected tests
pass: ImageBrushVectorTests 9, ImageBrushBitmapTests 4, ImageBrushRenderingTests 5
and DrawingBrushRenderingTests 8. Build and test receipts accompany this file.

No public declarations change. This C# implementation preserves SDK/settings-only
migration and the existing tile budgets. Unsupported drawing composition, raster
sampling limits, native Windows/macOS equivalence and complete WPF parity remain
outside this bounded delivery. Historical inventory counts remain unchanged.

```sh
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/ImageBrushVectorTests/*'
```
