# Poly-segment point collection defaults

PolyLineSegment, PolyBezierSegment and PolyQuadraticBezierSegment now obtain Points
from RPF's existing Freezable default-value pipeline. Their parameterless
constructors leave the local value unset. Each mutable owner receives an independent
mutable collection when needed; mutating it promotes that same collection to a
local value. Clearing restores an empty default. Explicit local null remains
distinct from an untouched default and survives cloning.

All three registrations share one frozen empty PointCollection prototype. This
avoids creating an eagerly assigned local collection during construction and
matches the factory pattern in the pinned WPF 10.0.13 registrations:
[PolyLineSegment](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/PolyLineSegment.cs),
[PolyBezierSegment](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/PolyBezierSegment.cs),
[PolyQuadraticBezierSegment](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/PolyQuadraticBezierSegment.cs).
No new public surface, analyzer suppression or SDK migration requirement is added.
No performance ratio is claimed.

See the [Linux validation receipt](validation/poly-segment-defaults-2026-10-22/README.md).
Nullable annotations, arbitrary curve operations and full geometry/platform parity
remain separate work; source/reference checks do not execute native Windows WPF.
