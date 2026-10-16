# Rich text font weight parsing

Rich XAML loaded through `TextRange.Load(stream, DataFormats.Xaml)` now reads `FontWeight` with `FontWeightConverter.ConvertFromInvariantString`. This replaces the partial name switch in `RichXamlCodec.ReadFontFace`; the serializer is unchanged. Values emitted by `TextRange.Save`, including `ExtraLight`, `ExtraBold`, and `ExtraBlack`, can be loaded again.

The reader accepts all 16 converter names, case insensitively: `Thin`, `ExtraLight`, `UltraLight`, `Light`, `Normal`, `Regular`, `Medium`, `DemiBold`, `SemiBold`, `Bold`, `ExtraBold`, `UltraBold`, `Black`, `Heavy`, `ExtraBlack`, and `UltraBlack`. It also accepts every OpenType integer weight from 1 through 999. Alias serialization uses canonical names: for example, `UltraLight`, `UltraBold`, and `UltraBlack` save as `ExtraLight`, `ExtraBold`, and `ExtraBlack` respectively.

Numeric parsing is invariant even when the current and default thread cultures define custom signs. Integer whitespace, leading zeroes, and `+451` are accepted. Name whitespace and malformed numbers raise `FormatException`. Parsed integers outside 1–999 raise exactly `ArgumentOutOfRangeException`, with `ParamName` equal to `weightValue` and the parsed integer as `ActualValue`. A failed load leaves the existing document text unchanged.

Weights specified on `FlowDocument`, `Paragraph`, and `Run` follow the existing inheritance and override behavior. The property remains `TextElement.FontWeightProperty`, owned by `TextElement`, with property type `FontWeight`. HTML loading of CSS numeric weights 200, 800, and 950 also survives conversion through rich XAML and a subsequent XAML save/load round trip.

## Validation and limits

The final focused run and an independent root rerun each passed **8/8 tests** against the frozen actor at `artifacts/font-values-composed-v8/actor`. They use real public `TextRange.Load` and `Save` calls, cover all aliases and all 999 valid numeric values, and verify the error, culture, HTML, and property behaviors above. Before launch, the evidence runner independently binds expected assembly paths, MVIDs, and hashes; the runtime test checks PresentationFramework, PresentationCore, WindowsBase, and the caller. Post-collection hashes confirm restoration of all recorded inputs.

The independent root coverage gate passed on the final unfiltered report: **1/1 changed executable line (100%)**, at `RichXamlCodec.cs:313`; there are **0 reported branches (N/A)** on that assignment. This is coverage of the changed assignment, not whole-codec coverage. Strict producer builds passed with zero warnings and errors: PresentationCore in **40.28 seconds**, PresentationFramework in **72.10 seconds**.

This is a regression fix to this repository's rich text codec, supported by product execution. These tests do not compare the codec with a genuine WPF behavior oracle. The separate [FontWeight value validation guide](../validation/FontWeightValueParity/README.md) records provenance for the public MIT-licensed WPF v10.0.0 value-type guidance; that source guidance does not establish genuine runtime parity for this codec.

See the [focused validation guide](../validation/RichXamlFontWeightParsing/README.md) for acceptance records, historical attempts, and replay instructions.
