# Line and ellipse command validation — 22 October 2026

The static and animated DrawLine/DrawEllipse overloads record real geometry and
typed clocks. Generated value geometry is isolated in drawing queries; unanimated
geometry is frozen, while animated copies keep live clocks. Calls without paint
skip geometry/clock work. See [behavior and limits](../../drawing-primitives.md).

Integrated Linux net10.0 builds pass with zero warnings/errors. All 60 selected
tests pass: DrawingPrimitiveCommandsTests 5, DrawingVisualInkTests 16,
DrawingGroupTests 4, VisualTreeHelperDrawingTests 4 and DrawDrawingTests 3;
DrawingPrimitiveRenderingTests 2, BitmapCacheBrushRenderingTests 21 and
BitmapCacheBrushHiddenRootTests 5. Receipts accompany this file. Tests verify null
and closed ordering, negative radii, resource identity, frozen isolated snapshots,
real point/double clocks, stopping/restoring base values, incompatible-clock atomic
recording and actual line/ellipse/animated Skia pixels.

The adjacent [callable projection](../draw-drawing-2026-10-22/callable-projection.json)
verifies parameter names/types/order and defaults for these four overloads and
DrawDrawing, while deliberately normalizing abstract flags. Its
[raw declaration report](../draw-drawing-2026-10-22/context-surface-debt.json) keeps
the abstract-slot, class hierarchy, constructor/disposal and other differences
explicit. This is not full DrawingContext API parity. Most attributes, recursive
annotations, physical identity and native runtime behavior remain outside this
comparison. Exact native clock-error timing and geometry backend precision are
not certified.

The sole new suppression permits WPF's canonical eight-parameter ellipse overload.
Product changes are C# and preserve SDK/settings-only WPF migration; historical
inventory totals are unchanged.
