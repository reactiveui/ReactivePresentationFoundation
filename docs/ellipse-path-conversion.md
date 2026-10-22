# EllipseGeometry conversion to PathGeometry

CreateFromGeometry now emits WPF's four cubic quarters as one twelve-control-point
PolyBezierSegment in a closed, filled figure. The segment is stroked with smooth
joins, begins at the rightmost point, and follows the pinned path-stream order.
Absolute radii support asymmetric, negative and zero-axis input without replacing
curves with sampled lines. Local coordinates remain local and the nonidentity
transform is independently cloned.

Current animated center/radius values become unanimated path coordinates. The
primitive path context's transform uses base-value Clone semantics, as with the
line/rectangle corrections. Subsequent source or transform mutations do not
change the converted path, which remains mutable.

The [WPF v10.0.13 ellipse source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/EllipseGeometry.cs)
defines control points; the
[path context](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/PathStreamGeometryContext.cs)
groups adjacent cubic commands. Direct construction avoids the flattening pass.
No performance equality with native WPF is claimed.

[Local validation](validation/ellipse-path-conversion-2026-10-22/README.md) includes
all control points, animation/copy cases, unchanged WPF-reference binary execution,
and pixel comparisons against an independently built native cubic path for fill
and clipping. These Linux checks do not certify Windows/macOS equivalence,
exact general curve bounds, widening, boolean geometry or 100% WPF parity.
