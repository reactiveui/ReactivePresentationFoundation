# Color value core

`System.Windows.Media.Color` in PresentationCore is a mutable value type with four sRGB bytes (`A`, `R`, `G`, `B`) and four linear scRGB channels (`ScA`, `ScR`, `ScG`, `ScB`). It implements `IEquatable<Color>` and `IFormattable`. `default(Color)`, `new Color()` and a newly allocated array element contain zero in every channel and format as `#00000000`.

```csharp
var bytes = Color.FromArgb(128, 188, 188, 188);
var linear = Color.FromScRgb(0.5f, 0.5f, 0.5f, 0.5f);
var copy = linear;
copy.ScR = 0.25f; // linear keeps its original channels.
```

`FromRgb` supplies opaque alpha. `FromArgb` and the retained project byte constructor initialize both representations. Assigning a byte channel updates its corresponding linear channel; assigning a linear channel stores the supplied float and updates its corresponding byte. RGB uses the sRGB transfer curve, so `ScR = 0.5f` produces `R == 188`, not 128. Alpha uses a direct scale. An assignment leaves the other three channel pairs unchanged.

Linear factories and setters retain values outside zero through one, including infinities and NaN, even when their byte representations are bounded. The RGB encoder maps NaN to byte zero. Unchecked nonfinite alpha conversion is runtime dependent; the retained numeric observations apply to the recorded Linux x64 .NET 10.0.13 runtime.

Alpha has a deliberate factory/setter distinction:

| Operation | `ScA` | `A` |
| --- | --- | --- |
| `Color.FromScRgb(0.5f, 0, 0, 0)` | `0.5f` | 128 |
| Assign `ScA = 0.5f` | `0.5f` | 127 |
| Call `Clamp()` with `ScA == 0.5f` | `0.5f` | 127 |

`FromScRgb` adds a half-byte rounding adjustment to alpha; its setter and `Clamp` truncate. `Clamp()` bounds each non-NaN linear channel to zero through one and regenerates all four bytes. Its comparisons preserve NaN and signed zero. It preserves the color's formatting provenance.

Equality compares the four stored linear floats exactly. The bytes and formatting provenance do not participate. The two half-alpha colors in the table therefore compare equal despite different alpha bytes. Conversely, matching bytes do not establish equality when distinct linear values quantize to those bytes. Signed zeros compare equal; a NaN in any channel makes `==`, typed equality, object equality and static `Color.Equals` return false even for self-comparison. `!=` is the inverse. `GetHashCode()` XORs the four linear floats' hash codes. Mutation can change equality and hashing; treat a value used as a collection key as immutable.

`Color.AreClose(left, right)` compares all four stored linear channels with WPF's float tolerance. Exact equality succeeds first, including matching infinities and signed zeros. Otherwise each channel must satisfy a strict tolerance comparison; NaN does not compare close, including to itself. Extreme finite operands can overflow the tolerance calculation, so this is the pinned float algorithm rather than a fixed absolute or relative epsilon.

`Color.Add`, `Color.Subtract` and `Color.Multiply` operate on all four linear channels, including alpha. Their operators are `left + right`, `left - right` and `color * factor`; there is no `factor * color` overload. Arithmetic uses ordinary float operations and constructs the result through `FromScRgb`, retaining out-of-range values, infinities and NaNs without clamping. Inputs are value copies and remain unchanged.

```csharp
var sum = Color.Add(left, right);     // equivalent to left + right
var difference = left - right;
var scaled = left * 0.5f;
```

Every arithmetic result has linear `sc#` formatting provenance, even when its input uses hexadecimal formatting. Reconstructing through the factory can change bytes without changing linear values: a color assigned `ScA = 0.5f` has `A == 127`, while multiplying it by `1f` produces `A == 128`. Call `Clamp()` explicitly when bounded linear channels are required.

