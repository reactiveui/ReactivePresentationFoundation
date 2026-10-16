# FontStretch and FontStretches

`System.Windows.FontStretch` is a plain, non-readonly struct in `PresentationCore`. Its only implemented interface is `IFormattable`; typed equality is available through `Equals(FontStretch)` without adding `IEquatable<FontStretch>` or `IComparable`. It has no public constructor or public properties. `FontStretches` is a static class with ten named properties representing nine widths.

| OpenType width | Named properties | Canonical text |
| --- | --- | --- |
| 1 | UltraCondensed | UltraCondensed |
| 2 | ExtraCondensed | ExtraCondensed |
| 3 | Condensed | Condensed |
| 4 | SemiCondensed | SemiCondensed |
| 5 | Normal, Medium | Normal |
| 6 | SemiExpanded | SemiExpanded |
| 7 | Expanded | Expanded |
| 8 | ExtraExpanded | ExtraExpanded |
| 9 | UltraExpanded | UltraExpanded |

`default(FontStretch)`, `FontStretches.Normal`, and `FontStretches.Medium` are equal and return width 5. `FromOpenTypeStretch(int stretchValue)` accepts 1–9 and rejects other values with `ArgumentOutOfRangeException`, parameter `stretchValue`, and the rejected actual value. `ToOpenTypeStretch()` returns the width.

`Compare(left, right)` returns the exact width difference, not just its sign. All six equality and ordering operators follow that comparison. Typed and boxed equality compare widths; boxed equality rejects null and other types. `GetHashCode()` returns the OpenType width, including 5 for the default value. `ToString()` returns the canonical name above. Explicit `IFormattable.ToString(string format, IFormatProvider provider)` returns the same name, ignoring both arguments without consulting the provider.

The discovery attribute uses the canonical **Type constructor**:

```csharp
[System.ComponentModel.TypeConverter(typeof(FontStretchConverter))]
```

`TypeDescriptor.GetConverter(typeof(FontStretch))` discovers `FontStretchConverter`. See the [converter guide](font-stretch-converter.md) for parsing and descriptor serialization.

## Declaration and storage evidence

Constructor-aware metadata comparison against `Microsoft.WindowsDesktop.App.Ref` **10.0.13** matches public declarations, signatures, parameter names, flags, interfaces, explicit `IFormattable` implementation, attributes, and nullable oblivious metadata. Reference metadata reports `ClassLayout.Size=1`, a reference-stub artifact retained in raw records and excluded from declaration normalization; layout flags and packing are compared. Production storage remains a sequential, four-byte struct containing an offset integer (`width - 5`), verified for all widths through an unchanged reference-compiled caller using managed size, marshal size, and stored values.

This corrects an earlier converter discovery claim. The previous check compared serialized attribute payload bytes without resolving the constructor signature. The string and Type overloads produced identical payload bytes for this local type name, so that check could not prove the selected overload. The current check includes the constructor signature. Historical raw converter records remain intact.

## Validation and limits

Behavioral expectations are **SOURCE GUIDANCE: public MIT-licensed WPF v10.0.0 C# source**, retained with URLs, license, attribution, and hashes. Genuine `PresentationCore` **10.0.12** execution remains blocked on Linux by Windows native dependencies; the earlier attempt failed during module initialization requiring `api-ms-win-crt-heap-l1-1-0.dll`. There are zero genuine runtime behavior observations and no genuine runtime parity claim. Canonical declaration inspection does not read Microsoft method bodies.

The focused actor run and independent root rerun each passed **7/7 tests** in plain and coverage modes against the frozen v8 actor. Whole-file coverage of `FontStretch.cs` and `FontStretches.cs` is **29/29 executable lines and 2/2 branches, both 100%**, confirmed by the [independent root receipt](../validation/FontStretchValueParity/records/root/actor-coverage-receipt.json). Tests cover every width, all 81 width pairs, aliases/defaults, hashes, boxed equality, collections, formatting, factory errors, discovery, nullability, and physical storage. These receipts measure product execution against source-guided expectations.

Strict root-produced builds passed with **0 warnings and 0 errors**: PresentationCore in **40.28 seconds** and PresentationFramework in **72.10 seconds**. Frozen PresentationCore SHA-256: `ddda71e9b13c062d059cc75fd4b26dc57419e9200c275d25d681f79b18fa0296`; MVID: `a5e3ee8e-8da2-44ce-8fcb-695b6898c43a`.

See the [validation guide](../validation/FontStretchValueParity/README.md) for receipts, provenance, consumer review, and rerun instructions.
