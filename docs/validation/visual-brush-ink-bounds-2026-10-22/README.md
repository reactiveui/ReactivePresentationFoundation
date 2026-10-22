# VisualBrush command-ink bounds — 22 October 2026

VisualTreeHelper's existing 2D content/descendant queries and VisualBrush's protected content-bounds hook now use command ink rather than arranged rectangles. The brush hook includes root clipping and offset; descendant queries exclude those root properties. Skia consumes the same descendant calculation, avoiding separate subtree semantics. See [implementation behavior and remaining limits](../../visual-brush-bounds.md).

Transient DrawingContext capture reuses retained-command ink measurement without creating a temporary DrawingVisual or subscribing to brush, geometry, video or visual events. Active paths include embedded visual commands and unwind after failure. Children already embedded by commands are not unioned a second time outside their drawing clip.

Linux net10.0 builds pass with zero warnings/errors. Sixty-nine selected tests pass: seven VisualBrushInkBoundsTests, three VisualBrushEmbeddedBoundsTests, four existing VisualBrushBoundsTests, and 55 Core tests (DrawingVisualInkTests 16, VisualBrushTests 4, ContentBrushTests 4, TileBrushTests 5, Viewport3DTests 10, VisualBrushLayoutTests 10, VisualBrushNativeRootTests 6). Receipts accompany this file. The last test-only Skia build follows product compilation through the project graph.

The [scoped VisualBrush declaration audit](surface.json) retains zero missing/extra symbols against Microsoft.WindowsDesktop.App.Ref 10.0.13 using the [existing C# auditor](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs). Existing public signatures are preserved; no signing changes or public helper APIs were added. The audit excludes most attributes, recursive annotations, physical owner identity and runtime equivalence.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet build tests/RPF.Wpf.Skia.Tests -f net10.0 --no-restore
dotnet tests/RPF.Wpf.Skia.Tests/bin/Debug/net10.0/RPF.Wpf.Skia.Tests.dll --treenode-filter '/*/*/VisualBrushInkBoundsTests/*'
```

Other classes use the same filter structure. Builds were serialized. All product changes are C# and preserve SDK/settings-only migration. This improves available geometric bounds; it does not supply WPF's complete retained OnRender model, hidden-content retention, arbitrary visual transforms/effects or every MIL zero-area render-bounds distinction. Historical inventory totals remain unchanged.
