# DependencyPropertyConverter

`System.Windows.Markup.DependencyPropertyConverter` supports qualified property names and direct dependency-property identity conversion. Its public sealed shape, implicit public constructor and four overrides match the canonical WPF v10.0.0 contract within this scope.

`ConvertFrom` requires a context, then a non-null source. A `DependencyProperty` source returns the same identity. String conversion trims the whole string, splits at the last dot, resolves the owner through the real `IXamlTypeResolver`, and looks up the registered property through `DependencyProperty.FromName`. It does not inspect CLR fields. Resolver exceptions propagate; a missing resolver produces the canonical `NullReferenceException`. An unknown registered name uses the base conversion exception helper.

`CanConvertFrom` advertises `string` and `byte[]`, following canonical capability metadata. Byte-array execution remains unsupported. `CanConvertTo` returns false; `ConvertTo` uses the canonical base exception helper, including `NullReferenceException` for a null destination type.

BAML decoding, unqualified names, resolver-null ambient fallback and target-name/template/style resolution remain unsupported. No ambient service-call or unsupported-path message parity is claimed. Converter discovery through a `TypeConverterAttribute` on `DependencyProperty` is a separate pending change and is absent from this accepted actor. Initializer ordering and style execution are not certified here.

The [sealed evidence dossier](validation/dependency-property-converter-qualified-2026-10-17/README.md) records five passing focused tests, a passing official-reference caller executed against the six-assembly RPF closure, complete measured converter coverage (19/19 executable lines and 12/12 branches), and matching metadata with 175 rejected leaf mutations. Runtime evidence is .NET 10.0.13 only. Strict framework/facade compilation succeeded for net8.0, net9.0, net10.0 and net11.0; these build receipts do not establish runtime parity on four frameworks.
