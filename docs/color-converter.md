# ColorConverter

`System.Windows.Media.ColorConverter` is a public sealed `TypeConverter` in PresentationCore with a public parameterless constructor. It converts ordinary color text and is selected by the `TypeConverter` attribute on `Color`. The existing `ValueSerializer.GetSerializerFor(typeof(Color))` path can adapt that converter for invariant text conversion; this work does not introduce a public `ColorValueSerializer`.

## Input and culture

Input is trimmed. The converter accepts all 141 retained known color names without regard to case, plus ASCII hexadecimal `#RGB`, `#ARGB`, `#RRGGBB` and `#AARRGGBB`. Three-channel forms use opaque alpha; short forms duplicate each nibble. Hexadecimal and named input use byte factories.

The exact, case-sensitive prefix `sc#` accepts three linear RGB channels with implicit alpha one, or four channels in alpha/red/green/blue order. Values use the supplied culture's single-precision numeric conversion and are constructed through `Color.FromScRgb`; their byte encoding, out-of-range values and formatting provenance follow the [Color value contract](color-value-core.md). Null culture uses the current culture. The list separator is semicolon when the number decimal separator starts with a comma, and comma otherwise; `TextInfo.ListSeparator` does not choose it.

```csharp
var converter = new ColorConverter();
var french = CultureInfo.GetCultureInfo("fr-FR");
var color = (Color)converter.ConvertFrom(null, french, "sc#0,5; 0,5; 0,5; 0,5");
// color.ToString(french) is "sc#0,5; 0,5; 0,5; 0,5".
```

`CanConvertFrom` advertises only strings. Static `ColorConverter.ConvertFromString(null)` returns null; instance `ConvertFrom` with null throws `NotSupportedException`. A non-string instance input throws `ArgumentException` naming `value`, including an `InstanceDescriptor`; descriptors are not evaluated as input. Invalid names, hexadecimal text and excess numeric channels throw `FormatException`. Missing or empty numeric tokens throw `InvalidOperationException`. Numeric-value errors follow the single-precision conversion path. Ordinary conversion does not use the supplied context.

## Output and discovery

`CanConvertTo` accepts `InstanceDescriptor` and the base converter's capabilities. For a `Color`, conversion to string calls its culture-aware `ToString`, preserving byte versus scRGB formatting provenance. For example, byte ARGB `(128, 188, 188, 188)` formats as `#80BCBCBC`; linear channels all equal to `0.5f` format invariantly as `sc#0.5, 0.5, 0.5, 0.5`. The existing serializer adapter uses invariant conversion even when the ambient culture is `fr-FR`.

Descriptor output always identifies `Color.FromArgb(byte, byte, byte, byte)` with the current `A`, `R`, `G`, `B` bytes and a complete descriptor. Invoking it reconstructs a byte-origin value: raw linear precision, out-of-range values and scRGB formatting provenance are intentionally lost. It is not a lossless linear serialization format. Other output cases retain `TypeConverter` fallbacks, including null and non-Color string handling and null-destination errors.

## Scope and evidence

The retained RPF `Color.Parse` extension still accepts generated names, `#RRGGBB` and `#AARRGGBB`; it does not gain short hex, scRGB or culture-aware converter behavior. `BrushConverter` is unchanged, and converter discovery does not establish complete brush, XAML receiver or rendering behavior. The 141-name lookup is separate from the [Colors class contract](named-colors.md); this converter cohort did not validate Colors declarations.

Trimmed text beginning with `ContextColor` followed by a literal space, ignoring case, explicitly throws `NotSupportedException` for unsupported ICC profile colors. No profile/context/native state or ICC APIs are added. Diagnostics use retained English resources; localized UI-culture diagnostics, genuine Windows WPF runtime behavior and native layout are outside the evidence scope.

The [converter dossier](validation/color-converter-2026-10-18/README.md) records the executed product, oracle, metadata, genuine-reference caller and whole-file coverage gates. Earlier [value-core](validation/color-value-core-2026-10-18/README.md) and [numeric](validation/color-numeric-api-2026-10-18/README.md) dossiers retain their historical cohort statements unchanged.
