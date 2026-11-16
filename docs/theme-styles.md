# Theme styles

WPF gives every built-in control its look from the theme dictionary of the current system theme: a `Style` per control type, keyed by the
control's `DefaultStyleKey`, with a `ControlTemplate` and triggers. RPF finds and applies these theme styles the same way. The
dictionaries are built in C# instead of being loaded from BAML.

## Design

- **Where the dictionaries live.** As in WPF, each theme assembly holds its theme dictionary. For example, `PresentationFramework.Aero2`
  holds `themes/aero2.normalcolor`. The dictionary is built in C# under `Themes/Aero2/`, with one file per control family. Every family
  adds its resources to one `ResourceDictionary`, using the keys of `Aero2.NormalColor.xaml`: `typeof(Button)`, the dictionary's private
  one-character string keys, and `SystemParameters.FocusVisualStyleKey`. This keeps the theme code next to the chrome classes it uses,
  and it keeps PresentationFramework free of any one theme, as in WPF.
- **How PresentationFramework finds a dictionary without reflection over unknown types.** `System.Windows.SystemResources` is a port of
  WPF's `SystemResources`. It provides `FindThemeStyle` with its per-key cache, `FindResourceInternal` with the resource cache, and a
  `ResourceDictionaries` slot per assembly that records the theme location and the generic location. Where WPF loads a BAML resource,
  RPF uses a factory that the holding assembly registers with `SystemResources.RegisterThemeDictionary(assemblyName, resourceName,
  factory)`.
- **How a theme assembly registers.** The first time PresentationFramework needs the dictionary of the current theme, `SystemResources`
  does what WPF's `LoadExternalAssembly` does. It calls `Assembly.Load` with the name `PresentationFramework.<ThemeName>` and the version
  and public key of PresentationFramework. It then runs the static constructor of the provider type that the assembly names in its
  `[assembly: ThemeDictionaryProvider(typeof(...))]` attribute, where WPF runs the class constructor of `KnownTypeHelper`. No type is
  looked up by name. The attribute parameter is annotated so that trimming keeps the static constructor. A `[ModuleInitializer]` is not
  used because the analyzers forbid it in a library (CA2255). The dictionary itself is built the first time a resource is looked up in it.
  When it is built, its styles and templates are sealed and its freezables are frozen on that thread, so that every thread can share
  them, as with a BAML-loaded theme dictionary. Applications get the theme assemblies through the RPF SDK, which also roots
  `PresentationFramework.Aero2` for trimmed and Native AOT publishing. The test projects reference `PresentationFramework.Aero2` with an
  extern alias.
- **Custom control libraries.** The theme and generic dictionaries of any other assembly plug into the same lookup. They are found where
  the assembly's `ThemeInfoAttribute` declares them. A source-assembly dictionary is looked up in the assembly itself, and an
  external-assembly dictionary in `<Assembly>.<theme>` or `<Assembly>.generic`. The resource names are `themes/<theme>.<color>` and
  `themes/generic`, and the classic fallback is tried as WPF tries it. A library registers factories for these resource names, from the
  provider named by its `ThemeDictionaryProviderAttribute` or directly. The XAML compiler can later emit that registration for a compiled
  `themes/generic.xaml`. That step is not implemented in this phase.
- **The current theme.** `System.Windows.UxThemeWrapper` follows WPF's `UxThemeWrapper`. The theme name is `Aero2` with the color
  `NormalColor`. WPF maps Windows' "aero" to Aero2 on Windows 8 and later, and Linux and macOS use the same default. While
  `SystemParameters.HighContrast` is on, no visual style is active, so the classic theme (`themes/classic` in
  `PresentationFramework.classic`) is selected, as in WPF. A change in high contrast clears the caches and the loaded theme dictionaries.
  `SystemParameters.UxThemeName` and `UxThemeColor` still return `Aero` and `NormalColor`, which is what WPF returns on Windows 10 and 11.
  An internal `UxThemeWrapper.SetThemeOverride` selects another theme the way a system theme change does. Tests use it, as WPF's debug
  `ThemeNameOverride` setting is used.
