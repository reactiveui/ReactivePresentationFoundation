# Matrix text conversion

`System.Windows.Media.Matrix.Parse`, `MatrixConverter`, and `MatrixValueSerializer` read six invariant numeric coefficients in `M11, M12, M21, M22, OffsetX, OffsetY` order. The exact token `Identity` (case-sensitive) denotes the identity transform. Formatting returns `Identity` for identity matrices; otherwise it emits the six coefficients in that order.

```csharp
var matrix = Matrix.Parse("1,2,3,4,5,6");
var text = matrix.ToString(CultureInfo.GetCultureInfo("fr-FR")); // "1;2;3;4;5;6"
var fixedText = ((IFormattable)matrix).ToString("F2", CultureInfo.InvariantCulture);
// "1.00,2.00,3.00,4.00,5.00,6.00"
```

Parsing is invariant and does not infer culture from the input. Numeric tokens use `Double.Parse` with its default invariant behavior. Commas or whitespace separate tokens; as a result, a comma cannot be a thousands separator within a number. Formatting uses the current culture for `ToString()`, the supplied provider for `ToString(provider)` and `IFormattable.ToString(format, provider)`, and the converter's culture for converter output. The separator is `;` when the provider's decimal separator begins with a comma, and `,` otherwise. The format string and custom formatter flow through composite formatting. The serializer always uses invariant formatting and parsing.

Malformed token sequences and invalid numbers retain the shared geometry tokenizer's observable exception types, positions, and messages. The parser requires exactly six numbers unless the first token is `Identity`; it rejects missing, empty, extra, or invalid tokens. `MatrixConverter.ConvertFrom` uses invariant parsing even when passed another culture. `MatrixValueSerializer.CanConvertFromString` reports `true` without validating the value, including null; conversion itself rejects null through its `NotSupportedException` path. Unsupported converter inputs use the base converter behavior, and a null destination type to `ConvertTo` throws `ArgumentNullException` for `destinationType`.

On 2026-10-16, the root independently verified the frozen Matrix conversion actor against 1,149 genuine managed observations. The focused runtime checks cover the parser, converter and serializer, including identity handling, culture-sensitive formatting, malformed input and exception diagnostics. Full public/protected metadata for `Matrix`, `MatrixConverter`, and `MatrixValueSerializer` matched the canonical .NET 10.0.13 reference, including attributes and their constructor signatures, interfaces, nullable metadata, flags, and parameter names.

The one unfiltered actual-assembly [Cobertura report](../validation/MatrixConversionParity/records/root-v18-coverage.cobertura.xml) covers the complete changed parser and formatter spans and both complete converter files: 28/28 executable lines and 18/18 branches. The root's independent [validation record](../validation/MatrixConversionParity/README.md) retains the receipts and run identities. This is conversion parity evidence; it does not establish parity for Matrix algebra or native rendering. The reference assembly is a stub whose Matrix `ClassLayout.Size` is 1; the actual managed Matrix runtime occupies 56 bytes. These describe different artifacts and are not a layout-parity claim.
