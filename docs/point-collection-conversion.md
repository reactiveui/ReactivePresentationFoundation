# Point collection conversion

`System.Windows.Media.PointCollectionConverter` converts text to `PointCollection` and formats a collection as text. `PointCollection` advertises the converter through `TypeConverterAttribute`, so `TypeDescriptor.GetConverter(typeof(PointCollection))` discovers it.

```csharp
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

var converter = TypeDescriptor.GetConverter(typeof(PointCollection));
var points = (PointCollection)converter.ConvertFromInvariantString("1,2 3,4");
var text = (string)converter.ConvertTo(null, CultureInfo.InvariantCulture,
    points, typeof(string));
```

String input delegates to the existing `PointCollection.Parse`; the supplied culture does not change parsing. String output for a `PointCollection` delegates to its existing `ToString(culture)`. Use invariant culture when a stable interchange representation is needed. This converter does not change or certify the underlying collection's parsing grammar, separators, overflow handling, or full WPF collection behavior.

`CanConvertFrom` recognizes strings and otherwise uses `TypeConverter` behavior. `CanConvertTo` recognizes strings and otherwise uses that same base behavior. Null input throws the converter's standard conversion exception; non-string input, unsupported destinations, and values that are not point collections use base conversion behavior. Callers should handle conversion failures when reading untrusted text.

The implementation follows the existing `Int32CollectionConverter` pattern; its MIT attribution is retained. Validation established the five-member declared public metadata contract, three focused product tests, and 100% of reported executable lines and branches in the converter. A caller compiled against genuine reference assemblies was replayed unchanged against the product. Genuine native execution failed during `DirectWriteForwarder` initialization because `api-ms-win-crt-heap-l1-1-0.dll` was unavailable. Native behavioral parity remains **HOLD**; these product checks are not genuine semantic goldens.

See the [validation record](validation/point-collection-conversion-2026-10-17/README.md) for frozen evidence and its limits.
