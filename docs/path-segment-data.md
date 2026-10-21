# Managed path segment data

`System.Windows.Media.PathSegment` derives from `Animatable`. The managed data model provides `LineSegment`, `BezierSegment`, `QuadraticBezierSegment`, `ArcSegment`, `PolyLineSegment`, `PolyBezierSegment`, and `PolyQuadraticBezierSegment`, with canonical dependency properties, constructors, and typed clone methods.

`PathSegmentCollection` derives directly from `Animatable` and implements generic and non-generic list access. Collection changes and descendant dependency-property changes propagate through the Freezable ownership graph. Cloning deep-copies segments and point collections. Freezing recursively freezes those values, preventing subsequent edits.

Each poly segment owns a separate default `PointCollection`. Its `Points` property is the XAML content property, so object-element point collections can populate it.

This slice provides the retained segment data model on Linux. Path figures, path geometries, path markup parsing, flattening, bounds, transforms, and rendering integration are not included in this slice. The existing rectangle and ellipse geometry behavior remains available.

Focused checks in `PathSegmentDataTests` cover deep clone independence, descendant change notification, recursive freezing, and arc/stroke constructor values. All three pass on Fedora 45 with strict `net10.0` production and test builds. A declaration audit against Microsoft.WindowsDesktop.App.Ref 10.0.13 matched the nine class owners and class shapes and found no missing or differing accessible method declarations for those types; `PathSegmentCollection` exposes additional notification interfaces.
