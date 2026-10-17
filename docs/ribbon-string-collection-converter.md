# Ribbon StringCollectionConverter

`System.Windows.Controls.Ribbon.StringCollectionConverter` converts delimited text to and from `System.Collections.Specialized.StringCollection`. This computational converter does not implement Ribbon controls, layout, rendering or native Windows integration.

```csharp
using System.Collections.Specialized;
using System.Globalization;
using System.Windows.Controls.Ribbon;

var converter = new StringCollectionConverter();
var values = (StringCollection)converter.ConvertFromInvariantString("alpha, beta,,gamma")!;
string text = (string)converter.ConvertTo(null, CultureInfo.InvariantCulture, values, typeof(string))!;
// "alpha, beta,,gamma": per-entry spaces and empty entries are preserved.
```

Input text is trimmed once as a whole. Empty or whitespace-only text returns null. Nonempty text is split on the first character of the supplied culture's `TextInfo.ListSeparator`; a null culture uses comma. Individual entries are not trimmed, and consecutive or edge delimiters preserve empty entries. There is no quoting or escaping grammar. A custom multicharacter separator uses only its first character. An empty culture separator throws `IndexOutOfRangeException` for nonempty input; whitespace-only input still returns null.

String output joins the collection with that same single-character separator. An empty collection produces an empty string; null entries contribute empty text. Output does not trim or escape entries. Consequently strings containing a delimiter do not have a general round-trip guarantee. An empty culture separator throws even for an empty collection.

`CanConvertFrom` and `CanConvertTo` explicitly support strings and otherwise defer to `TypeConverter`. Unsupported value or destination combinations also defer to the base converter. `ConvertTo` first rejects null `value`, then null `destinationType`, with `ArgumentNullException` and those parameter names. Null input to `ConvertFrom` follows the base converter's unsupported-conversion behavior.

The [validation record](validation/ribbon-string-collection-converter-2026-10-17/README.md) retains raw exact metadata agreement with genuine WindowsDesktop 10.0.13, rejection of all 175 scalar metadata mutations, one focused test and whole-file coverage of 26/26 executable lines and 20/20 branches. A genuine-reference-compiled caller binds to the frozen replacement actor and executes the same scenarios. This is converter-only evidence; no full Ribbon control parity or execution of Windows WPF is claimed.
