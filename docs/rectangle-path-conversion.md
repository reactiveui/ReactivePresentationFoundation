# RectangleGeometry conversion to PathGeometry

CreateFromGeometry now constructs rectangle path data directly instead of
flattening it into a transformed approximation. A square rectangle produces one
closed, filled figure with a three-point PolyLineSegment. A rounded rectangle
produces four cubic BezierSegments interleaved with three LineSegments; closure
supplies the final straight edge. All segments are stroked with non-smooth joins.

Both radii must be nonzero to select rounding. Absolute radii clamp independently
to half the rectangle width and height; either zero axis selects the square
path. Empty rectangles have no figures. Local coordinates remain local and a
nonidentity transform is cloned separately, following WPF's primitive path
context. Current rectangle/radius values supply coordinates; transform cloning
retains the source context's base-value behavior.

The [pinned WPF source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/RectangleGeometry.cs)
defines the point ordering and radius policy; the
[path context](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/PathStreamGeometryContext.cs)
groups consecutive square lines into one poly segment. Direct construction avoids
an intermediate flattening pass. No performance-equality claim is made.

See [local validation](validation/rectangle-path-conversion-2026-10-22/README.md).
Public declarations are unchanged. Other conversion, exact curve bounds, widening,
boolean geometry and native platform equivalence remain separate work.
