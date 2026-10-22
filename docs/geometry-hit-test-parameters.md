# GeometryHitTestParameters

The canonical open parameter class now snapshots its geometry into an independent
PathGeometry, normalizes its transform to a MatrixTransform, and returns a cached
frozen geometry from HitGeometry. Null construction throws ArgumentNullException
for `geometry`. Mutating the supplied geometry afterwards does not change the
snapshot or freeze the original. Once published, the frozen snapshot can be read
from another thread; first materialization still uses the internal Freezable's
normal thread rules.

The implementation follows the public construction/getter behavior in
[WPF v10.0.13](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GeometryHitTestParameters.cs).
It does not retain the user's geometry directly. Path/stream curves are preserved;
the preceding line conversion correction also preserves local line coordinates
and separate transforms. Other primitive/combined conversion retains existing
approximation limitations.

The type is a geometry-region snapshot foundation. VisualTreeHelper currently
rejects non-point parameters: geometry traversal, the Visual/DrawingVisual geometry
HitTestCore hooks, clip/transform coordinate stacks, fill/stroke intersection
classification, callback ordering and exception restoration remain outstanding.
No unsupported query is silently treated as a miss. Adding this class does not
close visual-tree geometry hit-testing parity.

See [local validation](validation/geometry-hit-test-parameters-2026-10-22/README.md)
for scoped API checks, Linux tests and an unchanged WPF-reference binary proof.
No new analyzer suppression or public convenience API is introduced.
