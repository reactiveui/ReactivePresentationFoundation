# Ink geometry

Behaviour ported from dotnet/wpf v11.0.0 `MS/internal/Ink/StrokeNodeEnumerator.cs`, `StrokeNode.cs`, `StrokeNodeData.cs`, `StrokeNodeOperations.cs`, `StrokeNodeOperations2.cs`, `EllipticalNodeOperations.cs`, `StrokeRenderer.cs`, `ErasingStroke.cs`, `Lasso.cs`, `Quad.cs`, `ContourSegment.cs`, `Bezier.cs`, `CuspData.cs`, `StylusShape.cs`, and from `System/Windows/Ink/Stroke.cs`, `Stroke2.cs`, `StrokeCollection2.cs`, `IncrementalHitTester.cs`.

## What works

- Stroke nodes: every stylus point of a stroke is a node with the position of the point and a pressure scale of `1.5 * pressure + 0.25` (one when the attributes ignore pressure). The tip is the vertices of the `StylusShape` (a rectangle with its rotation, or the twelve Bezier control points of an ellipse), scaled by the pressure and turned by `StylusTipTransform`.
- Connecting quads: two neighbouring nodes are joined by the quad between the tangents of their tips (`StrokeNodeOperations.GetConnectingQuad` for polygons, the circle tangents of `EllipticalNodeOperations` for ellipses, with the tip turned into a circle first). A quad is empty when one tip covers the other.
- Bounds: `Stroke.GetBounds` is the union of the bounds of the nodes, scaled by pressure and turned by the tip transform. It is cached and invalidated by the same changes as the geometry.
- Geometry: `Stroke.GetGeometry` is one frozen `StreamGeometry` with the non-zero fill rule. It holds the contour of the first two and last two nodes and of every node where the stroke turns or changes size, and one ribbon figure through all connecting quads. The result is cached per stroke and rebuilt when the stylus points, the size, the tip, the tip transform or the drawing flags change.
- Highlighters: `IsHighlighter` strokes are drawn with the opacity 0.5 and a solid colour, as upstream; the geometry is the same as for other strokes.
- `FitToCurve`: `Stroke.GetBezierStylusPoints` runs upstream's `CuspData` and `Bezier` (cusp detection, tangent links, parabola, line and least squares segments), flattens the curve with the tolerance of the tip, and gives the new points a pressure and additional data that are interpolated along the length of the stroke. Geometry, bounds and hit tests of a stroke with `FitToCurve` use the fitted points.
- Hit testing with the real tip: `Stroke.HitTest(Point)`, `HitTest(Point, double)`, `HitTest(IEnumerable<Point>, StylusShape)` and `StrokeCollection.HitTest` build the nodes of the eraser path and test the contour of each node of the stroke against the connecting quads and tips (`StrokeNodeOperations.HitTest`, `EllipticalNodeOperations.HitTest`). A rectangular tip is a rectangle, an elliptical tip an ellipse, with their rotation and pressure.
- Percentages: `Stroke.HitTest(Rect, int)` and `HitTest(IEnumerable<Point>, int)`, and the same methods of `StrokeCollection`, weigh each stylus point by half the length of the segments on both sides (half the diagonal of the tip at the ends) and require the share of the weight inside the lasso or bounds, with upstream's tolerance of 0.0001. A lasso is closed like upstream's `SingleLoopLasso`, which stops at the first self-intersection.
- `Stroke.Transform` moves the positions of the stylus points only, so pressure and every additional property are kept; with `applyToStylusTip` the linear part is multiplied into `StylusTipTransform` and one `Invalidated` is raised for the whole change. A matrix that is not invertible, or has a NaN or infinite member, throws `ArgumentException`.
- Invalidation: replacing the drawing attributes or the stylus points raises `Invalidated` and `PropertyChanged` ("DrawingAttributes", "StylusPoints") every time, as upstream does, and changes to attributes that do not affect the geometry (colour, highlighter flag) leave the cached geometry in place.
- `StrokeCollection.Draw` draws highlighter strokes of the same colour together at half opacity under the solid strokes.

## What does not

- Erasing and clipping are still point based: `Stroke.GetEraseResult` and `GetClipResult` and the `StrokeCollection` overloads cut a stroke between stylus points (a point is removed when its tip touches the eraser, or lies outside the lasso), not at fractional indices inside a segment. Upstream's `StrokeFIndices`, `StrokeIntersection`, `ErasingStroke.EraseTest`, `Lasso.HitTest` and `CutTest` are not ported, so the new end points are not interpolated and `IncrementalStrokeHitTester` reports whole strokes with the point-based erase result.
- The incremental lasso hit tester still tests every stroke again for each batch of points.
- The geometry builder follows upstream's path for strokes with a transformed tip and uses it for every tip. Upstream's `CalcGeometryAndBounds` has a second path for plain tips that merges nodes by their overlap and draws the ends of segments as arcs; RPF draws the same area, the union of the node contours and the connecting quads, with Bezier contours instead of arcs.
- Dynamic rendering (`StrokeAlgorithms.IncrementalGeometry`) builds the geometry of the new points together with the last point that was drawn, so each batch costs in proportion to its own length.

## For a later optimisation pass

No benchmark was written or run for this batch. The entry points to measure are `Stroke.GetGeometry` and `GetBounds` (with and without `FitToCurve`, 1,000 points), `Stroke.HitTest(Point, double)`, `HitTest(IEnumerable<Point>, int)` and `HitTest(Rect, int)`, `Stroke.GetEraseResult`, and `StrokeAlgorithms.IncrementalGeometry` (called by dynamic rendering for every batch of points). Known allocations: the contour segments of a hit test are enumerated through `IEnumerable<ContourSegment>` iterators, and `IncrementalGeometry` allocates a collection and a geometry per batch.

Verified on Linux. Not verified on Windows or macOS.
