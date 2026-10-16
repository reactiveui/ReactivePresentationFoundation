# Vector text conversion

`System.Windows.Vector.Parse`, `VectorConverter`, and `VectorValueSerializer` read two invariant numeric components. Formatting can use a culture or an `IFormatProvider`.

```csharp
var vector = Vector.Parse("1.25,-2.5");
var text = vector.ToString(CultureInfo.GetCultureInfo("fr-FR")); // "1,25;-2,5"
var fixedText = ((IFormattable)vector).ToString("F2", CultureInfo.InvariantCulture);
// "1.25,-2.50"
```

Input permits a comma, whitespace, or whitespace around a comma between components. Unicode whitespace is accepted. Numeric tokens use `Double.Parse` with floating point and thousands styles: signs, exponents, NaN, and infinities follow its invariant behavior. A comma remains a component separator, so it cannot serve as a thousands separator inside an invariant token. Hexadecimal and underscore numeric notation are rejected.

Parsing does not infer the culture from the text. `VectorConverter.ConvertFrom` uses invariant input even when passed `fr-FR`; localized output is therefore not necessarily valid converter input. `VectorValueSerializer` both reads and writes invariant text for XAML.

Missing components, empty tokens, repeated commas, trailing commas, and extra components throw `InvalidOperationException`. Invalid numeric tokens throw `FormatException`. Validation order is observable: separators following a token are checked before that token is converted, then components are converted in order, and finally remaining input is rejected. Consequently `"a,"` reports an empty token, while `"a,b"` reports an invalid first number. Diagnostics retain the input and the tokenizer's character position, for example `"1,,2"` reports position 3 and `"1,2,3"` reports extra data at position 4.

Although the canonical signatures have no nullable annotations, null remains an observable input. `Vector.Parse(null)` reports premature string termination. The converter and serializer reject null through their conversion exception paths (`NotSupportedException`), while `VectorValueSerializer.CanConvertFromString` returns true even for null or invalid text. A capability query does not validate the input.

`ToString()` uses the current culture. `ToString(provider)` and explicit `IFormattable.ToString(format, provider)` use the supplied provider, with null falling back to current culture. The list separator is `;` when the provider's decimal separator starts with a comma, and `,` otherwise. Numeric format strings and custom formatters flow through composite formatting, including its formatting of the separator argument. Converter output uses its supplied `CultureInfo`; serializer output always uses invariant culture. `VectorConverter.ConvertTo` rejects a null destination type with `ArgumentNullException` naming `destinationType`; unsupported conversions use the base converter behavior.

The internal `ReadToken` and `RequireEnd` helpers also support `Point`, `Size`, and `Rect`. Their presence here does not establish those families' conversion parity; each has its own validation evidence.

On 2026-10-16, the root independently verified the frozen geometry v15 actor: one focused test matched all 1,427 genuine managed WindowsBase observations, including bit patterns of parsed components and exception types, parameter names, and messages. Full public/protected declarations for `Vector`, its converter, and its serializer matched canonical .NET 10.0.13 reference metadata, including attribute constructor overloads, nullable metadata, interfaces, method/parameter flags, and the explicit `IFormattable` parameter name `provider`.

One unfiltered actual-assembly [Cobertura report, retained as gzip XML](../validation/VectorConversionParity/records/root-v15/coverage.cobertura.xml.gz) covered 48/48 executable lines and 42/42 branches across the complete changed Vector parser/formatter spans and the entire unchanged converter and serializer files. The independent [root run transcript](../validation/VectorConversionParity/records/root-v15/run.log.gz) and [receipts](../validation/VectorConversionParity/records/root-v15/) retain the accepted evidence. These are bounded conversion results, not a new audit of Vector algebra or native Windows rendering. See the [validation record](../validation/VectorConversionParity/README.md) for identities, reproducibility, and preserved baseline failures.
