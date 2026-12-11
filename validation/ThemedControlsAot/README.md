# Themed controls in Native AOT

This TUnit fixture publishes a Linux Native AOT executable that references `PresentationFramework` and the Aero2 theme assembly the way an application does (a project reference; the one line `RPF.Themes.Aero2Theme.Register()` in `ThemeSetup.cs` makes the assembly part of the executable). Its 34 test cases create a built-in control, put it in a fixed size grid, apply its template, measure and arrange it, and check that the template has a root, that the control has laid out, and that the template parts the control looks up by name exist:

Button, RepeatButton, ToggleButton, CheckBox, RadioButton, TextBox, PasswordBox, RichTextBox, Label, ComboBox (with items, the popup and its content; editable), ListBox (with item containers), ListView with a GridView, TreeView (with a nested item), TabControl, Menu and MenuItem (with the popup of the item), ContextMenu, ToolBar, StatusBar, ScrollViewer, ScrollBar, Slider, ProgressBar, Expander, GroupBox, ToolTip, Calendar, DatePicker, DataGrid (two columns, two rows), DocumentViewer, FlowDocumentReader, Frame, Window and NavigationWindow.

The Fluent theme has a second test class, `FluentThemedControlTests`: the seven dictionaries load by their pack source and controls with the Fluent light dictionary in their resources get the Fluent template (Button, CheckBox, TextBox, ComboBox, ListBox, ScrollViewer, Slider, ProgressBar, TabControl, Menu, DataGrid, Window, NavigationWindow).

Not covered: the Aero, AeroLite, Classic, Luna and Royale theme assemblies are not part of the fixture (they are covered by `tests/RPF.Themes.Tests` on the regular runtime, including the `Register()` entry points of each assembly), and neither are visual states and storyboards (the tests do not change the state of a control), data bound items, or loading XAML.

## What failed before, and why

Before this change the first test (a `Button`) failed with `button.Template == null`. Nothing throws to the caller. Instrumented publishes showed the chain:

1. `SystemResources.LoadAssembly` loaded the theme assembly with `Assembly.Load(new AssemblyName(...))`, a name computed at run time. In a Native AOT executable this throws `FileNotFoundException: Cannot load assembly 'PresentationFramework.Aero2, Version=10.0.0.0, ... No metadata found for this assembly.`, which the lookup caught and read as "this assembly has no dictionary", first for Aero2 and then for the classic fallback. The compiler generates reflection metadata for an assembly only when it can see a literal name (a literal `Assembly.Load("PresentationFramework.Aero2")` in the test made the load succeed).
2. Nothing referenced the theme assembly in code, so it was not part of the executable at all, and its static constructor and module initializer never ran. Referencing one type of it from code is enough to make the module initializer run, but the name based load still failed, as step 1 shows.

The element types of the templates were not the cause: the Aero2 dictionary registered its factory types in its static constructor, and running that constructor by hand in the executable worked.

## What the fix is

- Each theme assembly now has a module initializer for each of its dictionary classes (`<Class>.Initializer.g.cs`, written by `tools/ThemeDictionaryGenerator`; the Aero2 one with `--initializer-only`, because its dictionary is hand-written). It runs the static constructor of the dictionary class, which registers the dictionary factory, the source URIs and the element types of the templates, so the dictionary is found without loading anything by name.
- An application that uses no other type of a theme assembly keeps the assembly in the executable by calling `RPF.Themes.<Theme>Theme.Register()` (`AeroTheme`, `Aero2Theme`, `AeroLiteTheme`, `ClassicTheme`, `LunaTheme`, `RoyaleTheme`); these are RPF additions to WPF (see [Native AOT themes](../../docs/native-aot-themes.md)).
- `SystemResources.LoadAssembly` skips the lookup by name when dynamic code is not supported; the lookup stays as the fallback elsewhere.
- Where the framework or a theme builds something that a Native AOT executable cannot find by name, it now names it: `DatePickerTextBox` binds its watermark through the dependency property, not the CLR name; `PresentationUIResources` registers its element types with `typeof` at the call (a `Type` taken from an array does not preserve the constructor); the Aero2 dictionary registers the property lookups of the types that its `TemplatedParent.View.Columns` bindings read.

