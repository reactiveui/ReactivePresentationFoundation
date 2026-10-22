# LineGeometry conversion to PathGeometry

`PathGeometry.CreateFromGeometry` now converts a line directly into one open,
filled figure and one stroked LineSegment with a non-smooth join. Local endpoint
values remain local; the transform is separate and independently cloned.
Previously conversion flattened and transformed the coordinates into a contour.
Direct construction avoids the flattening pass and its intermediate contour.

The endpoint values are current values, including animation. The primitive path
context in pinned WPF clones a nonidentity transform with `Clone`, so its base
values are copied without its animation clocks. The implementation preserves
that observable distinction rather than applying `CloneCurrentValue` uniformly.
Null input remains null and a zero-length line remains an explicit figure.

Primary source: WPF v10.0.13
[LineGeometry path serialization](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/LineGeometry.cs)
and [path context transform copying](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/PathStreamGeometryContext.cs).

See [local validation](validation/line-path-conversion-2026-10-22/README.md).
Public declarations are unchanged. This section does not close rounded rectangle,
ellipse or combined-geometry conversion, exact curve bounds or general native
geometry equivalence; those retain their existing approximation limitations.
