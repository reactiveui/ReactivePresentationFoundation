# Virtualization cache lengths

`System.Windows.Controls.VirtualizationCacheLength` stores cache lengths before and after a viewport. `VirtualizationCacheLengthConverter` supplies its `TypeConverter`. These value and conversion contracts do not establish a virtualizing panel, item realization, scrolling, layout or rendering implementation.

## Constructing values

```csharp
using System.Windows.Controls;

VirtualizationCacheLength symmetric = new(2);
VirtualizationCacheLength asymmetric = new(1, 3);
// asymmetric.CacheBeforeViewport == 1
// asymmetric.CacheAfterViewport == 3
```

| Construction | Stored components |
| --- | --- |
| `default(VirtualizationCacheLength)` | Both zero |
| `new VirtualizationCacheLength(value)` | Both equal `value` |
| `new VirtualizationCacheLength(before, after)` | Independent before/after values |

Constructors reject NaN with `ArgumentException`, without a parameter name. They accept negative finite values, signed zero and either infinity. Applications needing finite, nonnegative dimensions must validate them themselves. The value contains no unit field; `VirtualizationCacheLengthUnit` is a separate contract.

Equality, typed/boxed `Equals` and the equality operators compare both components exactly using double equality. Positive and negative zero compare equal. Hash codes are implementation behavior and must not be used as persistent identifiers.

## Parsing and formatting

```csharp
using System.ComponentModel;
using System.Globalization;

var converter = TypeDescriptor.GetConverter(typeof(VirtualizationCacheLength));
var symmetric = (VirtualizationCacheLength)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "2")!;
var asymmetric = (VirtualizationCacheLength)converter.ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1,5;2,5")!;
// asymmetric has before 1.5 and after 2.5
```

Text accepts one numeric token for both components, or two tokens for before and after. Whitespace can separate tokens. The list separator is `;` when the numeric decimal separator begins with a comma, otherwise `,`. Leading/trailing whitespace is accepted. Numeric parsing uses the supplied culture; null uses the current culture. No unit suffixes or descriptive names are supported.

Empty/whitespace-only input, malformed numbers and more than two numeric components throw `FormatException`. Leading, repeated or trailing list separators produce `InvalidOperationException` for an empty token. Parsed NaN reaches constructor validation and throws `ArgumentException`. Negative values and infinities remain accepted.

Formatting always emits both components, including symmetric values, using the numeric list separator without added spaces. `ToString()` uses invariant culture, so `new VirtualizationCacheLength(1.5, 2.5).ToString()` is `1.5,2.5`; converter string formatting uses its supplied culture, producing `1,5;2,5` with `fr-FR`.

`CanConvertFrom` advertises string and numeric TypeCodes Decimal, Single, Double, Int16, Int32, Int64, UInt16, UInt32 and UInt64. Byte, SByte and Boolean are not advertised, but direct `ConvertFrom` delegates every non-null non-string source to `Convert.ToDouble`. Those values can therefore convert; enums and other `IConvertible` objects follow their conversion behavior. Numeric conversion supplies the same value to both components. Null is unsupported. A false capability answer does not guarantee a direct conversion call fails.

`CanConvertTo` advertises string and `System.ComponentModel.Design.Serialization.InstanceDescriptor`. `ConvertTo` requires a `VirtualizationCacheLength`; null destination type throws `ArgumentNullException`, and unsupported values or destinations throw `NotSupportedException`. The genuine descriptor observation identifies the `(double, double)` constructor, retains both arguments, reports complete and reconstructs the original pair when invoked.

## Validation boundary

The [dated actual-assembly receipt](validation/virtualization-cache-length-2026-10-17/README.md) records strict comparison of 17 declared public member rows, exact replay of all 1,696 frozen genuine observations (531 returns and 1,165 expected API throws), and whole-file coverage of 75/75 lines and 60/60 branches across both source files. This is a bounded .NET 10 PresentationFramework result with uncommitted XAML dependencies in the actor composition. It is not clean-main, whole-WPF, all-target-framework, Windows-runtime or package acceptance, and establishes no complete virtualization control implementation.

The separate [04:32 UTC hourly regression](validation/hourly-regression-2026-10-17-0432/report.md) records eight consumer and four producer rebuilds, 2,884 passing existing Linux .NET 10 tests and two successful samples against the captured composed source. This operational result does not expand the focused oracle, metadata or coverage scope above.
