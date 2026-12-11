# Native AOT analysis in the build

RPF code is written to work under Native AOT and trimming wherever that is possible: no reflection over types the compiler cannot see, no code generated at run time, no dependence on the files of the application. Code that cannot avoid this says so with `RequiresUnreferencedCode` or `RequiresDynamicCode`, so that its callers are warned.

## Projects that are checked on every build

A project that is free of such code imports `build/NativeAotAnalysis.props`. The import turns on the trim, Native AOT and single-file analyzers of the .NET SDK, and because warnings are errors in this repository, new code that Native AOT cannot handle fails the build.

| Project | Assembly |
| --- | --- |
| `RPF.PresentationFramework.Aero`, `.Aero2`, `.AeroLite`, `.Classic`, `.Luna`, `.Royale`, `.Fluent` | The theme assemblies |
| `RPF.Ribbon` | `System.Windows.Controls.Ribbon` |
| `RPF.System.Printing`, `RPF.System.Printing.Full` | `System.Printing` |
| `RPF.ReachFramework`, `RPF.ReachFramework.Full` | `ReachFramework` |
| `RPF.PresentationUI`, `RPF.System.Windows.Presentation`, `RPF.WindowsBase.LegacyShim` | `PresentationUI`, `System.Windows.Presentation` and the legacy `WindowsBase` shim |
| `RPF.WindowsBase`, `RPF.System.Xaml` | `WindowsBase` and `System.Xaml` |
| `RPF.UIAutomationTypes`, `RPF.UIAutomationProvider`, `RPF.UIAutomationClient`, `RPF.UIAutomationClientSideProviders` | The UI Automation assemblies |
| `RPF.Accessibility`, `RPF.Linux.AtSpi`, `RPF.Linux.DBus` | The accessibility mirror and its Linux bridge |
| `RPF.Media`, `RPF.Rendering`, `RPF.Rendering.Skia`, `RPF.Gpu`, `RPF.Viewport`, `RPF.Native` | Text, imaging and rendering |
| `RPF.PresentationCore`, `RPF.Platform` | `PresentationCore` and the platform abstraction |
| `RPF.PresentationFramework` | `PresentationFramework` |
| `RPF.Wpf.Skia` | `RPF.Wpf.Skia` |
| `RPF.Baml` | `RPF.Baml` |
| `RPF.Wpf.Compatibility` | `RPF.Wpf.Compatibility`, the host that runs an application through an isolated load context |
| `RPF.Platform.Input`, `RPF.Platform.Linux`, `RPF.Wayland`, `RPF.Input.Manipulations` | Input and the Linux platform layer |

The analysis makes no claim about an assembly. It does not mark the assembly as trimmable or as compatible with Native AOT, so applications are trimmed as before, and it does not replace publishing an application with Native AOT and running it. `RPF.Core` and `RPF.Browser.Servo` go further and declare `IsAotCompatible`.

## Adding a project

Build the project once with the analyzers on:

```bash
dotnet build src/<Project>/<Project>.csproj -c Release --no-dependencies --no-incremental -p:IsAotCompatible=true
```

The repository treats these findings as errors, so a failing dependency stops the build; add `-p:TreatWarningsAsErrors=false -p:DiscoverEditorConfigFiles=false` to see the findings of every project in one run. When the build reports no `IL2xxx` or `IL3xxx` findings, add the import after the first property group of the project file:

```xml
<Import Project="../../build/NativeAotAnalysis.props" />
```

## Projects that are not checked yet

No project that builds on Linux and ships an assembly of its own is left with findings. The ones that do not import the file are the two Windows-targeting Reactive projects (below) and the build tools.

