# LengthConverter

`System.Windows.LengthConverter` in `PresentationFramework` converts absolute lengths to `double` values in device independent pixels and formats `double` values as strings. It is a public, unsealed `TypeConverter` with a public parameterless constructor and four public overrides: `CanConvertFrom`, `CanConvertTo`, `ConvertFrom` and `ConvertTo`.

## Parsing and formatting

String conversion trims leading and trailing whitespace, recognizes `Auto` without regard to case as `double.NaN`, and parses numbers using the supplied culture. A null culture uses the current culture. The supported case insensitive suffixes are:

| Suffix | Scale to device independent pixels |
| --- | --- |
| none or `px` | 1 |
| `in` | 96 |
| `cm` | 96 / 2.54 |
| `pt` | 96 / 72 |

Empty or whitespace only input, and a suffix without a number such as `in`, produce zero. Numeric parsing accepts floating point notation and culture specific grouping. Unsupported units such as `mm`, `em` and `*` produce `FormatException`. Special numeric values follow the numeric parser and culture; the retained matrix records the exact results and error messages.

For example, `ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "12,5pt")` returns `16.666666666666664`. Formatting `12.5d` with that culture returns `"12,5"`. Formatting any `double.NaN` returns `"Auto"`.

`CanConvertFrom` advertises strings and the numeric type codes for `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double` and `decimal`. Enum types follow their underlying type code. This capability query is narrower than direct `ConvertFrom`: nonstring values go through `Convert.ToDouble`, so bytes, Booleans, enums and a suitable custom `IConvertible` can convert even when their type is not advertised. The supplied culture is passed to that conversion. Null input raises the converter's unsupported conversion exception.

`CanConvertTo` advertises `string` and `InstanceDescriptor`, independently of the value. Direct `ConvertTo` requires a boxed `double`; other value types are unsupported. A null destination type raises `ArgumentNullException` for `destinationType`. Neither conversion reads the descriptor context in the covered public matrix.

For `InstanceDescriptor`, the observed WPF contract is unusual: `MemberInfo` is null, `IsComplete` is true, and `Arguments` contains the input `double`. The public oracle calls `Invoke()` and observes null. This descriptor does not establish callable reconstruction of the numeric value.

## Compatibility evidence and limits

The [validation record](../validation/LengthConverter/README.md) compares the actual product DLL against 5,645 public observations from genuine PresentationFramework 10.0.12, checks the declaration against the canonical Microsoft.WindowsDesktop.App.Ref 10.0.13 metadata, and executes an unchanged caller compiled against that reference assembly. The actual product and independent root collections each pass one focused matrix test and cover all 33 reported executable lines and 32 reported branches in `LengthConverter.cs`.

This evidence covers the converter's public calls and metadata on the recorded runtime configuration. It does not establish XAML parsing, binding integration, layout behavior, or native WPF execution.
