# DrawingVisual.Drawing validation — 22 October 2026

The public getter-only property reads the last completed local recording through
VisualTreeHelper.GetDrawing, including its dispatcher check and null result for
empty content. See [behavior](../../drawing-visual-drawing.md).

The integrated Linux net10.0 Presentation build passes with zero warnings/errors.
All 30 selected tests pass: DrawingVisualDrawingTests 4,
VisualTreeHelperDrawingTests 4, DrawingVisualInkTests 16 and RetainedOnRenderTests 6.
They cover transaction snapshots, null/clear, shared resources, independent nodes,
dirty/hidden content and thread rejection. Build/test receipts accompany this file.

The [C# auditor](SurfaceAudit.cs), with [project](Audit.csproj), compares only the
Drawing property and getter against Microsoft.WindowsDesktop.App.Ref 10.0.13.
[Zero missing/extra rows](surface.json) apply to that projection, not to the full
DrawingVisual inheritance graph or other members. Most attributes, recursive
annotations, physical identity and runtime equivalence are excluded.

Text conversion still requires a real GlyphRun/GlyphTypeface foundation. The
[verified prerequisite note](../../glyph-run-prerequisites.md) records reference
hashes and the missing font loading, metrics, outlines and subsetting work without
adding placeholder types. Full WPF parity and historical inventory totals remain
unchanged. Product code is C# and preserves SDK/settings-only WPF migration.