- **Resolution order.** The resolution order is that of WPF's `StyleHelper.GetThemeStyle`. A local `Style` comes first, then an implicit
  style from the tree or the application, then the theme style. While `OverridesDefaultStyle` is true, an element has no theme style. A
  change to `DefaultStyleKey` or `OverridesDefaultStyle`, from any source including a style setter, makes the element find its theme style
  again, through the property-changed callback that WPF also registers. When the dictionaries have no style for a type key, the default
  value of the type's `Style` property metadata is used. `BasedOn` chains work inside a dictionary. Resources a theme style needs from its
  own dictionary are direct object references, which is the equivalent of `StaticResource`. `DynamicResource` lookups and `FindResource`
  reach the theme and generic dictionaries last, after the tree and the application, for every `ResourceKey`, including
  `ComponentResourceKey` and `SystemParameters.FocusVisualStyleKey`.
- **Coexistence with `DefaultControlStyle`.** The styles that RPF registers in code with `DefaultControlStyle` stand in for theme
  dictionary entries until their control families are ported. That includes the ribbon and the controls not ported yet. A registration
  for a type below the element's `DefaultStyleKey` wins, because such a control did not choose a key of its own (for example
  `CalendarDayButton`, which derives from `Button`). Then comes the theme dictionary style for the key. Then come the remaining
  registrations, found by the element's type. The ribbon's controls override `DefaultStyleKey` with their own types, so the ribbon keeps
  its own styles unchanged.
- **The old portable drawing.** When a control gets a theme template, the portable `OnRender` drawing and the indicator layout of its
  template-less state are removed. WPF has neither. Without a theme dictionary a control has no look, as in WPF.

## Ported control families

| Family | Source (`Aero2.NormalColor.xaml`) | Keys |
| --- | --- | --- |
| Focus visuals | lines 2185-2196 and 2240-2258 | `SystemParameters.FocusVisualStyleKey`, FocusVisual, OptionMarkFocusVisual |
| `Button`, `ToggleButton`, `RepeatButton` | lines 7200-7300: the button brushes and the shared button style | `typeof(Button)`, `typeof(ToggleButton)`, `typeof(RepeatButton)` |
| `CheckBox` | lines 7302-7386: the option mark brushes, style and template | `typeof(CheckBox)` |
| `RadioButton` | lines 4500-4578: the radio button brushes, style and template | `typeof(RadioButton)` |

`Button`, `ToggleButton`, `RepeatButton`, `CheckBox` and `RadioButton` now override `DefaultStyleKey` with their own types, as in WPF.

## Framework fixes this needed

- A literal value that a `FrameworkElementFactory` gives a template part now has the precedence of the template (`ParentTemplate`) rather
  than that of a local value, as in WPF. Before this change, a template trigger with a `TargetName` setter could not replace it, for
  example the `Opacity` of the option mark of a check box.
- A `ContentPresenter` nested inside another template part (for example inside the `Border` of a button template) now takes the content
  of its templated control when it is first measured, if template application has not given it the content yet. Before this change, the
  first measure of a templated button left out its content.

## Deviations from WPF

- `FindResource(typeof(Button))` does not return the theme style. A type key reaches the theme dictionaries only through the theme style
  lookup. This keeps the implicit style lookup from ever taking the theme style for an application style.
- If the theme assembly of the current theme registers no dictionary for PresentationFramework, `PresentationFramework.Aero2`'s
  `themes/aero2.normalcolor` is used instead of no theme style. This affects the classic theme used under high contrast, until the Classic
  theme is ported. WPF would find the classic dictionary there.
- The Windows visual style name is not read from `uxtheme.dll`. Every supported Windows version reports "aero", which maps to Aero2.
- When another thread asks for the theme style of an element, for example from `EndInit` on a worker thread, the answer comes from the
  `DefaultStyleKey` metadata of the element's type, because its local values cannot be read from that thread.
- `Button.IsDefaulted` is never true in RPF yet, because the property's key is never used. The template has the `IsDefaulted` trigger,
  but it cannot take effect.
- The face of `ComboBox` is an internal `Button`, so it now has the Aero2 button look until `ComboBox` gets its own Aero2 template.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.
