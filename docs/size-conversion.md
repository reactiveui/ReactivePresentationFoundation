# Size parsing and conversion

`Size.Parse`, `SizeConverter`, and `SizeValueSerializer` use invariant numeric input. The converter's culture argument affects output, while the serializer always emits invariant text. `Size.ToString(IFormatProvider provider)` and the explicit `IFormattable.ToString(string format, IFormatProvider provider)` support numeric formatting; an empty size formats as `Empty`.

Parsing accepts two nonnegative dimensions or the case-sensitive `Empty` token. The parser shares `Vector.ReadToken` and `Vector.RequireEnd`, including their whitespace, separator, missing-token and extra-token errors. After reading both numeric dimensions, it checks negative dimensions before rejecting trailing input. For example, `-1,2,3` reports the negative-dimension `ArgumentException`; `Empty,1` reports trailing input. NaN and positive infinity remain valid dimensions. The focused oracle also checks exception types, messages, parameter names, invalid converter inputs, null destinations, serializer null handling and culture behavior.

The converter and serializer declarations match the canonical .NET 10 WPF reference contract, including their constructors, complete declared public/protected members, flags, parameter names and oblivious nullable metadata. `Size`'s converter and serializer attributes use the `Type` constructor overloads. The explicit formatting parameter is named `provider`, matching canonical metadata.

RPF retains `Size.Deconstruct(out double width, out double height)` for source compatibility. The full value-type declaration audit therefore reports a difference. Converter/serializer declaration parity and the parsing/formatting coverage below do not establish exact parity for the entire `Size` type.

## Frozen validation evidence

The independent root review dated 2026-10-16 used the composed v15 actor. Its [retained records](../validation/SizeConversionParity/records/root-final/) show:

- Three focused tests passed, comparing all 848 genuine public WindowsBase observations exactly through a canonical typed caller.
- One unfiltered actual-DLL Cobertura collection covered 21/21 executable lines and 18/18 branches in the complete changed `Size.Parse` and explicit `IFormattable` spans, plus both complete existing converter files.
- Converter/serializer metadata comparison passed. The separate full declaration comparison retains the `Deconstruct` difference.
- An independent C# launcher bound original and runner-copy SHA-256 values, MVIDs and paths before collection; runtime tests checked loaded paths/MVIDs, and the restoration receipt verified exact original and runner DLL/PDB/caller hashes afterward.

The [validation README](../validation/SizeConversionParity/README.md) records the actor/source/caller identity, replay procedure and historical failures. These are portable managed observations on Linux. They do not establish Windows rendering, native integration, every target framework, or complete WPF/`Size` parity.
