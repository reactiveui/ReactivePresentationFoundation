# Geometry figure assembly

`PathGeometry.AddGeometry` and `CreateFromGeometry(GeometryGroup)` collect retained
figures without flattening path, stream, line, ellipse or rectangle leaves.
Transforms compose from each leaf towards the outer group. The destination path's
transform and fill rule remain unchanged when appending; group conversion adopts
the outer group's fill rule and bakes its transforms into the collected figures.

The identity case preserves WPF's sharing behavior: appending an identity path
shares its figures, and mutating those figures affects both paths. Nonidentity
paths produce new figures and segments. Direct `CreateFromGeometry(PathGeometry)`
continues to clone current values. Stream conversions materialize independent
figures even when their combined transform is identity. Figure fill/closure flags and segment stroke
and smooth-join flags survive conversion. Transformed polysegments below WPF's
minimum point count are skipped without advancing the source-space endpoint.

Ellipse leaves expand into four individual smooth cubic segments. Rounded
rectangles retain their seven smooth cubic/line segments; square rectangles use
a polyline and figure closure. These collection representations intentionally
differ from the separate direct primitive conversion routes.

Transformed arcs use a C# port of WPF's native `ArcToBezier`, including float input
and affine-matrix narrowing, relative-radius cutoff, radius correction, circle
center selection and one-to-four cubic pieces. The tangent-distance calculation
uses double precision, as in WPF. Intermediate cubic joins are smooth; the final
join uses the source flag. Endpoints that coincide after float narrowing produce
no segment. Identity paths keep their original `ArcSegment` objects.

The source authority is WPF v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`: managed `Geometry`, `GeometryGroup`,
`PathGeometry`, `PathFigure`, primitive and segment collectors, and native
`WpfGfx/core/geometry/utils.cpp` and `WpfGfx/core/uce/geometry_api.cpp`.

There are explicit limits to this section. In the native zero-radius line branch,
`ArcToBezier` does not write its output point, while its wrapper reads that
uninitialized storage. Managed stack initialization does not initialize the
wrapper's separate native buffer. RPF deterministically uses the narrowed and
transformed endpoint, following the intended line behavior and the native
serialized-path route; this is not a claim to reproduce undefined memory contents.
Stream command coalescing and writer publication are documented in
[stream geometry compatibility](stream-geometry-compatibility.md); native byte
serialization remains separate compatibility work. Platform math libraries may differ in the last bits of trigonometric results; no
Windows execution oracle was run. Boolean/custom geometry leaves retain the
existing flattening fallback. Native Boolean operations, general geometry bounds,
length calculations and full rendering parity remain separate work.

Local Linux validation passed 101 managed geometry cases and six portable Skia
rendering cases, including two new pixel checks for converted ellipse/arc groups.
The 22 new managed cases cover nested transforms, primitive segment packaging,
identity sharing, independent transformed figures, polysegment thresholds,
native arc controls/counts/precision, defaults and change notifications. Strict
builds completed with zero warnings and errors. The bounded declared API audit
for `PathFigure` and `PathGeometry` still reports no missing or extra declarations.
Receipts and exact scope are recorded in
a dated validation record, since removed from the tree and kept in Git history.
