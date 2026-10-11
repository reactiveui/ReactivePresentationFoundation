# Shape compatibility

RPF supplies the WPF `System.Windows.Shapes` family, including `Line`, `Polygon`, and `Polyline`, using managed C# geometry. These types use the existing SDK/settings migration and require no platform-specific application changes.

Line endpoints expose dependency properties and `LengthConverter` metadata with finite coordinate validation. Polygon and Polyline expose mutable, per-instance Points collections, FillRule validation, and closed/open path geometry respectively. Their public contracts follow the pinned Windows Desktop reference API.

Shape stroke resources preserve thickness, caps, joins, miter limits, dash arrays, and offsets in retained drawing commands. A cached Pen is invalidated by scalar or collection changes. RenderedGeometry returns a current-value clone. An unset Path uses Geometry.Empty.

Mutable Freezable metadata defaults on ordinary DependencyObject instances are created lazily. Reading a default does not create a local value; mutation promotes it through the property pipeline. Weak change listeners avoid retaining an otherwise unreachable owner. Assignment and clearing retire stale defaults.

This section does not establish complete WPF behavioral or binary compatibility. Degenerate/nonfinite layout extremes, advanced geometry stroke algorithms, platform services, and the wider WPF surface still require further parity work. Existing Windows-only COM/ActiveX dependencies cannot be made portable by these geometry changes.

Focused tests cover endpoint validation, polygon/polyline path construction, independent defaults, promotion and retirement, retained pen settings, and pen cache invalidation. See the accompanying validation record for results on Linux.

## Generic shape layout

Path, Line, Polygon, Polyline and custom defining geometries now apply Fill, Uniform and UniformToFill mapping during arrangement. The calculation reserves outline thickness, maps the geometry bounding origin to the stroke margin, and handles a zero-width or zero-height geometry without an invalid aspect ratio. Unbounded axes retain a natural scale. RenderedGeometry composes the defining transform before the layout matrix and returns an independent current-value copy.

Stretch.None preserves source coordinates and measures nonnegative right/bottom render bounds, including the stroke. This corrects the former blanket stroke-thickness floor for an origin-centered zero-size custom geometry. Rectangle and Ellipse use render-size-defined bounds with an unscaled outline inset; their default Stretch is the canonical Fill. Rectangle radii expose LengthConverter metadata, and Shape exposes canonical localization metadata.

These changes do not certify all degenerate/nonfinite cases or native differential equivalence. Generic stroke bounds still inherit the managed geometry engine's documented cap/dash limitations.

## Rectangle and Ellipse layout

Both specialized shapes now cache arranged bounds inside half the stroke thickness. Fill uses the independently allocated axes, Uniform uses the fitting square, UniformToFill uses the covering square, and None retains a zero-size defining geometry at the stroke margin. GeometryTransform stays identity, so outline thickness and rounded rectangle corner radii remain unscaled.

Natural measurement is the stroke footprint. UniformToFill measurement uses square constraints, selecting the finite axis when the other is unbounded and retaining natural size when both are unbounded. Framework explicit dimensions continue to apply through the existing size-constraint pipeline.

Thirteen specialized shape checks cover these bounds, measurement and corner rules; pixel tests distinguish the full inside outline from the former half-outside outline for both rectangles and ellipses. Broader framework layout and geometry-engine limits remain as described above.
