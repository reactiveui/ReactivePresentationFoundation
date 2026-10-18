# Family typeface

`System.Windows.Media.FamilyTypeface` describes one mutable font face and owns its device-font character metrics. Strict net10.0 compilation and 14 main-project tests pass; exact raw metadata, 158-check genuine-reference caller replay and whole three-file coverage pass for the frozen cohort. The [dated validation record](validation/family-typeface-2026-10-18/README.md) identifies the separately measured sources and main build; source-only evidence sealing and independent extraction review passed.

The public class is unsealed, derives from `System.Object` and has a public parameterless constructor. It exposes 12 properties, typed and object `Equals` overloads, and `GetHashCode`. Its dictionary is reached through ordinary public construction:

```csharp
using System.Windows;
using System.Windows.Media;

var face = new FamilyTypeface
{
    Style = FontStyles.Italic,
    Weight = FontWeights.Bold,
    DeviceFontName = "Example device font",
    UnderlinePosition = -0.1,
    UnderlineThickness = 0.05,
};

CharacterMetricsDictionary metrics = face.DeviceFontCharacterMetrics;
metrics.Add(0x0041, new CharacterMetrics("0.6,0.8"));
CharacterMetrics capitalA = metrics[0x0041];
```

The frozen genuine-reference caller exercised public construction and this real owner path in 158 passing checks. `DeviceFontCharacterMetrics` lazily creates a real [CharacterMetricsDictionary](character-metrics-dictionary.md), then returns that same instance on later reads. Each face owns a separate dictionary. The dictionary retains its internal constructor; there is no new public dictionary constructor or factory. See [CharacterMetrics](character-metrics.md) for the metric-string format and the dictionary guide for BMP bounds and collection quirks.

## Properties and validation

`Style`, `Weight` and `Stretch` default to their normal values. `DeviceFontName` defaults to null and accepts null, empty or other strings without validation. Setting it does not discover or load a font. All six numeric metrics default to zero and use em units:

| Properties | Setter behavior |
| --- | --- |
| `UnderlinePosition`, `StrikethroughPosition` | Accept signed values; clamp to −100 through 100, including infinities; preserve signed zero |
| `UnderlineThickness`, `StrikethroughThickness`, `CapsHeight`, `XHeight` | Require strictly positive values; clamp values above 100, including positive infinity; reject either zero sign, negative values and negative infinity |

All six setters reject NaN with `ArgumentException`. Rejected assignments preserve the previous value. These diagnostic exceptions carry no parameter name. The zero constructor defaults are valid initial state even though the four positive-metric setters reject zero.

`AdjustedFaceNames` returns a fresh mutable `IDictionary<XmlLanguage, string>` on every read, containing one `en-us` entry. It combines nonnormal stretch, weight and style names in that order, separated by spaces; all-normal settings produce `Regular`. Formatting uses invariant culture. Editing a returned dictionary changes neither the face nor later returned dictionaries.

## Equality and boundaries

Both `Equals` overloads compare only style, weight and stretch, accepting derived instances. Numeric metrics, device name, character metrics and adjusted-name dictionaries do not affect equality. Null and unrelated objects compare unequal. Hashing XORs the three differentiator hashes; mutating those properties can change the hash, so avoid using mutable faces as hash keys.

Two diagnostic keys are retained in neutral English and 13 translations: cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. These are 28 resource values. Selection uses `CurrentUICulture`, while diagnostic formatting uses `CurrentCulture`; actual-product tests exercised neutral and satellite diagnostic loading, with message comparisons against loaded resource sets and an independent French fallback literal; source review checked all 28 values against the canonical catalogs.

The source retains the internal `IDeviceFont` and `ITypefaceMetrics` interfaces and their managed implementations, including a pointer-based UTF-16 code-unit advance loop. Exact raw runtime comparison confirms the retained shape. These internal interfaces do not create a public measurement API. The loop uses stored width and side bearings, scales by em size, truncates to an integer and floors negative results at zero; it does not perform shaping or font measurement.

The unreachable internal `FamilyTypeface(Typeface)` copy constructor and its read-only state/guard are excluded because the current `Typeface` lacks six required metrics. The public constructor and retained interfaces cannot create that state. Full private ABI parity, `FamilyTypefaceCollection`, native font discovery/loading, shaping, layout, rendering and formatter integration are outside scope. Genuine Windows WPF execution has not been observed for this slice.
