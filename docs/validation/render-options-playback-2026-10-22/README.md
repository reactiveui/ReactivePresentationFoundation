# Rendering options, video drawings and playback — 22 October 2026

RenderOptions, TextOptions and VideoDrawing have no missing or extra accessible declarations against Microsoft.WindowsDesktop.App.Ref 10.0.13 under the scoped Roslyn comparison (`types.txt`, `api-surface.json`). TextOptions is in PresentationFramework; its hinting property retains the Core internal owner identity. The comparison covers declared public/protected members, bases, explicit interfaces, parameter names/defaults and member shape. It excludes most custom attributes, recursive nullable annotations, physical assembly binding and runtime equivalence. The probe is available in [symbol-pointer validation](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs).

The presentation and Skia test projects build with zero warnings and errors on Linux x64 using SDK 11.0.100-rc.2.26504.105, targeting net10.0. Full builds used `dotnet build tests/<project> -f net10.0 --no-restore -v:q`; the final Skia test-only change also passed with `-p:BuildProjectReferences=false`. Build receipts and assembly hashes are included. Ordinary analyzer findings were fixed; no suppressions were added for this delivery.

All 47 selected tests passed without skips:

| Test class | Passed | Receipt |
| --- | ---: | --- |
| RenderOptionsTests | 5 | render-options-tests.txt |
| TextOptionsTests | 5 | text-options-tests.txt |
| RenderTextOptionsXamlTests | 1 | xaml-tests.txt |
| VideoDrawingTests | 3 | video-tests.txt |
| DrawingGroupTests | 4 | group-tests.txt |
| DrawingImageRenderingTests (Skia) | 5 | drawing-pixel-tests.txt |
| RgbaImageRenderingTests (Skia) | 14 | rgba-tests.txt |
| ImageRenderingTests (Skia) | 7 | image-tests.txt |
| ImageSourceConversionTests (Skia) | 3 | conversion-tests.txt |

Each built test executable used `--treenode-filter '/*/*/<class>/*' --progress off --no-ansi` and a separate temporary results directory. Pixel tests cover source-bounds mapping, live resource reads, nested vector/raster images, transforms, clipping, composited opacity, cycle rejection and restored canvas state. Alpha composition permits one channel quantization step while requiring overlap and non-overlap pixels to match exactly. Video resource tests use closed players and require no hardware/provider.

See [render options](../../render-options.md), [text options](../../text-options.md), [video drawings](../../video-drawings.md) and [drawing-image playback](../../drawing-image-rendering.md). Backend consumption of rendering/text preferences, RenderOptions TileBrush browsing attributes, automatic invalidation of every retained graph, masks/guidelines/effects, complete text/glyph drawings, native media and arbitrary prebuilt WPF binary compatibility remain open. These are scoped source/API and Linux behavior checks, not complete WPF platform parity. Historical frozen inventory totals and SDK/settings-only migration are unchanged.
