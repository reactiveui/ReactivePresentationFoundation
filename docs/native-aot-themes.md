# Themes in Native AOT

The default styles and templates of the built-in controls come from theme dictionaries that RPF builds in code (`src/RPF.PresentationFramework.Aero2` and the Aero, AeroLite, Classic, Luna and Royale assemblies; see [Theme styles](theme-styles.md)). In a Native AOT executable a control got no template, because PresentationFramework looked the theme assembly up by a name computed at run time, and an executable has no metadata for such a name.

## How a theme is found without reflection

1. Each dictionary class of a theme assembly has a static constructor that registers the dictionary factory (`SystemResources.RegisterThemeDictionary`, under the assembly name and resource name WPF uses, such as `PresentationFramework.Aero2` and `themes/aero2.normalcolor`), the source URIs of the dictionary, and the element types of its templates (`FrameworkElementFactoryTypeRegistry.Register(typeof(T))`, one call per type that a `FrameworkElementFactory` tree creates).
2. A module initializer (`<Class>.Initializer.g.cs` next to each dictionary class) runs that static constructor when the assembly is initialized. `tools/ThemeDictionaryGenerator` writes these files with the dictionaries; for the hand-written Aero2 dictionary it writes only this file (`--initializer-only`). The files are named `*.g.cs` because the analyzer rule against module initializers in libraries does not apply to generated code.
3. Looking up a theme style finds the registered factory first and only then falls back to loading the assembly by name (`SystemResources.LoadAssembly`), which is done only when the runtime supports dynamic code. A Native AOT executable never loads by name.

## What an application must reference

A theme assembly is part of the executable only if code refers to it. The module initializer runs once the assembly is part of the application. An application that uses no other type of the theme assembly calls its entry point once, for example at startup:

```csharp
RPF.Themes.Aero2Theme.Register();
```

The entry points are `RPF.Themes.AeroTheme`, `Aero2Theme`, `AeroLiteTheme`, `ClassicTheme`, `LunaTheme` (all three colors) and `RoyaleTheme`, each with one static `Register()` method that runs the static constructors of its dictionary classes (calling it again changes nothing). They are public types in an `RPF.*` namespace, additive to WPF, because the application has to call them; the registration entry point of PresentationFramework that they reach stays internal, as the theme assemblies see the internals of PresentationFramework. The RPF SDK already roots the Aero2 assembly for trimmed and Native AOT publishes (`TrimmerRootAssembly` in `Sdk.targets`); this change does not touch that.

Other theme assemblies are selected as in WPF, by merging a dictionary source (`/PresentationFramework.Luna;component/themes/Luna.NormalColor.xaml`), which finds the registered source URI.

## Registrations that a theme needs

A Native AOT executable can create only what the compiler saw by a `typeof`, so a theme names what it uses at the place that knows it:

- the element types of its `FrameworkElementFactory` trees (`FrameworkElementFactoryTypeRegistry.Register(typeof(T))`);
- the types that its string paths of bindings read: the scroll viewer style of a grid view binds `TemplatedParent.View.Columns`, so the Aero2 dictionary registers the property lookup and the initializer of `ScrollViewer`, `ListView` and `GridView` (`RuntimeTypeRegistry.RegisterPropertyLookup`, `RegisterInitializer`). The generated dictionaries contain the same string paths (`TemplatedParent.View.*`, `ActualHeight`, `ActualWidth`, `Name`); with the runtime-registration generator on, the generator registers the framework types, and the generated dictionaries are not yet given these registrations by their own tool (open, see below).

PresentationFramework registers the types of its own templates (the PresentationUI dictionary) with a `typeof` at the call; a `Type` taken from an array does not preserve the constructor. `DatePickerTextBox` binds its watermark through the dependency property instead of the CLR name.

## What the fixture covers

[`validation/ThemedControlsAot`](../validation/ThemedControlsAot/README.md) publishes a Native AOT executable with the Aero2 theme, and its 34 test cases create each built-in control with a theme style, apply the template, lay it out at a fixed size and check the template root and the named parts (Button to NavigationWindow). They pass with the runtime-registration generator on (the default). [`validation/XpsTextAot`](../validation/XpsTextAot/README.md) uses the Aero2 `DocumentViewer` template with the generator off.

## What is open

- The other theme assemblies are tested with `Register()` on the regular runtime (`tests/RPF.Themes.Tests`), not in a Native AOT executable. Their dictionaries are generated and have not been run in one.
- With the runtime-registration generator off, the controls other than the document viewer need the dependency property owners and CLR property lookups of the framework registered by hand; the generator does that.
- The tool does not yet write the property lookup registrations of the string paths of bindings into the generated dictionaries.
- The publish reports analysis warnings from the runtime-registration generator (`Enum.GetValues(Type)` in `RpfRuntimeRegistrations.g.cs`, including five in the Aero2 assembly) and from the XAML schema and collection-view registries; see the fixture README.
- Visual state changes (storyboards) and data bound items are not exercised.
- The Fluent theme (`PresentationFramework.Fluent`) is covered the same way: `RPF.Themes.FluentTheme.Register()` keeps the assembly in the executable, and `validation/ThemedControlsAot` loads its seven dictionaries by source and templates a representative set of controls (see its README for the observed results).

Verified on Linux x64. Not verified on Windows or macOS.