`RPF.Wpf.Compatibility` reported 9 findings in the analysis of net11.0 on 2026-12-05 (and again on 2026-12-11): `Assembly.Location` (`IL3000`) in `Launch` and `LaunchAsync`, `AssemblyLoadContext.LoadFromAssemblyPath` (`IL2026`) in the load context and the host, `Assembly.GetType(String, Boolean)` (`IL2026`) and `Type.GetMethod` on the type it returns (`IL2075`). They are inherent: the host loads the application assembly by path into an isolated load context and finds the entry method by name, which a trimmed, single-file or Native AOT application cannot do. The four public entry points (`Launch`, `LaunchAsync`, `Run`, `RunAsync`) now carry `RequiresUnreferencedCode` and `RequiresAssemblyFiles`, so that a caller is warned, and `CompatibilityLoadContext` carries `RequiresUnreferencedCode` as a whole (its `Load` override cannot carry the attribute, because the analyzer requires the overridden member to carry it as well, `IL2046`). No suppression was added. The project now imports the file. The portable launcher that the XAML compiler generates for an `Application` root still calls `LaunchAsync`, so an application published with Native AOT that uses it fails at start, because `Assembly.Location` is empty there; that is open (see "Native AOT publish of the themed controls" below).

`RPF.PresentationCore` and `RPF.Platform` reported no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the last analysis of net11.0 on 2026-12-06 (`DataObject` JSON data now goes through `RPF.DataObjectJsonResolverRegistry`, `ShaderEffectTypeRegistry` clones only registered types unless reflection discovery is on, and the application icon path no longer reads `Assembly.Location`). Both now import the file and build clean with the analyzers on. Neither project sets `IsAotCompatible`, since the analysis makes no claim about the assembly.

The generated registrations no longer produce findings. The generator records `System.Type`, the reflection types of the base class library and value types with annotated public members through an attribute reader instead of a registration that keeps all members; see `native-aot-type-registration.md`.

`RPF.PresentationFramework` reported four findings: three calls of the compiled markup loaders (`Application.LoadComponent`, `XpsSourceStreamLoader`, `NavigationContentLoader`), which the loader interfaces mark with `RequiresUnreferencedCode`, and `ObjectDataProvider`, which stored `object.GetType()` of an object instance in the annotated `ObjectType` (`IL2072`). The three loader calls now run only while `RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled` is on, which is a feature guard for `RequiresUnreferencedCode`; with the switch off they throw `NotSupportedException`, because compiled (BAML) markup names types, members and converters by string. `ObjectDataProvider` reads the type of an object instance only while the switch is on; with it off `ObjectType` stays null for an instance, the instance is still published, and calling a method on it reports `NotSupportedException` through `Error` (or throws for a synchronous provider), because the members of an arbitrary instance cannot be preserved. The project now imports the file.

`RPF.Reactive` and `RPF.Reactive.Ribbon` have no finding in their portable targets; their Windows targets compile against WPF on Windows and were not analyzed, so they do not import the file. The source generators, `ReactiveUI.RPF.Sdk` and `RPF.Xaml.Compiler` are build tools and are not analyzed.

