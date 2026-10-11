# Text run contracts

`System.Windows.Media.TextFormatting.TextRun` and `TextRunProperties` are the
abstract managed extension points for supplying text and its character-level
formatting data. Applications can derive from them to expose buffers and
properties from their own text stores.

`TextRun` requires implementations to provide a `CharacterBufferReference`, a
character `Length`, and the associated `TextRunProperties`. The properties
contract requires a typeface, rendering and hinting em sizes, text decorations,
foreground and background brushes, culture, and text effects. Its optional
virtual values default to `BaselineAlignment.Baseline`, `null` typography
properties, and `null` number substitution.

`PixelsPerDip` is mutable and currently initializes to the portable `1.0` fallback,
corresponding to 96 DPI. WPF obtains this initial value from cached desktop DPI;
native desktop-scale initialization remains parity work. Callers can supply their
actual scale through the canonical property. These types provide data contracts;
they do not include a
text formatter or rendering implementation.

[Desktop-DPI prerequisites](text-source-dpi-prerequisites.md) record the remaining
initialization gap and the existing Rust/native scale sources.

The API shape and default virtual behavior follow .NET WPF v10.0.13
[`TextRun.cs`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextRun.cs)
and
[`TextRunProperties.cs`](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextRunProperties.cs),
licensed to the .NET Foundation under the MIT license.
