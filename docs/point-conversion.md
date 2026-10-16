# Point conversion and serialization

`System.Windows.PointConverter` converts invariant coordinate text to `Point` and formats points using the supplied culture. `System.Windows.Converters.PointValueSerializer` reads and writes invariant text for markup. Both are discoverable through the `Type`-valued attributes on `Point`, including through a typed property's descriptor.

```csharp
var converter = TypeDescriptor.GetConverter(typeof(Point));
var point = (Point)converter.ConvertFromInvariantString("1.25,-2.5")!;
var french = converter.ConvertToString(null, CultureInfo.GetCultureInfo("fr-FR"), point);
// french == "1,25;-2,5"
var serializer = ValueSerializer.GetSerializerFor(typeof(Point))!;
var invariant = serializer.ConvertToString(point, null); // "1.25,-2.5"
```

Converter parsing ignores the supplied culture: invariant decimals, commas or whitespace separate the two coordinates. French decimal-comma text is not accepted as localized input. Formatting uses the culture's number format and selects a semicolon separator when its decimal separator is a comma. A null formatting culture uses the current culture; a null parsing culture still uses invariant input. The serializer remains invariant even when the current culture is French.

`CanConvertFrom` accepts strings and delegates other types to `TypeConverter`, including `InstanceDescriptor`. `CanConvertTo` reports support for strings only. Actual conversions retain base-class behavior: converting null to a string returns the empty string, while converting from null throws `NotSupportedException`. A null destination type throws `ArgumentNullException` naming `destinationType`. Unsupported values use the corresponding base conversion diagnostics.

The serializer's `CanConvertFromString` returns true even for null or invalid text; callers must handle conversion errors. `ConvertFromString(null, ...)` throws `NotSupportedException`. Only a boxed `Point` passes `CanConvertToString`; null and other values cause `ConvertToString` to throw `NotSupportedException`.

Observed input cases include missing, extra and empty coordinates, leading/trailing whitespace, tabs/newlines, NaN, infinities, overflow, signed zero and exponents. Invalid tokens and coordinate counts retain the observed exception type, parameter name and message. These details are retained in the [focused oracle records](../validation/PointConversionParity/README.md).

The tested conversion paths do not consult the supplied descriptor/serializer context: a context whose members throw completed those calls. Typed property consumers discover the default converter and serializer, can assign a parsed point, and can override a property's converter with a `TypeDescriptionProvider`. Direct `Point.ToString(IFormatProvider)` and `IFormattable.ToString` also honor the tested custom formatter, including formatting the separator character.

Canonical callers compile against the official `WindowsBase` and `System.Xaml` references. RPF's `WindowsBase` facade forwards `Point`, `PointConverter` and `PointValueSerializer` to `RPF.WindowsBase`; contextual assembly loading makes descriptor and serializer discovery resolve those forwarded types.

## Dated verification scope

On 2026-10-16, the independent root v15 review matched all 312 recorded public typed-call observations against genuine managed WindowsBase/System.Xaml. Complete public/protected converter and serializer declarations matched the .NET 10.0.13 reference metadata, including flags, interfaces, nullable annotations, parameter names and constructor-aware attributes; `Point`'s two discovery attributes also matched. The two complete converter/serializer source files reached 9/9 executable lines and 12/12 branches in one unfiltered actual-product-DLL coverage report. Source preflight using the repository analyzer and documentation configuration completed with zero warnings and errors.

The observations use the frozen `artifacts/geometry-converters-composed-v15/actor` snapshot, with independently pinned caller/actor identities and exact post-collection restoration. They establish the recorded conversion, parsing, formatting and discovery behavior. They do not certify all Point algebra, every parsing input, native rendering, or later product builds. No Point product file was changed for this section; the final actor includes the shared tokenizer diagnostic corrections verified by these rows. See the [validation README](../validation/PointConversionParity/README.md) for provenance and reproduction.
