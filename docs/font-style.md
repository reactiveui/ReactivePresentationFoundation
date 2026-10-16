# FontStyle and FontStyles

`System.Windows.FontStyle` is a plain, non-readonly value type in `PresentationCore`, with one mutable private `int` field and `IFormattable` as its sole implemented interface. It exposes typed and boxed `Equals`, equality and inequality operators, `GetHashCode()`, and `ToString()`. Formatting is an explicit `IFormattable.ToString(string format, IFormatProvider provider)` implementation; there is no public formatting overload, public custom constructor, generated record property, or `IEquatable<FontStyle>` interface.

`FontStyles` is a static class with three get-only properties:

| Property | Stored code and hash | Text |
| --- | --- | --- |
| `Normal` | 0 | `Normal` |
| `Oblique` | 1 | `Oblique` |
| `Italic` | 2 | `Italic` |

Both `default(FontStyle)` and `new FontStyle()` equal `FontStyles.Normal`. Equality compares the stored code; boxed null and values of other types compare unequal. Formatting ignores the format and provider, including unrecognized formats and providers that throw when queried. Names remain unchanged across cultures. The internal formatting fallback returns `Italic` for codes other than 0 and 1; public callers have no constructor accepting such a code.

The declaration carries `[Localizability(LocalizationCategory.None)]` and `[TypeConverter(typeof(FontStyleConverter))]`. The latter uses the **`System.Type` constructor**, matching canonical metadata. Earlier converter validation compared attribute names and raw blobs without resolving the constructor signature; that check could not distinguish the string and type overloads. Its historical records remain unchanged. The [converter guide](font-style-converter.md) describes the existing converter, whose implementation is unchanged by this value-type correction.

Canonical declaration authority is Microsoft.WindowsDesktop.App.Ref **10.0.13**. Constructor-aware comparison covers exact public and explicit interface members, parameter names, nullable-oblivious metadata, interfaces, sequential type flags, and attribute constructor signatures and blobs. The reference assembly strips instance storage and records a size-1 placeholder. That placeholder is not a runtime layout oracle: the candidate uses sequential layout, pack 0, with managed and marshaled size **4**, consistent with its integer storage and official source guidance.

Behavior follows public MIT-licensed WPF **v10.0.0** [FontStyle.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/FontStyle.cs) and [FontStyles.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/FontStyles.cs), retained with provenance, hashes, and license. Genuine WindowsDesktop **10.0.12** execution remains blocked by native module initialization before public converter construction; no genuine runtime behavior observations or runtime parity claim follow from these source-guided checks.

The canonical-reference caller runs unchanged against the composed candidate. Focused validation passed **5/5 tests**, covering **17/17 executable lines and 6/6 branches (100%)** across both complete value files. Managed consumer review found symbolic property/equality use and no raw integer or byte bridge; Rust and P/Invoke searches found no matches. See the [validation record](../validation/FontStyleValueParity/README.md) for actor identity, guards, independent review, and reproduction.
