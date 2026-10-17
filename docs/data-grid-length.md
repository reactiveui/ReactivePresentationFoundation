# Data grid lengths

`System.Windows.Controls.DataGridLength` is a value type for fixed, automatic, content-based and proportional lengths. `DataGridLengthConverter` supplies its `TypeConverter`. These contracts do not establish a DataGrid control, column layout, virtualization or rendering implementation.

## Constructing values

```csharp
using System.Windows.Controls;

DataGridLength fixedWidth = new(120); // also: DataGridLength fixedWidth = 120d;
DataGridLength proportional = new(2, DataGridLengthUnitType.Star);
DataGridLength measured = new(120, DataGridLengthUnitType.Pixel, 150, 110);
```

| Unit | Meaning of `Value` | Two-argument constructor measurements |
| --- | --- | --- |
| `Auto` (0) | Always reports 1 | `DesiredValue` and `DisplayValue` are NaN |
| `Pixel` (1) | Device independent pixels | Both equal the supplied value |
| `SizeToCells` (2) | Retains the supplied value | Both NaN |
| `SizeToHeader` (3) | Retains the supplied value | Both NaN |
| `Star` (4) | Proportional weight | Both NaN |

`DesiredValue` and `DisplayValue` are independent stored measurements; the four-argument constructor does not calculate or reconcile them. All constructors reject NaN and either infinity for `value`, reject invalid unit enum values, and reject infinities for either measurement with `ArgumentException` and the relevant parameter name. Measurements may be NaN. Negative finite values and weights are accepted; callers needing nonnegative dimensions must validate them themselves. Auto validates the supplied value before normalizing it to 1.

`default(DataGridLength)` has unit Auto, reports value 1, and has zero desired/display measurements. It equals `DataGridLength.Auto`, whose measurements are also zero. `new DataGridLength(1, DataGridLengthUnitType.Auto)` has NaN measurements and does **not** equal that static value. The static `SizeToCells` and `SizeToHeader` values likewise have value 1 and zero measurements, unlike their two-argument constructor forms.

Equality compares unit, value and both measurements exactly, treating paired NaN measurements as equal. It is not approximate layout equality. Formatting omits measurements, so equal text does not imply equal values. Hash codes are implementation behavior, not a persistent identifier.

## Parsing and formatting

```csharp
using System.ComponentModel;
using System.Globalization;

var converter = TypeDescriptor.GetConverter(typeof(DataGridLength));
var weight = (DataGridLength)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "2*")!;
var width = (DataGridLength)converter.ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1,5in")!;
// width.Value == 144, width.UnitType == DataGridLengthUnitType.Pixel
```

Text is trimmed; descriptive names and suffixes are case insensitive. `Auto`, `SizeToCells`, `SizeToHeader`, `*` and numeric star weights are supported. Plain numbers use Pixel units. Physical suffixes `in`, `cm` and `pt` scale by 96, 96/2.54 and 96/72 respectively. Numeric parsing uses the supplied culture; null uses the current culture. `ToString()` uses invariant culture, whereas converter string formatting uses its supplied culture. Output is `Auto`, `SizeToCells`, `SizeToHeader`, a number for Pixel, or a number followed by `*`; a star weight sufficiently close to 1 formats as `*`.

Preserved parsing quirks matter when validating user input: the bare string `px` becomes Pixel 1, but `12px` fails with `FormatException`; bare `in`, `cm`, `pt`, empty text and whitespace become Pixel 0. `SizeToCells` matches a whole descriptive token; `SizeToHeader` is processed as a suffix and can take a numeric prefix. Textual NaN reaches constructor validation and throws `ArgumentException`; numeric NaN supplied directly to the converter becomes Auto with NaN measurements. Infinities supplied directly produce `NotSupportedException`; infinity parsed from text reaches constructor validation. Malformed numeric text throws `FormatException`. Do not use successful parsing as application-level dimension validation.

`CanConvertFrom` advertises string plus numeric TypeCodes Decimal, Single, Double, Int16, Int32, Int64, UInt16, UInt32, UInt64 and Byte. It does not advertise SByte or Boolean, although direct `ConvertFrom` delegates any non-null non-string object to `Convert.ToDouble`: those values can still convert. Enum TypeCodes can also advertise numeric support. Other objects may convert through `IConvertible` or throw its conversion exception. A false capability answer is therefore not a promise that a direct conversion call fails. Null is unsupported.

`CanConvertTo` advertises string and `System.ComponentModel.Design.Serialization.InstanceDescriptor`. `ConvertTo` requires a `DataGridLength`; null destination type throws `ArgumentNullException`, and unsupported values/destinations throw `NotSupportedException`. The instance descriptor invokes the **two-argument** `(double, DataGridLengthUnitType)` constructor. It retains value and unit but loses explicit desired/display measurements; it is not a full four-field serialization format.

## Validation boundary

The [dated actual-assembly receipt](validation/data-grid-length-2026-10-17/README.md) records strict comparison of [39 public member rows](validation/data-grid-length-2026-10-17/member-inventory.md), exact replay of 10,784 frozen genuine observations and full coverage of both new source files. The genuine matrix has no platform-blocked rows. Separate source-guided formatting assertions extend coverage without becoming genuine-runtime oracle observations. This is a bounded .NET 10 PresentationFramework result, not whole-WPF, all-target-framework or clean-main acceptance.

The separate [04:32 UTC hourly regression](validation/hourly-regression-2026-10-17-0432/report.md) records eight consumer and four producer rebuilds, 2,884 passing existing Linux .NET 10 tests and two successful samples against the captured composed source. This operational result does not expand the focused oracle, metadata or coverage scope above.