## Warnings

The publish has `IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors` set to `false`, because the XAML schema registries, the collection-view registries and the code that the runtime-registration generator writes report analysis warnings that belong to other areas. With the generator at its default (on) the publish reports 27 IL2026 and 450 IL3050 warnings (ILCompiler 10.0.15, net10.0, 2026-12-11). All 450 IL3050 are `Enum.GetValues(Type)` in the `RpfRuntimeRegistrations.g.cs` of PresentationFramework (177), PresentationCore (170), WindowsBase (39), ReachFramework (31), System.Printing (19), UIAutomationProvider (9) and the Aero2 assembly (5); the 27 IL2026 are in the opt-in reflection fallbacks of `src/RPF.System.Xaml`, `CollectionViewTypeRegistry.cs` and `ValueSerializer.Discovery.cs`. None is in the theme lookup code or the theme dictionaries; the Aero2 ones come from the generator that registers enum types, not from theme code, and are open. With `-p:RPFEnableRuntimeRegistrationGenerator=false` the publish reports only the IL2026 warnings.

## Results

On Linux x64, SDK `11.0.100` (the ILCompiler package is 10.0.15):

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-themed-controls-aot.XXXXXX")
dotnet publish validation/ThemedControlsAot/ThemedControlsAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64
"$artifact_dir/publish/ThemedControlsAot/release_linux-x64/ThemedControlsAot" --progress off --minimum-expected-tests 30
```

- Generator on (the command above): the publish succeeds with the warnings above and all 54 test cases pass.
- Generator off (`-p:RPFEnableRuntimeRegistrationGenerator=false` added to the publish command): the publish succeeds, but most test cases fail. Nothing registers the dependency property owners and CLR property lookups of the framework types, and that is the job of the generator; the controls then fail in the first binding path lookup (`Type 'System.Windows.Controls.ContentControl' needs RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(T))`). The theme template itself is found in that mode too (`validation/XpsTextAot` shows a `DocumentViewer` working with the generator off).

Windows and macOS were not tested.

## Fluent theme

`FluentThemedControlTests` (20 cases: the seven dictionaries of `PresentationFramework.Fluent` by their pack source, and Button, CheckBox, TextBox, ComboBox, ListBox, ScrollViewer, Slider, ProgressBar, TabControl, Menu, DataGrid, Window and NavigationWindow with the Fluent light dictionary in their resources) runs in the same executable. The project references `PresentationFramework.Fluent`, and `ThemeSetup` calls `RPF.Themes.FluentTheme.Register()`. Observed on Linux x64 with the publish command above (SDK `11.0.100`, ILCompiler 10.0.15, generator on): the publish succeeds with 27 IL2026 and 450 IL3050 warnings (2026-12-11), none in `PresentationFramework.Fluent` (it has no enum for the registration generator) or in code of the theme lookup; the 70 more IL3050 than before the Fluent case are `Enum.GetValues(Type)` calls in the registration code that the generator writes for the framework assemblies after the latest changes of other contributors. all 54 test cases pass. `CalendarGetsItsThemeTemplate` of the Aero2 case failed before 2026-12-11 (`Type 'System.Windows.Controls.Calendar' needs RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))`), because `CalendarItem` bound the style of its buttons by the CLR name of a `Calendar` property; it now binds through the dependency property.

The Fluent dictionaries needed one registration in Native AOT: the string paths of their bindings (`TemplatedParent.View.Columns` of the grid view templates, the command of the text box template, `TemplatedParent` of the menu item templates) read properties of `Menu`, `TextBox`, `ScrollViewer`, `ListView`, `GridView` and `GridViewColumnHeader`, which `FluentPropertyLookups.Initializer.g.cs` registers (module initializer). The pack URI scheme is registered by the theme manager before it builds a source.

Verified on Linux. Not verified on Windows or macOS.
