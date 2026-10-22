# ArcSegment sweep-direction validation

ArcSegment now accepts only `SweepDirection.Counterclockwise` and
`SweepDirection.Clockwise`. An undefined enum value throws `ArgumentException`
through the constructor, CLR setter or dependency-property setter. A rejected
assignment leaves the effective/local value unchanged and does not notify listeners.
The default remains counterclockwise.

Validation belongs to the dependency-property registration, matching the pinned
[WPF 10.0.13 registration](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/ArcSegment.cs).
It adds no public declarations or analyzer suppressions. See the
[validation receipt](validation/arc-sweep-validation-2026-10-22/README.md).

Native transformed arc conversion and complete geometry equivalence remain open.