The third pass removed the findings of `DependencyPropertyDescriptor`, `AttachedPropertyBrowsableWhenAttributePresentAttribute`, `EventConverter`, `XamlValueConverter` and the package signatures (see [type registration](native-aot-type-registration.md#reflection-switches-in-windowsbase-and-systemxaml)). The fourth pass tied the XAML schema to the general `RPF.ReflectionFallbackEnabled` switch and registered the XAML namespaces of each assembly (see [registered XAML namespaces](xaml-namespace-manifests.md)). The feature guards of that switch are one property, `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`, whose `IL4000` is suppressed once with a justification because the analyzer rejects any expression that reads a runtime switch; the other guards delegate to it. `XamlWriterAttributeRegistry` now reads the registered type description when the general switch is off. `RPF.System.Xaml` and `RPF.WindowsBase` reported no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the analysis of net11.0 on Linux and now import the file. Signing, countersigning and verifying package signatures need no reflection and no dynamic code: RPF builds and reads the `ds:Signature` XML with its own envelope model (`SignatureEnvelope`) and does not use `SignedInfo`, `Signature.LoadXml` or `SignedXml`. The only member that still needs them is the `PackageDigitalSignature.Signature` getter, which WPF types as `System.Security.Cryptography.Xml.Signature`; it carries `RequiresUnreferencedCode` and `RequiresDynamicCode`, and nothing in RPF calls it (see [package digital signatures](package-digital-signatures.md)). Code that only compiles on Windows was not analyzed. `RPF.WindowsBase.Facade` has no assembly of its own, its sources are compiled into `WindowsBase`.

## Findings per project, 2026-12-11

The analysis ran project by project on Linux with `dotnet build src/<Project>/<Project>.csproj -c Release -f net11.0 --no-dependencies --no-incremental -p:IsAotCompatible=true -p:TreatWarningsAsErrors=false -p:DiscoverEditorConfigFiles=false`. Building several projects in one invocation with a global `TargetFramework` does not report the `IL` findings; use the form above.

| Projects | Findings before | Findings after |
| --- | --- | --- |
| The 43 projects that already import the file (every project in the table above except `RPF.Wpf.Compatibility`, plus `RPF.Core` and `RPF.Browser.Servo`) | 0 | 0 |
| `RPF.Wpf.Compatibility` | 9 | 0 |

## Native AOT publish of the themed controls

The analyzers see one method at a time; the ILCompiler sees the whole program. `validation/ThemedControlsAot` (net10.0, `linux-x64`, ILCompiler 10.0.15, warnings not errors) publishes the framework, the themes and 54 test cases as a Native AOT executable.

| | Before | After |
| --- | --- | --- |
| Test cases passed | 53 of 54 | 54 of 54 |
| `IL2026` | 27 | 27 |
| `IL3050` | 450 | 450 |

The failing case was `CalendarGetsItsThemeTemplate`: `CalendarItem` bound the style of its day and period buttons by the CLR name of a `Calendar` property, which a Native AOT executable can only resolve after `RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Calendar))`. The buttons now bind through the dependency property (`Calendar.CalendarDayButtonStyleProperty`, `Calendar.CalendarButtonStyleProperty`), as `DatePickerTextBox` does, and nothing needs registering.

What the publish still reports, and why it is left open:

- 450 `IL3050`, all `Enum.GetValues(Type)` inside `RpfGeneratedRuntimeRegistrations.Initialize()` (PresentationFramework 177, PresentationCore 170, WindowsBase 39, ReachFramework 31, System.Printing 19, UIAutomationProvider 9, Aero2 5). The generator writes `RuntimeTypeRegistration<TEnum>.RegisterConverter()` for every declared enum and for the type of every property and field of the source types, private ones included, because the private field types give the runtime type of a property lookup. For an enum the call reaches `TypeDescriptionProvider.RegisterType<TEnum>()` of the .NET 10 base class library, which is annotated as needing dynamic code. Skipping the enums would drop the converter registration that the type descriptor relies on, so the generator is unchanged; this is an owner decision. Only the net10.0 publish was run; no .NET 11 data point exists, because the fixture has no net11.0 target.
- 27 `IL2026`, all in the opt-in reflection fallbacks: `XamlSchemaMemberRegistry` 11, `XamlCollectionSchemaRegistry` 4, `CollectionViewTypeRegistry` 2, `ValueSerializer.Discovery` 2, and one each in `XamlAttributeTypeNameRegistry`, `XamlCollectionMethodRegistry`, `XamlDependencyPropertyFieldRegistry`, `XamlDictionaryEntryRegistry`, `XamlPrivateAccessTypeRegistry`, `XamlShouldSerializeRegistry` and `XamlType.Reflection`. Their per-registry switches default to on and the default `PublishAot` targets switch off only `RPF.ReflectionFallbackEnabled`; turning each registry switch off by default for a Native AOT publish is an owner decision.
- `tests/RPF.Aot.Smoke`, which is strict (`IlcTreatWarningsAsErrors`), fails its publish on both target frameworks with the same `IL3050` of the generated enum registrations in PresentationCore (170), WindowsBase (39) and UIAutomationProvider (9). The failure is in the generated code of assemblies that this pass did not touch.
- The portable launcher that the XAML compiler generates for an `Application` root calls `WpfCompatibilityHost.LaunchAsync`, which loads the application assembly by path. Native AOT has no such file, so an application published with Native AOT that uses the generated launcher fails at start. The generator is unchanged; a direct call of the application entry when dynamic code is not supported is the direction.

Verified on Linux. Not verified on Windows or macOS.
