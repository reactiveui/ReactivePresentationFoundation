# Tile brush compatibility — 22 October 2026

The managed TileBrush, ImageBrush and DrawingBrush declarations and the updated RenderOptions declaration have no missing or extra accessible declared symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 in [the scoped audit](surface.json). The comparison uses the [existing C# audit](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs); it excludes most attributes, recursive annotations, physical assembly identity and runtime equivalence. Separate reflection tests verify the three RenderOptions TileBrush browsing annotations.

The Linux net10.0 presentation build passes with zero warnings and errors. Eighteen selected presentation tests pass: TileBrush 5, content brushes 4, XAML consumption 1, caching metadata 3 and existing RenderOptions 5.

The Skia build also passes with zero warnings and errors. Thirty-five selected pixel/decoding tests pass: ImageBrush rendering 5, ImageBrush encoded bitmap handling 4, existing DrawingImage rendering 5, image rendering/decoding 7 and RGBA rendering 14. Source allocations and intermediate tile dimensions are bounded; frozen images use weak identity caching while live brush settings are sampled per paint. Transparent pixels are checked by alpha because premultiplied storage does not preserve invisible RGB channels.

The following [VisualBrush section](../../visual-brush.md) also has [zero scoped declaration differences](visual-brush-surface.json). Its four tests pass, bringing the selected total to 57. The rebuilt presentation tests pass with zero warnings and errors. Core sources were rebuilt through the presentation project graph, followed by a test-only build after test diagnostics were corrected. VisualBrush retains content, typed cloning, freezing restrictions and managed bounds; automatic detached layout, full outer-space bounds equivalence and visual-brush renderer integration remain open. One method-scoped SST1181 suppression preserves WPF's declared protected OnPropertyChanged override.

See [TileBrush](../../tile-brushes.md), [content brush contracts](../../image-drawing-brushes.md) and [raster ImageBrush playback](../../image-brush-rendering.md) for behavior and limits. SDK/settings-only migration is unchanged. These scoped additions do not establish complete WPF API, binary or rendering parity, and do not revise historical inventory totals.

Reproduction:

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/TileBrushTests/*'
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/ImageBrushRenderingTests/*'
```

Run the other test classes named in the receipts with the same filter structure. Builds were serialized to avoid shared output races; independent test processes used separate results directories. All implementation additions are C#; no platform-native gap requiring Rust was introduced by these managed brush resources.
