# ThemeMode

`System.Windows.ThemeMode` is an experimental (`WPF0001`) readonly value type representing a theme name. `System.Windows.ThemeModeConverter` provides explicit conversion. `Application.ThemeMode` and `Window.ThemeMode` load the Fluent theme as WPF 9 and later do (see [Application.ThemeMode and Window.ThemeMode](#applicationthememode-and-windowthememode)); the Fluent dictionaries are in the assembly `PresentationFramework.Fluent` (see [Theme styles](theme-styles.md)).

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

## Application.ThemeMode and Window.ThemeMode

Both properties take `None` (the default), `Light`, `Dark` or `System`; any other `ThemeMode` throws `ArgumentException`. The theme manager of the framework (`System.Windows.ThemeManager`, internal, as in WPF) ports the logic of dotnet/wpf v11.0.0:

- **Loading.** Setting a mode merges a `ResourceDictionary` as the first merged dictionary of the application resources (or of the window resources for `Window.ThemeMode`), with the source URIs of WPF: `pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.Light.xaml`, `.../Fluent.Dark.xaml` and `.../Fluent.HC.xaml` while the system is in high contrast mode. `System` merges `Themes/Fluent.xaml` with `Resources/Theme/Light.xaml` or `Dark.xaml` inside it, as WPF does. Changing the mode replaces that dictionary, and `None` removes it and leaves every other merged dictionary alone. Code that inspects `Resources.MergedDictionaries` sees the same shape as with WPF.
- **Synchronization.** The mode and the resources follow each other: a Fluent dictionary that code merges into the resources of the application or a window sets the mode from its source, and removing it sets `None`. A mode that is set before the resources are assigned (as the XAML of an application does) is applied again when they are.
- **System theme.** `System` reads the dark or light preference through `ThemeManager.SystemThemeLightSource`, an internal seam that defaults to the personalization key of the registry on Windows (`AppsUseLightTheme`, then `SystemUsesLightTheme`) and to the luminance of `SystemColors.WindowColor` elsewhere, which the desktop palette source of a host fills in (GTK colors on Linux). The theme is applied again when the system palette or the high contrast setting changes (`SystemColorPalette.Changed`), or when the accent color changes: the accent resources `SystemAccentColor`, `SystemAccentColorLight1` to `3` and `SystemAccentColorDark1` to `3` are the accent colors of the platform palette (the upstream default blue where the platform has none), read when the dictionary is built.
- **Windows.** A window of an application with a mode gets `Style` set to the style of its type (`Window` or `NavigationWindow`) from the Fluent dictionary, when it has none, as the theme manager of WPF does when the native window exists (`SourceInitialized`).
- **Switching.** Controls that already exist show the values of the new dictionary after a switch between `None`, `Light`, `Dark` and `System`, or after a dictionary is replaced by hand: dynamic references in styles, triggers and templates, implicit styles and template bindings follow, static references keep their value. A control returns to the theme default style, and its template, when `None` removes the Fluent dictionary. A switch publishes one resource change and calls the backdrop and dark mode seams once per window. See [resource change propagation](resource-change-propagation.md).
- **Platform bound.** What WPF gets from the compositor of Windows is not implemented: the backdrop (Mica, acrylic), the dark title bar and the rounded corners. The seams are `WindowBackdropManager.BackdropHandler`, `BackdropSupport` and `DarkModeHandler` (internal delegates); without handlers the calls do nothing, and on Windows no handler is installed yet.

Verified on Linux. Not verified on Windows or macOS.
