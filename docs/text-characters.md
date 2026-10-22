# TextCharacters

`TextCharacters` is a `TextRun` implementation that holds a character buffer reference, a positive character count, and the shared `TextRunProperties` instance. Its array, string, and unsafe pointer constructors retain their backing storage through `CharacterBufferReference`; they do not copy characters. The caller remains responsible for keeping unmanaged storage valid for the run's lifetime.

Construction first creates the requested buffer reference, so invalid array or string offsets fail there. It then rejects a nonpositive length, null properties, a null `Typeface`, a null `CultureInfo`, and a nonpositive `FontRenderingEmSize`, in that order. It does not check whether the run length fits in the remaining buffer. Positive infinity and NaN rendering sizes pass the canonical nonpositive comparison, and `FontHintingEmSize` is not validated.

The class only represents the text run contract. It does not provide text shaping or layout services.

The public nonsealed class and its sealed getter overrides match WPF 10.0.13.
The pointer constructor retains its `CLSCompliant(false)` metadata. Implementation
and validation follow the pinned
[WPF TextCharacters source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextCharacters.cs).
See the [Linux validation receipt](validation/text-characters-2026-10-22/README.md).
