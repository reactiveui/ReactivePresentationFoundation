# FontStretchConverter

`System.Windows.FontStretchConverter` is a public sealed `TypeConverter` in `PresentationCore`. It converts text to `FontStretch` and serializes stretches to canonical names or complete `InstanceDescriptor` instances for `FontStretch.FromOpenTypeStretch(int)`.

## Conversion behavior

Names are case insensitive and are recognized without trimming. Numeric strings use `NumberStyles.Integer` and the supplied culture; a null culture uses the current culture. Valid OpenType widths range from 1 through 9.

| Width | Accepted names | Serialized name |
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

For example, `"MEDIUM"` converts to width 5 and serializes as `"Normal"`. `" Normal "` raises `FormatException`, while numeric whitespace follows integer parsing rules. Null input raises `NotSupportedException`; non-string input raises `ArgumentException` for `value`; invalid text raises `FormatException`; parsed integers outside 1–9 raise `ArgumentOutOfRangeException` for `stretchValue`. Unsupported output conversions delegate to the base converter, including its handling of null destination types and non-stretch values.

`FontStretch` carries the canonical Type-valued discovery attribute:

```csharp
[System.ComponentModel.TypeConverter(typeof(FontStretchConverter))]
```

This allows `TypeDescriptor.GetConverter(typeof(FontStretch))` to discover the converter. `FontStretch` now provides canonical names through `ToString()` and explicit `IFormattable`, and `FontStretches` exposes all ten named properties for nine widths. See the [current value-family guide](font-stretch.md) for comparison, equality, hashing, formatting, layout, and current validation.

The earlier converter attribute checker compared serialized payload bytes without resolving the constructor signature. The string and Type overloads produced identical payload bytes for this local type name, so its earlier claim of constructor parity was unsupported. Current constructor-aware metadata proves the canonical constructor takes `System.Type`; the product now uses that overload. Historical raw records remain unchanged.

## Evidence and limits

The historical v7 converter's public declarations, parameter names, flags, and nullable oblivious metadata match `Microsoft.WindowsDesktop.App.Ref` **10.0.13**. Its discovery payload comparison did not check the attribute constructor signature; that gap is corrected by the current value-family evidence linked above. An unchanged reference-compiled caller executed against the frozen v7 actor.

Behavioral expectations use **SOURCE GUIDANCE: public MIT-licensed WPF v10.0.0 C# source**, with source files, license, hashes, and attribution retained. Genuine **10.0.12** `PresentationCore` execution is blocked on Linux before converter construction by native module initialization requiring `api-ms-win-crt-heap-l1-1-0.dll`. Embedded managed resources corroborate selected error strings only. There are zero genuine behavior observations and no genuine runtime parity claim.

The historical root rerun against the frozen v7 actor recorded **8/8 passed**. The public matrix records **2,532 source-guided public actions**, covering discovery, capabilities, names and casing, cultures, numeric parsing, invalid inputs, all nine widths, and descriptor invocation. The whole-converter coverage receipt reports **23/23 executable lines and 24/24 branches, both 100%**. These counts measure product execution and do not establish genuine oracle equivalence.

Historical v7 strict product builds passed with zero warnings and zero errors: PresentationCore in **32.30 seconds**, PresentationFramework in **63.86 seconds**. Frozen PresentationCore SHA-256: `6c774a5a4fc50f6a0e183e8f92968b287fef2ad346a16d85f16ec28dd31454b8`; MVID: `59f8436c-7bef-4a7b-91da-239f31eb8219`.

See the [historical converter validation guide](../validation/FontStretchConverter/README.md) for retained v7 receipts. The [current value-family validation guide](../validation/FontStretchValueParity/README.md) documents the v8 actor and reproduction entry point; the older converter rerun remains tied to its v7 source/caller freeze.
