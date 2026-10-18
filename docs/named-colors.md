# Named colors

`System.Windows.Media.Colors` in PresentationCore is a public sealed class exposing 141 public static, read-only `Color` properties. It has no public or protected constructor. Static property usage is unchanged:

```csharp
Color foreground = Colors.CornflowerBlue;
Color transparent = Colors.Transparent;
```

The class can appear in variable declarations and generic type arguments, as the canonical class declaration permits; ordinary callers cannot construct an instance. Its properties require no instance and return value copies.

Each property constructs a Color with its canonical ARGB bytes. `Colors.Transparent` is `#00FFFFFF` (transparent white), whereas `default(Color)` is `#00000000` (transparent black). Equal-name aliases retain equal values: `Aqua` and `Cyan` are `#FF00FFFF`; `Fuchsia` and `Magenta` are `#FFFF00FF`. The declaration correction preserves all 141 names and values.

`Color` is mutable. Editing a local copy leaves the named property and other copies unchanged. To update a brush, assign the edited value back:

```csharp
var color = Colors.CornflowerBlue;
color.A = 128;
brush.Color = color;
```

The [Color value guide](color-value-core.md) explains channel synchronization, equality and formatting. [ColorConverter](color-converter.md) describes case-insensitive named-text conversion and culture-aware numeric forms; named properties themselves do not parse text. The [named-colors dossier](validation/named-colors-2026-10-18/README.md) records this cohort's validation status. Earlier Color and converter dossiers retain their historical scope, including their then-current Colors declaration gap.

This contract concerns the named-color class and its values. It establishes no new brush, rendering, ICC, complete Color or whole-WPF parity.
