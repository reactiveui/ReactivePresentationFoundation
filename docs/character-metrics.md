# Character metrics

`System.Windows.Media.CharacterMetrics` stores seven device-font measurements in em units and exposes their comma-separated representation through `Metrics`. The PresentationCore addition supplies parsing, atomic updates, validation, formatting, equality and hashing. Strict net10.0 compilation, actual-product behavior, exact public metadata, 140-check genuine-reference consumer replay and whole two-file coverage pass; the [dated record](validation/character-metrics-2026-10-18/README.md) retains the remaining source-only retention gates.

The public class is unsealed and derives directly from `System.Object`. It has a parameterless constructor and a `CharacterMetrics(string metrics)` constructor. Its seven numeric properties are read-only: `BlackBoxWidth`, `BlackBoxHeight`, `Baseline`, `LeftSideBearing`, `RightSideBearing`, `TopSideBearing` and `BottomSideBearing`. Update their values together through the writable `Metrics` string property. Default values are all zero and serialize as `"0,0"`.

```csharp
using System.Windows.Media;

var metrics = new CharacterMetrics("1,2,0.5,0.1,0.2");
double width = metrics.BlackBoxWidth;   // 1 em
double baseline = metrics.Baseline;    // 0.5 em
metrics.Metrics = "2,3,,,0.25";        // unspecified optional values become zero
```

## String format and updates

Fields appear in this order:

| Position | Property | Required |
| --- | --- | --- |
| 1 | `BlackBoxWidth` | Yes |
| 2 | `BlackBoxHeight` | Yes |
| 3 | `Baseline` | No; defaults to zero |
| 4 | `LeftSideBearing` | No; defaults to zero |
| 5 | `RightSideBearing` | No; defaults to zero |
| 6 | `TopSideBearing` | No; defaults to zero |
| 7 | `BottomSideBearing` | No; defaults to zero |

Separate fields with commas. Width and height must both be present and nonempty. The remaining five fields may be empty or omitted; more than seven fields is an error. The parser explicitly skips or trims ASCII spaces around fields. Numeric parsing uses invariant culture, permits a leading sign and a decimal point, and does not enable exponent notation, thousands separators or general whitespace. Use `"1.5,2"` regardless of the application's culture; `"1e0,2"` is invalid. Native `Double.TryParse` handling of special values and overflow remains in effect, followed by the validation below.

Every field must be parsed and validated before any instance value changes. A failed assignment leaves all previous values intact. Width and height reject negative values and clamp values above 100 to 100. The five signed optional values clamp to the range −100 through 100. All fields reject NaN. Positive infinity clamps to 100; negative infinity is rejected for width/height and clamps to −100 for optional values.

After clamping, `width + left + right` and `height + top + bottom` must each be nonnegative. Zero advances are allowed. Invalid syntax, missing required fields, excess fields, NaN, negative width/height and negative advances throw `ArgumentException`. Passing null to the string constructor throws `ArgumentNullException` with parameter name `metrics`; assigning null to `Metrics` preserves the canonical `NullReferenceException` behavior.

Reading `Metrics` uses invariant numeric formatting. Width and height are always included. Optional zero values are omitted, with commas inserted to retain the positions of later nonzero values. For example, `"1,2,0,0,0.25,0,0"` serializes as `"1,2,,,0.25"`. Optional signed zero is omitted; mandatory signed zero follows the runtime's `Double.ToString` representation.

## Equality and mutable values

`Equals(object)` compares width, height and all four side bearings exactly. It deliberately ignores `Baseline`, while `GetHashCode()` includes it. This canonical inconsistency is preserved: instances differing only in baseline can compare equal while having different hashes. Hashing multiplies each measurement by 300, converts it to an integer by truncation, and combines the seven components with multiplier 101 using unchecked Int32 arithmetic.

Equality accepts derived `CharacterMetrics` instances and does not include any additional state supplied by a subclass. The class declares no equality operators or `IEquatable` interface. Changing `Metrics` can change equality and hashing; avoid using mutable instances as dictionary keys or hash-set entries, and account for the baseline inconsistency even when values remain unchanged.

## Diagnostics and boundaries

Seven canonical diagnostic keys are retained in neutral English and 13 translations: Czech, German, Spanish, French, Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Turkish, Simplified Chinese and Traditional Chinese. Resource selection uses `CurrentUICulture`; diagnostic argument formatting uses `CurrentCulture`. Metrics parsing and serialization always use invariant culture. Actual-product tests pass the neutral and translated resource checks recorded in the dated dossier.

This contract stores caller-supplied metrics. It supplies no device-font discovery, glyph measurement, font loader, text shaping, layout, rendering or native formatter integration. Its descriptions derive from pinned WPF source and genuine metadata; genuine Windows WPF runtime behavior has not been observed for this slice.
