# Int32Collection conversion

`System.Windows.Media.Int32CollectionConverter` and `System.Windows.Media.Converters.Int32CollectionValueSerializer` provide text conversion for the existing `Int32Collection`. The collection's `TypeConverter` and `ValueSerializer` attributes enable public discovery.

```csharp
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;

var converter = TypeDescriptor.GetConverter(typeof(Int32Collection));
var values = (Int32Collection)converter.ConvertFrom(
    null, CultureInfo.InvariantCulture, "1, -2 3")!;
var text = (string)converter.ConvertTo(
    null, CultureInfo.InvariantCulture, values, typeof(string))!;
// text == "1 -2 3"

var serializer = ValueSerializer.GetSerializerFor(typeof(Int32Collection))!;
var serialized = serializer.ConvertToString(values, null);
// serialized == "1 -2 3"
```

The converter advertises string input/output in addition to inherited `TypeConverter` capabilities. String input delegates to `Int32Collection.Parse`: ordinary signed decimal integers use invariant culture, independent of the supplied converter culture. Each parse returns a fresh mutable collection. Invalid integer text and values outside Int32 bounds propagate format and overflow failures. Empty input produces an empty collection.

Converter string output delegates to the existing collection formatter using the supplied culture; a null culture follows current-culture numeric formatting. Values are separated by spaces. The serializer always advertises string input, advertises string output only for an `Int32Collection`, parses through the same collection parser and formats with `en-US`. Capability methods do not validate the entire input: a positive capability answer does not guarantee parsing succeeds.

Unsupported converter inputs and destinations follow `TypeConverter` behavior, including inherited `InstanceDescriptor` invocation. Null converter input is unsupported; a null destination type follows base validation. The serializer delegates null input and unsupported output values to `ValueSerializer`. These paths preserve their base failures without calling application context services. Discovery and ordinary conversion do not require an application context.

## Validation boundary

The [17 October 2026 record](validation/int32-collection-conversion-2026-10-17/README.md) retains a strict actual PresentationCore .NET 10 build, exact comparison of ten declared metadata member rows without owner exemptions, and ten source-guided invariant cases inside **one** passing unfiltered TUnit test. Both whole new files achieve 16/16 lines and 16/16 branches together, with every paired PE/PDB executable start line represented. The two existing-collection discovery attributes are declaration-only and receive N/A executable coverage.

**Genuine behavior parity remains on HOLD.** All thirteen genuine availability probes were blocked by native PresentationCore initialization; the full genuine entrypoint failed before a behavior matrix. Those loader failures are not expected API exceptions or behavioral goldens. Source guidance comes from licensed dotnet/wpf v10.0.0 files; strict declaration authority comes from WindowsDesktop 10.0.13 metadata.

The existing parser uses `Split(RemoveEmptyEntries)`, unlike upstream `TokenizerHelper`. Malformed separators and Unicode-whitespace compatibility are outside the accepted invariants. Formatting, Freezable access, mutation, enumeration and context dependencies remain bounded by the tested paths; this work does not establish complete collection, XAML loader, all-framework, Windows-runtime or package parity.
