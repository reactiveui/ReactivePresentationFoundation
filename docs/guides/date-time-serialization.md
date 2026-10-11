# Date and time serialization

`System.Windows.Markup.DateTimeValueSerializer` is an open WPF-compatible base API in System.Xaml, with its public constructor and four overridable conversion methods. `ValueSerializer.GetSerializerFor(typeof(DateTime))` returns the named stateless builtin after existing context and metadata precedence. A property serializer attribute or property converter can still customize serialization. Public construction and subclassing remain available.

Run the real C# example:

```sh
dotnet run --project validation/ValueSerializerExamples/DateTime
```

It exercises direct construction and factory discovery, checks all 100-ns ticks and DateTime.Kind, and prints `2026-10-16T12:34:56.1234567Z` twice. DateTime.Equals alone does not verify Kind.

The selected cleanroom policy uses public BCL XmlConvert with RoundtripKind, producing invariant text and preserving Utc/Unspecified and ordinary same-zone Local meaning. Arbitrary textual offsets normalize to local time; DateTime does not retain an independent original offset. Nonexistent local wall times in daylight-saving gaps can normalize: in America/New_York, 2026-03-08 02:30 Local reads back as 03:30 Local. Do not assume every Local wall-clock tick count survives such an invalid time.

String capability is general: every non-null string reports true, including malformed text; conversion validates the contents. Null parsing and null/non-DateTime formatting throw the XML-documented NotSupportedException. Malformed non-null text propagates FormatException. DateTimeOffset is a distinct unsupported value. Conversion never calls an unsupported object's ToString or context services.

Reader acceptance follows the actual BCL API, rather than strict ISO/XML-schema validation: partial dates, year/year-month, surrounding whitespace, fractions beyond seven digits with rounding, and numeric offsets are accepted. Time-only text depends on today's local calendar date. Prefer complete timestamps for persisted data. The capability, exact lexical and singleton identity policies are native-unverified; Windows observation may refine them later. No native WPF implementation was inspected or executed to choose them.

End-of-day parsing is runtime dependent: .NET 11 accepts `2026-10-16T24:00:00Z` and the equivalent all-zero fractional form as midnight on 17 October; .NET 8–10 reject them. A nonzero second or fraction after hour 24 remains invalid. These cases were checked against the installed genuine Microsoft WPF `System.Xaml` assemblies on all four runtimes in local probe `538`. The TUnit matrix explicitly checks both acceptance and rejection, including the next-day ticks and UTC kind; this targeted observation does not establish native parity for the other policies above.

Custom serializers and current TypeDescriptor providers retain the discovery behavior documented in [Value serializers](value-serializers.md). This companion adds the named DateTime class; it does not implement the remaining named serializers or a XAML schema/reader/writer.
