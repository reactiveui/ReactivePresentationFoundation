# ArcSegment empty-size coercion

Assigning `Size.Empty` through the constructor, property setter or dependency
property now produces an effective size of `(0, 0)`. The local value remains
`Size.Empty`, so clearing or replacing the local layer behaves normally. Nonempty
dimensions pass through unchanged. Coercion uses dependency-property metadata and
does not add public members or analyzer suppressions.

This follows the pinned WPF 10.0.13
[coercion implementation](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ArcSegment.cs)
and its [property registration](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/ArcSegment.cs).
The [Linux validation receipt](validation/arc-size-coercion-2026-10-22/README.md)
records the build, tests and scoped declaration comparison.

This correction does not establish complete arc compatibility. Transformed arc
conversion, native floating-point details and broader geometry operations remain
separate work. No Windows runtime comparison is claimed.
