# FontSizeConverter

`System.Windows.FontSizeConverter` is a public, inheritable `TypeConverter` in `PresentationFramework`, with a public parameterless constructor and four conversion overrides. Its public declaration matches the canonical Windows Desktop 10.0.13 reference, including parameter names, flags and nullable metadata. The declaration has no nullable annotations on these members.

## Input and culture

String conversion returns a boxed `double` in device independent pixels. Input is trimmed; `Auto` is case insensitive and becomes NaN. Otherwise these optional suffixes are case insensitive:

| Suffix | Scale |
| --- | --- |
| none or `px` | 1 |
| `in` | 96 |
| `cm` | 96 / 2.54 |
| `pt` | 96 / 72 |

The numeric portion accepts floating point syntax and group separators using the supplied culture; null culture uses the current culture. For example, `12,5pt` in `fr-FR` produces `16.666666666666664`. Empty or whitespace-only input returns zero, as does a bare supported suffix. Ordinary numeric whitespace may separate the number and suffix, as in `12 pt`; nonbreaking whitespace follows the numeric parser and culture. Unsupported suffixes such as `mm`, `pc`, `em` and `dip`, star notation, malformed numbers and `Auto px` throw `FormatException` with a message referring to conversion to `Length`.

Finite negative values and negative zero are retained. `Auto`, numeric NaN and culture-recognized NaN text are accepted. Infinity text is culture dependent: invariant `Infinity` succeeds, while `fr-FR` recognizes `∞` instead. Numeric overflow and unit scaling can produce infinity; very small magnitudes can underflow to zero. This converter imposes no font-size range check and does not validate assignment to a font-size property. String output formats NaN using the culture's numeric symbol, rather than restoring `Auto`.

`CanConvertFrom` advertises exactly `string`, `int`, `float` and `double`. Direct calls preserve an unusual framework behavior: boxed `double` succeeds, but boxed `int` and `float` throw `InvalidCastException` because they are unboxed as `double`. Other non-null inputs return null, including other numeric types, enums, `InstanceDescriptor` and custom `IConvertible` implementations. Null input throws `NotSupportedException`. Capability discovery therefore does not guarantee a successful conversion.

## Output and capability discovery

`CanConvertTo` advertises exactly `string` and `InstanceDescriptor`. Direct `ConvertTo` first rejects a null destination with `ArgumentNullException` naming `destinationType`, then unboxes its value as `double`. A null value throws `NullReferenceException`; other boxed types throw `InvalidCastException`, including boxed integers and floats.

For a boxed `double`, string output uses the supplied culture, or the current culture when it is null, without adding a unit suffix. Direct conversion also supports `int`, `float` and `double`, although `CanConvertTo` returns false for all three. Integer conversion truncates finite fractional values toward zero. Non-finite and out-of-range numeric conversions follow the runtime's numeric cast behavior; the retained .NET 10 probes record NaN to `int` as zero and positive infinity as `int.MaxValue`. These observations do not establish a cross-runtime numeric-cast guarantee.

`InstanceDescriptor` conversion throws `NotSupportedException` even though it is advertised. Other destinations also throw `NotSupportedException` after the value has been unboxed. The supplied `ITypeDescriptorContext` is not accessed.

## Validation boundary

The [retained evidence](../validation/FontSizeConverter/README.md) compares 2,714 public behavior rows with genuine managed Windows Desktop 10.0.12 WPF, checks the declaration against the canonical 10.0.13 reference, and executes an unchanged caller compiled against that reference. Agent and independent root focused runs each pass 1/1 tests, covering 38/38 executable converter lines and 40/40 branches (100% each). The scope is this converter's managed public behavior and declaration; it does not establish native text rendering or property validation parity. Genuine framework behavior was obtained through public probes, without inspecting its implementation bodies.
