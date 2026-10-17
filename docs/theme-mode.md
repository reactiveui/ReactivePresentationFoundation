# ThemeMode

`System.Windows.ThemeMode` is an experimental (`WPF0001`) readonly value type representing a theme name. `System.Windows.ThemeModeConverter` provides explicit conversion. This scope covers values and conversion only; it does not activate `Application.ThemeMode`, `Window.ThemeMode`, Fluent resources, rendering or native Windows integration.

```csharp
#pragma warning disable WPF0001
using System.Windows;

var converter = new ThemeModeConverter();
var mode = (ThemeMode)converter.ConvertFromInvariantString("Dark")!;
string name = mode.Value; // "Dark"
#pragma warning restore WPF0001
```

The predefined values are `None`, `Light`, `Dark` and `System`. Default construction and a null constructor argument expose `"None"`; arbitrary strings, empty strings, casing and whitespace are preserved. Equality uses ordinal comparison of the exposed `Value`. The upstream hash quirk is retained: default/null storage hashes to zero, while an explicit `"None"` uses its ordinal string hash even though the values compare equal. Avoid relying on interchangeable hash keys for these two representations.

The converter advertises string input and string or `InstanceDescriptor` output. Direct `ConvertFrom` nevertheless accepts any non-null object by calling its `ToString()`; null input throws `NotSupportedException`. Culture does not normalize names. The value type has no automatic `ThemeModeConverter` registration through `TypeDescriptor`; instantiate the converter explicitly.

String output returns `Value`. A null destination type throws `ArgumentNullException` with parameter `destinationType`; unsupported values or destinations throw `NotSupportedException`. Descriptor output preserves the upstream quirk: it names the string constructor but supplies a boxed `ThemeMode` argument. Creating the descriptor succeeds; invoking it throws `ArgumentException` rather than reconstructing the value.

The [validation record](validation/theme-mode-2026-10-17/README.md) retains raw exact metadata agreement with genuine WindowsDesktop 10.0.13 reference metadata, three focused runtime tests and selected whole-file coverage. Licensed WPF v10.0.0 source is guidance. Reference assemblies were used for compilation and metadata inspection, not executed as Windows WPF.