`ToString()` and `ToString(provider)` choose their representation from construction provenance. `FromScRgb` selects linear `sc#` text with round-trip numeric format; byte factories, the byte constructor and default construction select uppercase `#AARRGGBB` text. Changing channels or calling `Clamp` does not change that choice. For a color with four linear channels equal to `0.5f`:

| Formatting call | Result |
| --- | --- |
| `linear.ToString(CultureInfo.InvariantCulture)` | `sc#0.5, 0.5, 0.5, 0.5` |
| `linear.ToString(CultureInfo.GetCultureInfo("fr-FR"))` | `sc#0,5; 0,5; 0,5; 0,5` |
| `((IFormattable)linear).ToString(null, CultureInfo.InvariantCulture)` | `#80BCBCBC` |
| `((IFormattable)linear).ToString("F1", CultureInfo.InvariantCulture)` | `sc#0.5, 0.5, 0.5, 0.5` |

These examples use a fresh `Color.FromScRgb(0.5f, 0.5f, 0.5f, 0.5f)` value. A null provider uses the current culture. The explicit `IFormattable` implementation uses hexadecimal bytes for a null format and linear channels for a nonnull format, regardless of provenance. Linear formatting obtains one `NumberFormatInfo` instance to choose the list separator: a decimal separator beginning with a comma selects a semicolon; otherwise it selects a comma. Numeric formatting still uses the supplied provider. Hexadecimal formatting also honors a custom formatter, but performs no number-format lookup to choose a separator.

The byte constructor, byte `Deconstruct` and static `Parse` are retained RPF extensions. `Parse` accepts generated named colors, `#RRGGBB` and `#AARRGGBB`. It does not parse `sc#` output or profile-qualified colors. For culture-aware ordinary-color conversion and type-converter discovery, use [ColorConverter](color-converter.md); the retained `Parse` extension is not rerouted through it. See [named colors](named-colors.md) for the Colors class and its 141 properties.

This change replaces the earlier readonly byte-only record with an ordinary mutable struct and changes channel accessors from `init` to `set`. The emitted setter signature loses its `IsExternalInit` required modifier. Recompile consumers built against that earlier RPF preview; this is not a binary-compatible replacement for those setters. The retained constructor and deconstruction parameter names remain `A`, `R`, `G`, `B`. The value's new state does not establish a native WPF layout or ABI contract.

The shared metadata gate checks 35 complete public method records, eight complete channel-property/accessor records, type identity/flags/base/interfaces/generics and both ordered `TypeConverter` and `Localizability` attributes against official WPF runtime metadata. Type-attribute equality passes, as does the complete public [ColorConverter contract](color-converter.md). **Full Color raw metadata equality remains false:** ICC APIs (`FromAValues`, `FromValues`, `GetNativeColorValues` and `ColorContext`) remain absent, and the constructor, `Parse` and `Deconstruct` remain RPF extensions. The [converter evidence](validation/color-converter-2026-10-18/README.md) records the current checks; earlier dossiers retain their then-current converter and attribute gaps. No full Color parity follows from these bounded results.

Current consumers still use the byte representation. `SolidColorBrush` reconstructs formatted linear channels from bytes; Skia paint creation consumes bytes; Media3D material preparation reconstructs linear RGB from bytes and alpha from `A / 255`. These paths can lose raw linear precision and out-of-range values. Editing a local copy of `SolidColorBrush.Color` also requires assigning the changed value back to the brush. This value-core work establishes no brush-formatting, rendering, animation, ICC, whole-Color or whole-WPF parity.

The [numeric API evidence dossier](validation/color-numeric-api-2026-10-18/README.md) records arithmetic and approximate comparison. The [historical value-core dossier](validation/color-value-core-2026-10-18/README.md) preserves the earlier 28-method result and its then-missing seven numeric APIs unchanged; those gap statements describe that earlier cohort. It separates pinned-source numeric vectors, actual-product tests, shared metadata checks and restored-closure and genuine-reference caller evidence. The numeric oracle is an independent local C# extraction of pinned WPF source, not execution of Windows WPF.
