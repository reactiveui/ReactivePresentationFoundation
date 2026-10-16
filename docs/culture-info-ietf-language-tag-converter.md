# CultureInfoIetfLanguageTagConverter

`System.Windows.CultureInfoIetfLanguageTagConverter` in `PresentationCore` converts IETF language-tag strings into `CultureInfo` values and exports cultures as strings or serialization descriptors. It is a public, non-sealed `TypeConverter` with a public parameterless constructor.

## Conversion behavior

| Operation | Behavior |
| --- | --- |
| `CanConvertFrom` | Returns true only for `typeof(string)`. A null type returns false. |
| `CanConvertTo` | Returns true only for `typeof(string)` and `typeof(InstanceDescriptor)`. A null type returns false. |
| `ConvertFrom` with a string | Calls `CultureInfo.GetCultureInfoByIetfLanguageTag`. Empty strings, normalization, accepted tags, and invalid-tag exceptions follow the host BCL. |
| `ConvertTo` with a culture and string destination | Returns `culture.IetfLanguageTag`. |
| `ConvertTo` with a culture and descriptor destination | Returns a complete `InstanceDescriptor` for `CultureInfo.GetCultureInfo(string)`, passing `culture.Name`. |

The descriptor deliberately uses `Name`, while string output uses `IetfLanguageTag`. These can differ for legacy Chinese cultures: `zh-CHS` and `zh-CHT` have IETF forms `zh-Hans` and `zh-Hant`. Parsing legacy spellings follows `GetCultureInfoByIetfLanguageTag`, including its rejection rules; it does not simply call the culture constructor. The supplied context and conversion culture do not affect these operations.

`ConvertFrom` rejects null and every non-string value with a `NotSupportedException`. `ConvertTo` checks a null destination first and throws `ArgumentNullException` with parameter name `destinationType`; unsupported values or destinations produce `NotSupportedException`. Capability queries describe accepted types, not whether an arbitrary string is a valid culture tag.

## Property and XML consumers

A property can select this converter explicitly:

```csharp
public sealed class DocumentSettings
{
    [System.ComponentModel.TypeConverter(
        typeof(System.Windows.CultureInfoIetfLanguageTagConverter))]
    public System.Globalization.CultureInfo Culture { get; set; } =
        System.Globalization.CultureInfo.InvariantCulture;
}
```

Obtain the property's converter from `TypeDescriptor.GetProperties(typeof(DocumentSettings))["Culture"].Converter`. A consumer can pass an XML `xml:lang` attribute such as `FR-ca` through `ConvertFromInvariantString`, assign the resulting culture, and serialize it through `ConvertToInvariantString` as `fr-CA`. The focused fixture exercises this current property-descriptor path, including descriptor invocation and the `TypeConverterAttribute(Type)` constructor. This is an explicit property consumer, not evidence of automatic XML or XAML integration elsewhere.

## Evidence and limits

The frozen 2026-10-16 root v12 review passed seven focused tests both normally and under collection. One unfiltered actual-DLL Cobertura report covers the entire converter source file: 14/14 executable lines and 10/10 branches (100% each). The canonical 10.0.13 metadata comparison matches the full public/protected surface, flags, parameter names, nullable metadata, and attribute constructor signatures. These are scoped observations, not a claim of complete WPF runtime equivalence.

The genuine Desktop 10.0.12 public-constructor probe remains blocked on Linux by native CRT module initialization (`api-ms-win-crt-heap-l1-1-0.dll`). Implementation guidance comes from retained public MIT WPF v10.0.0 C# source. Culture results are compared with the platform BCL; Linux ICU and Windows NLS can differ. Genuine Windows runtime behavioral equivalence remains unverified. See the [validation record](../validation/CultureInfoIetfLanguageTagConverter/README.md) for provenance, identity checks, and reproduction.
