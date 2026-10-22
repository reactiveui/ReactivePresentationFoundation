# Text control runs

The text control-run data carriers mirror the public WPF contracts for
`TextEndOfLine`, `TextEndOfParagraph`, `TextEndOfSegment`, and `TextHidden`.
They provide a positive character count and the corresponding properties
reference where the WPF API accepts one. Each run reports a default
`CharacterBufferReference`; segment and hidden runs report null properties.

`TextEndOfLine` accepts null properties. When properties are supplied, its
constructor validates that `Typeface` is non-null after validating the
character count. `TextEndOfParagraph` forwards both constructor forms to
`TextEndOfLine` and declares no additional property slots. The three getters
on `TextEndOfLine`, `TextEndOfSegment`, and `TextHidden` are sealed overrides.

These types carry the WPF data contract only. They do not provide a formatter,
paragraph layout, rendering, or hidden-content processing service.

The API declarations and constructor behavior were checked against the
`dotnet/wpf` v10.0.13 sources for
[`TextEndOfLine`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextEndOfLine.cs),
[`TextEndOfParagraph`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextEndOfParagraph.cs),
[`TextEndOfSegment`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextEndOfSegment.cs),
and [`TextHidden`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextHidden.cs).

The [Linux validation receipt](validation/text-control-runs-2026-10-22/README.md)
records declaration, runtime and unchanged WPF-library checks.
