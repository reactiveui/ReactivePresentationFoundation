# Figure lengths

`System.Windows.FigureLength`, `FigureUnitType`, and `FigureLengthConverter` are managed value and conversion APIs in `PresentationFramework`. They describe a figure size; the evidence here establishes their public managed contracts, without establishing document layout or rendering integration.

## Units and values

`FigureUnitType` has `Int32` storage and the canonical literal values below. `new FigureLength(pixels)` selects `Pixel`.

| Unit | Value | Meaning | Accepted constructor range |
| --- | ---: | --- | --- |
| `Auto` | 0 | Automatic sizing | Any finite, nonnegative input; `Value` becomes 1 |
| `Pixel` | 1 | Device independent pixels, 1/96 inch | 0 through 1,000,000 inclusive |
| `Column` | 2 | Text columns, including fractional columns | 0 through 1,000 inclusive |
| `Content` | 3 | Fraction of the content area | 0 through 1 inclusive |
| `Page` | 4 | Fraction of the page | 0 through 1 inclusive |

`default(FigureLength)` is `Auto` with `Value == 1`. `FigureUnitType` and the `IsAbsolute`, `IsAuto`, `IsColumn`, `IsContent`, and `IsPage` properties expose the selected unit. `IsAbsolute` means `Pixel`.

Validation order is observable: NaN, either infinity, negative value, invalid unit, then the unit's upper bound. NaN and infinity throw `ArgumentException` without a parameter name. Negative values throw `ArgumentOutOfRangeException` whose `ParamName` is the literal text `'value' parameter cannot be negative.` Invalid enum values throw `ArgumentException` without a parameter name; upper-bound failures throw `ArgumentOutOfRangeException` naming `value`. Negative zero is accepted. `Auto` still rejects invalid numeric input before normalizing its public value.

Equality compares the exact numeric `Value` and unit, through typed/object `Equals`, `IEquatable<FigureLength>`, and `==`/`!=`. Different units remain different even when their numeric values match. The hash follows the observed integer truncation of the stored value plus unit; it need not distinguish unequal fractional sizes. `ToString()` uses invariant conversion.

## Conversion

`FigureLengthConverter` is a public, unsealed `TypeConverter`. It ignores the supplied descriptor context. Strings are trimmed and suffix matching is case insensitive. `Auto` is accepted by itself. Bare numbers mean pixels; recognized suffixes are `px`, `in`, `cm`, `pt`, `Column`, `Columns`, `Content`, and `Page`. Physical units scale by 96 pixels/inch, 96/2.54 pixels/cm, and 96/72 pixels/point before constructor validation. A bare `Column`, `Columns`, `Content`, or `Page` means one unit. Bare physical suffixes such as `px` fail numeric parsing. `*`, `mm`, `pc`, `em`, `dip`, and plural `pages`/`contents` are unsupported.

Numeric parsing and converter string output use the supplied culture; null uses the current culture. The oracle covers invariant, `fr-FR`, `de-DE`, null culture, and a changed current culture. For example, a null-culture conversion under `fr-FR` parses `0,5 Content` and emits `1,5` for 1.5 pixels, while `FigureLength.ToString()` emits `1.5`. Output is `Auto`, an unsuffixed pixel number, or a number followed by ` Column`, ` Content`, or ` Page`.

Capability queries and direct calls have distinct behavior. `CanConvertFrom` advertises strings and the numeric type-code range `Int16` through `Decimal`; it reports false for byte, sbyte, bool, and char. Direct `ConvertFrom` nevertheless accepts byte/sbyte and bool through `IConvertible.ToDouble`, and accepts a custom `IConvertible` with the supplied culture provider. Char, DateTime, and DBNull conversion throw `InvalidCastException`; a plain object fails the `IConvertible` cast. Null conversion throws `NotSupportedException`. String parsing failures retain the framework numeric exceptions, and parsed or converted values then undergo the constructor checks above.

`CanConvertTo` advertises only string and `InstanceDescriptor`. A descriptor identifies `FigureLength(double, FigureUnitType)`, is complete, and contains the public `Value` and unit; invocation recreates an equal value, including `Auto` with arguments `(1, Auto)`. A null destination type throws `ArgumentNullException` before checking the value. Unsupported destinations and values throw `NotSupportedException`.

## Public declaration and layout compatibility

The canonical contract is the 10.0.13 reference assembly. `FigureLength` is a public sequential, sealed value type implementing `IEquatable<FigureLength>`, without readonly-struct metadata. Its `TypeConverterAttribute` uses the `Type` constructor with `FigureLengthConverter`, matching both the reference and runtime metadata. The earlier string-constructor implementation had the same serialized attribute value but differed in constructor signature and runtime `ConverterTypeName`. The converter derives from `TypeConverter`; the enum derives from `Enum`. Public signatures, parameter names, flags, interfaces, enum literals, and declaration/member/parameter attribute blobs are compared in the retained metadata records. The selected declarations retain the canonical absence of nullable annotation/context attributes; nullable-oblivious metadata is intentional.

The fixture decodes method signatures, including both length constructors and the converter's public parameterless constructor. It records attribute owner names and value blobs, but does not record attribute constructor signatures; its attribute comparison therefore does not establish constructor-signature identity for custom attributes. It also records assembly/module attributes separately from the selected declaration comparison.

The reference's empty `FigureLength` stub has explicit ClassLayout `Size=1`. The genuine managed implementation and product use default sequential layout, metadata `Size=0`, `Pack=0`, and public `Marshal.SizeOf<FigureLength>() == 16`. These are separately verified facts: the stub size is not the runtime size to reproduce.

## Evidence and limits

The unchanged typed caller compiled against the canonical 10.0.13 reference executes 930 public cases against genuine managed PresentationFramework 10.0.12 and the actual product. Cases cover constructors and boundary precedence, properties, equality/hash/string behavior, converter capabilities, cultures, suffixes, exceptions, type-descriptor discovery, instance-descriptor invocation, and public managed size. No private implementation or upstream source supplies the oracle.

The retained root run passed 1/1 focused tests, comparing all 930 rows, with 82/82 executable lines and 58/58 branches covered (100% each) across both implementation files. Enum declaration coverage is N/A because it has no executable sequence points; literal metadata and constructor/converter cases validate its contract. The strict PresentationFramework product build completed in 50.97 seconds with zero warnings and errors. The tested actor SHA-256 is `4315247b3d8a22aea8cdba6c67cef2c3ed637bcb2246db8a713f515243f819ca`, MVID `08cc27d4-ea8b-4dcb-9d30-e64683a9251c`.

See [validation instructions and retained evidence](../validation/FigureLength/README.md). These observations establish the selected managed 10.0.12 behavior and canonical 10.0.13 declarations. They do not establish 10.0.13 runtime behavior, native WPF parity, or document layout integration.
