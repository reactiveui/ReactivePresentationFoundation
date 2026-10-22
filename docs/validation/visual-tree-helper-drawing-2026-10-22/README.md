# VisualTreeHelper.GetDrawing validation — 22 October 2026

The canonical query converts completed local DrawingVisual/UIElement recordings
without rendering, layout or descendant traversal. Empty and base visuals return
null. Mutable drawing nodes are new; supported referenced resources retain their
identities. Hidden/dirty elements expose the last completed snapshot. See
[supported commands and limits](../../visual-tree-helper-drawing.md).

The integrated Linux net10.0 Presentation build passes with zero warnings/errors.
All 26 selected tests pass: VisualTreeHelperDrawingTests 4, DrawingVisualInkTests 16
and RetainedOnRenderTests 6. Tests cover null/empty, collection isolation, shared
geometry/brush/clip identities, hidden/dirty callback counts and thread rejection.
Build and test receipts accompany this file.

The [scoped metadata comparison](surface.json) reports zero missing/extra symbols
for the GetDrawing and CacheMode projections and full selected brush declarations
against WPF reference pack 10.0.13, using the adjacent
[C# auditor](../ui-element-cache-mode-2026-10-22/SurfaceAudit.cs). It excludes most
attributes, recursive annotations, physical identity and runtime equivalence.
Neither VisualTreeHelper nor UIElement is certified complete. Text and RPF
visual/viewport command conversion remain unsupported; complete WPF/platform parity
and frozen inventory totals are unchanged. Product changes use C# and preserve
SDK/settings-only migration.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/VisualTreeHelperDrawingTests/*'
```
