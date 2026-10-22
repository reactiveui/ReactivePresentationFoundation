# Text collapsing properties

This section adds WPF-compatible carrier types for trailing character and
trailing word ellipsis. Each concrete type retains the supplied width and
constructs a `TextCharacters` run containing U+2026 with the supplied
`TextRunProperties`. Its `Style`, `Symbol`, and `Width` overrides are sealed,
while the concrete classes remain inheritable as in WPF.

`TextCollapsingProperties` describes a collapse request; it does not perform
text layout or collapse a `TextLine`. The repository does not yet provide the
formatter/layout implementation needed to claim that ellipsis fitting works.

The constructors do not validate width. Null or invalid symbol properties are
handled by the existing `TextCharacters` constructor after the width has been
assigned. The test verifies symbol storage through private buffer metadata
without adding public surface.

Source contract checked against dotnet/wpf v10.0.13 files:

- `PresentationCore/System/Windows/Media/textformatting/TextCollapsingProperties.cs`
- `PresentationCore/System/Windows/Media/textformatting/TextTrailingCharacterEllipsis.cs`
- `PresentationCore/System/Windows/Media/textformatting/TextTrailingWordEllipsis.cs`

Public type/member metadata was checked against the repository's pinned
`PresentationCore.ref.cs` reference metadata.

Pinned upstream sources: [base contract](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextCollapsingProperties.cs),
[character ellipsis](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextTrailingCharacterEllipsis.cs),
and [word ellipsis](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextTrailingWordEllipsis.cs).

The only new suppression is SST2323 on the base class: converting WPF's abstract
class to an interface would break protected construction and class inheritance.
See the [local validation receipt](validation/text-collapsing-properties-2026-10-22/README.md)
for the scoped declaration comparison, Linux tests, and unchanged WPF-reference
binary caller checks. These checks do not certify complete formatter behavior.
