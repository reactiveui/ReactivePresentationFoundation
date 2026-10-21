# Managed path geometry

`System.Windows.Media.PathSegment` derives from `Animatable`. The managed data model provides `LineSegment`, `BezierSegment`, `QuadraticBezierSegment`, `ArcSegment`, `PolyLineSegment`, `PolyBezierSegment`, and `PolyQuadraticBezierSegment`, with WPF dependency properties, constructors, and typed clone methods.

`PathSegmentCollection` and `PathFigureCollection` derive directly from `Animatable` and implement generic and nongeneric list access. Descendant dependency-property changes propagate through the Freezable ownership graph. Cloning deep-copies segments and point collections; freezing recursively freezes those values. The collections expose the WPF interface shape without additional public notification interfaces.

Each poly segment owns a separate default `PointCollection`. Its `Points` property is the XAML content property. `PathFigure` joins segments with start-point, fill, and closure state. Figure collections support path text parsing and culture-aware formatting.

The [geometry implementation](geometry-compatibility.md) extends this model with line, path, stream, grouped and combined geometries; transforms; adaptive flattening; fill/stroke queries; area and polygon operations; and portable rendering. See that note for the validation scope and remaining differences from WPF's native geometry engine.

The earlier three focused `PathSegmentDataTests` covered deep clone independence, descendant notification, recursive freezing, and arc/stroke constructor values. New figure, primitive, composite, pen, operation and raster tests extend that coverage. The historical [API expansion receipt](api-expansion-2026-10-21.md) remains a record of its earlier source revision rather than a current whole-product parity count.
