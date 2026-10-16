# FontWeightConverter

`System.Windows.FontWeightConverter` is a public sealed `TypeConverter` in `PresentationCore`. It converts font weight strings to `FontWeight`, and serializes weights to strings or complete `InstanceDescriptor` instances for `FontWeight.FromOpenTypeWeight(int)`.

## Conversion behavior

Names are case insensitive and are recognized without trimming. Numeric strings use `NumberStyles.Integer` and the supplied culture; a null culture uses the current culture. Valid OpenType weights range from 1 through 999.

| Weight | Accepted names | Serialized name |
| --- | --- | --- |
| 100 | Thin | Thin |
| 200 | ExtraLight, UltraLight | ExtraLight |
| 300 | Light | Light |
| 400 | Normal, Regular | Normal |
| 500 | Medium | Medium |
| 600 | DemiBold, SemiBold | SemiBold |
| 700 | Bold | Bold |
| 800 | ExtraBold, UltraBold | ExtraBold |
| 900 | Black, Heavy | Black |
| 950 | ExtraBlack, UltraBlack | ExtraBlack |

Other valid weights serialize as culture formatted integers. For example, `"UltraLight"` converts to weight 200 and serializes as `"ExtraLight"`; weight 350 serializes as `"350"`. `" Bold "` raises `FormatException`, while numeric whitespace follows integer parsing rules. Null input raises `NotSupportedException`; non-string input raises `ArgumentException` for `value`; invalid text raises `FormatException`; parsed values outside 1–999 raise `ArgumentOutOfRangeException` for `weightValue`. Unsupported output conversions delegate to the base converter.

`FontWeight` carries the canonical string-valued discovery attribute:

```csharp
[System.ComponentModel.TypeConverter("System.Windows.FontWeightConverter")]
```

This allows `TypeDescriptor.GetConverter(typeof(FontWeight))` to discover the converter. The converter's serialization behavior is distinct from the existing `FontWeight.ToString()` implementation. The broader pre-existing `FontWeight` record struct API and formatting differences remain outside this change; full `FontWeight` parity is not claimed.

## Evidence and limits

The converter's public declarations, parameter names, flags, and nullable metadata match `Microsoft.WindowsDesktop.App.Ref` **10.0.13**. The `FontWeight` discovery attribute also matches. An unchanged caller compiled against that canonical reference and a caller compiled against the actual product both replay successfully against the frozen product assembly.

Behavioral expectations use **SOURCE GUIDANCE: public MIT-licensed WPF v10.0.0 C# source**, with attribution retained in the product source. Genuine **10.0.12** `PresentationCore` execution is blocked on Linux before converter construction by native module initialization requiring `api-ms-win-crt-heap-l1-1-0.dll`. The retained genuine public managed resource strings corroborate selected error text; they do not establish runtime behavior. There is no genuine runtime oracle comparison or runtime parity claim.

The root independently reran the focused test on the frozen product actor. Its matrix records **2,798 source-guided public actions**, including discovery, aliases, cultures, invalid inputs, descriptor invocation, and all 999 valid numeric round trips. The coverage receipt reports **43/43 executable lines and 112/112 branches (100% each)** for the whole converter file. These counts measure product execution and do not turn the source-guided assertions into a genuine oracle.

The retained strict PresentationCore build passed with zero warnings and zero errors in 24.78 seconds. Frozen actor SHA-256: `f4ba3b31bec077c7eab1c296eb5a17b344902f6d39546a2cfe723023aad523b1`; MVID: `34154692-07a1-4d1d-8888-2761fe24267c`.

See the [validation guide](../validation/FontWeightConverter/README.md) for receipts and rerun instructions.
