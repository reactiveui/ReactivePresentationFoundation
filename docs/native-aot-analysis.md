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

`RPF.Wpf.Compatibility` reported 9 findings in the analysis of net11.0 on 2026-12-05 (and again on 2026-12-11): `Assembly.Location` (`IL3000`) in `Launch` and `LaunchAsync`, `AssemblyLoadContext.LoadFromAssemblyPath` (`IL2026`) in the load context and the host, `Assembly.GetType(String, Boolean)` (`IL2026`) and `Type.GetMethod` on the type it returns (`IL2075`). They are inherent: the host loads the application assembly by path into an isolated load context and finds the entry method by name, which a trimmed, single-file or Native AOT application cannot do. The four public entry points (`Launch`, `LaunchAsync`, `Run`, `RunAsync`) now carry `RequiresUnreferencedCode` and `RequiresAssemblyFiles`, so that a caller is warned, and `CompatibilityLoadContext` carries `RequiresUnreferencedCode` as a whole (its `Load` override cannot carry the attribute, because the analyzer requires the overridden member to carry it as well, `IL2046`). No suppression was added. The project now imports the file. The portable launcher that the XAML compiler generates for an `Application` root calls `LaunchAsync` where dynamic code is supported and calls the application entry directly where it is not, as under Native AOT, where `Assembly.Location` is empty (see "Native AOT publish of the themed controls" below).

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

The analysis ran again after the Native AOT findings batch of the same day (Linux, SDK 11.0.100, `net11.0`, same command, after building every project and its dependencies without errors). It covered 42 projects: the 40 that import `build/NativeAotAnalysis.props` and `RPF.Core` and `RPF.Browser.Servo`, which set the property in their own project files. The analyzers reported 0 `IL` findings and 0 errors in each of the 42 projects, so the changes to the registration generator, the type registry, the 12 fallback registries and the XAML compiler launcher introduced none. The first pass reported 44 projects (43 plus `RPF.Wpf.Compatibility`); this pass lists 42 by name, and the difference of two was not investigated, so treat the 42 as the checked set.

## Native AOT publish of the themed controls

The analyzers see one method at a time; the ILCompiler sees the whole program. `validation/ThemedControlsAot` (net10.0, `linux-x64`, ILCompiler 10.0.15, SDK 11.0.100) publishes the framework, the themes and 54 test cases as a Native AOT executable.

| | Before (2026-12-11, first pass) | After (2026-12-11, second pass) |
| --- | --- | --- |
| Test cases passed | 54 of 54 | 54 of 54 |
| `IL2026` | 27 | 0 |
| `IL3050` | 450 | 0 |

The publish of the second pass prints no warning of any kind. The strict fixture `tests/RPF.Aot.Smoke` (`IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors`) published on `linux-x64` for both target frameworks and its 15 test cases passed in the published executable: net10.0 (ILCompiler 10.0.15) 15 of 15 and net11.0 (ILCompiler 11.0.0) 15 of 15. Before the pass the same publishes failed with `IL3050`.

What changed, and why each finding is gone without a suppression:

- **450 `IL3050` in the generated registrations.** The cause is the annotation of the BCL, not the enums: a generic parameter or argument that asks for `DynamicallyAccessedMemberTypes.PublicMethods` keeps the public static methods that an enum inherits from `System.Enum`, among them `Enum.GetValues(Type)`, which needs dynamic code. `RuntimeTypeRegistration<TEnum>.RegisterConverter()` reaches that through `TypeDescriptor.RegisterType<TEnum>()`. A probe published with ILCompiler 10.0.15 showed that an enum needs no such registration: the type descriptor already returns the `EnumConverter`, the standard values and the attributes (including `[Flags]`) of an unregistered enum, and `ConvertFromString("A, B")` works. The generator now writes `RuntimeEnumRegistration<TEnum>.Register(static () => new TEnum[] { ... })` for each enum, a typed table of the values in the order of `Enum.GetValues` (an enum with equal values uses `Register()`, which reads `Enum.GetValues<TEnum>()`). Nothing walks the enum at startup, the table is read lazily and each read returns a new array, and the registry, the parse lookup and the DataGrid enum columns keep their behavior (see [type registration](native-aot-type-registration.md#enums)). A WindowsBase that predates `RuntimeEnumRegistration<TEnum>` keeps the previous registration.
- **13 more `IL3050` that the strict fixture showed.** `XamlValueSerializerRegistry.RegisterValueType` asks for all members of the value type; for a type that declares an enum (`Matrix`, and every `Freezable` and `DependencyObject` subclass, whose base classes declare enums) that keeps `Enum.GetValues(Type)` too. The generator now records such a type with an attribute reader (`RegisterValueTypeAttributeReader`), which reports the `TypeConverter` and `ValueSerializer` attributes declared on the type and its base classes, as it already did for `System.Type` and for types with annotated members.
- **27 `IL2026` in the opt-in reflection fallbacks.** Each registry switch (`RPF.XamlSchemaMemberReflectionFallbackEnabled` and the others) now defaults to on for an ordinary .NET application and off when `RuntimeFeature.IsDynamicCodeSupported` is false, and the build assets substitute it as `false` for `PublishAot` (see [type registration](native-aot-type-registration.md#native-aot-defaults-of-the-fallback-switches)). The guarded reflection is removed from the executable; the existing `IL4000` suppression of `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled` is the only one, and none was added.
- **The generated launcher.** The portable launcher that the XAML compiler generates for an `Application` root (`RpfApplicationLauncher.Main`) now calls the application entry (`<Application>.RunPortable()`) directly when `RuntimeFeature.IsDynamicCodeSupported` is false, and calls `WpfCompatibilityHost.LaunchAsync` otherwise. `LaunchAsync` loads the application assembly by path and needs `Assembly.Location`, which a Native AOT executable does not have. The `[STAThread]` entry and the blocking wait are unchanged. Two tests in `tests/RPF.Sdk.Tests` compile the generated launcher and run it with the switch on and off; a third checks the generated source.

Not shown by these runs: the fixture has a net10.0 target only, so the themed controls were not published with ILCompiler 11.0.0 (the smoke fixture covers `WindowsBase` and `PresentationCore` on net11.0). Only `linux-x64` was published. An application published with Native AOT now starts with the opt-in fallbacks off, so it must register what it needs (the generator does for the types it can see), as the registries report in their `NotSupportedException` messages.

## Strict publish and suppressions, 2026-12-16

The Native AOT publishes of this pass ran on Linux x64 with SDK 11.0.101 and the local package cache (the ILCompiler and runtime packs for `net10.0` 10.0.16 and `net11.0` 11.0.1 restore offline), with `IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors` on. "Before" is the checkout at `87c50900`; "after" is the checkout with the change below.

| Fixture | Target | Before | After |
| --- | --- | --- | --- |
| `validation/FileDialogs/AotSmoke` (default configuration, the one that failed with 440 `IL3050` and 32 `IL2026` on 6 and 7 December) | `net11.0` | 0 diagnostics, executable of 49,427,944 bytes | 0 diagnostics, executable of 49,427,912 bytes; the file dialog test project reports 1 passed, 1 skipped (the skipped case needs a display) |
| the same with `RPFRegisteredOnlySmoke=true` | `net11.0` | 0 diagnostics, configuration test 1 of 1 | 0 diagnostics, configuration test passed (1 passed, 1 skipped) |
| the same, default configuration | `net10.0` | not measured | 0 diagnostics |
| `tests/RPF.Aot.Smoke` | `net11.0` | 0 diagnostics, 15 of 15 | 0 diagnostics, 15 of 15 |
| `tests/RPF.Aot.Smoke` | `net10.0` | not measured | 0 diagnostics, 15 of 15 |

The failures that the inventory recorded on 6 and 7 December (generated enum registration and the XAML reflection fallbacks) are gone at `87c50900`: the typed enum tables and the Native AOT defaults of the fallback switches (commit `4bcf091f`) removed them. The same fixture with `PublishAot` and every RPF assembly rooted (`TrimmerRootAssembly` for `WindowsBase`, `PresentationCore`, `PresentationFramework` and `System.Xaml`) reports no diagnostic in an RPF assembly, before and after; three assemblies that RPF references report warnings once the whole of RPF is rooted: `System.Formats.Nrbf` (`IL3053`; 18 `IL3051` for the derived members of `SZArrayRecord<T>.Deserialize`), `System.Linq.Expressions` (`IL3053`; 3 `IL3050` for `DynamicObject` binders) and `System.Configuration.ConfigurationManager` (`IL2104`; 1 `IL2026`, 2 `IL2057`, 1 `IL2067`, 1 `IL2070` in `TypeUtil`). They are outside the RPF code and appear only when the whole of RPF is rooted; the default smoke publishes reach none of them. The analyzers report no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the projects built for this pass (the dependency chain of `PresentationFramework` for `net10.0` and `net11.0`, the test and benchmark projects, and `RPF.Reactive` for `net11.0`), all with warnings as errors; `RPF.Reactive.Ribbon` and `RPF.WindowsBase.Facade` were not analyzed in this pass because their dependencies were not built.

### One feature guard

The owner decision of this pass allows one `IL4000` suppression, on `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`. The checkout carried ten more, one on the `ReflectionFallbackEnabled` property of each registry that has its own switch (`XamlSchemaMember`, `XamlCollectionSchema`, `XamlCollectionMethod`, `XamlDependencyPropertyField`, `XamlDictionaryEntry`, `XamlPrivateAccess`, `XamlShouldSerialize`, `XamlAttributeTypeName`, `ValueSerializer` and `CollectionView`). They are gone. The analyzer accepts as the body of a feature guard only another feature guard (a probe with `&&`, `||`, a field, a helper call and an `if` all report `IL4000`), so a registry property cannot read its own switch and be a guard. The registry properties are now plain feature switches, and each guarded call checks the one guard together with the switch of the registry (`ConverterReflectionFallbackEnabled && FallbackSwitchEnabled`), which the call-site analysis accepts (it supports `&&` in the condition). The behavior change is in [type registration](native-aot-type-registration.md#fallback-switches-and-the-feature-guard): a registry fallback is on only while the general switch is on too, so a trimmed application that is not published with Native AOT no longer keeps the registry fallbacks (the build assets turn the general switch off for it) and must register its types, as for Native AOT. `ReflectionFallbackGeneralSwitchTests` checks the conjunction for all ten registries and that reading the gates allocates nothing.

The cost of the conjunction in a managed run is removed by reading the general switch once. A first version of the change read both switches from the runtime on every gate, which doubled the cost of `RegistryGates` of `benchmarks/RPF.FallbackGuard.Benchmarks` (319 ns to 620 ns on `net10.0`, 355 ns to 686 ns on `net11.0`). `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled` now keeps the value of `RPF.ReflectionFallbackEnabled` after its first read, so a gate asks the runtime for its own switch only. Measured interleaved against `87c50900` in two rounds per runtime, `RegistryGates` is 312.1 +/- 4.5 ns (baseline) and 317.5 +/- 3.5 ns (change) on `net10.0` in round 1, 301.7 +/- 4.6 and 307.0 +/- 3.8 in round 2, and 345.2 +/- 3.8 and 360.9 +/- 7.0 on `net11.0` in round 1, 338.9 +/- 5.7 and 346.6 +/- 4.8 in round 2: inconclusive on `net10.0` and in round 2 on `net11.0` (intervals overlap), slower by 15.7 ns for ten gates in round 1 on `net11.0`, which is at most about 1.6 ns per gate. `SchemaMembers` and `ParseGraph` stay inconclusive. The behavior that the cache costs is that a change of `RPF.ReflectionFallbackEnabled` made with `AppContext.SetSwitch` after the first gate is not seen; see [type registration](native-aot-type-registration.md#fallback-switches-and-the-feature-guard). The strict publishes above were repeated on the final code with the same result.

`CreateRegistered` of the package signature algorithms no longer carries an `IL2026` suppression: its feature-guard check already covers the `CryptoConfig.CreateFromName` call.

### Suppressions that remain

None of these was added in this pass; each is tied to a WPF contract or to a base class annotation, so removing it needs a decision.

| Member | Rule | Why it remains |
| --- | --- | --- |
| `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled` | `IL4000` | The one allowed suppression: the analyzer accepts no expression that reads a runtime switch as the body of a feature guard. |
| `DependencyPropertyDescriptor.Converter`, `GetChildProperties`, `GetEditor` | `IL2046` | The base `PropertyDescriptor` members carry `RequiresUnreferencedCode`; WPF's public overrides do not, and the attribute would change the metadata of the public override. |
| `NullableBoolConverter` constructor (assembly level) | `IL2026` | The `NullableConverter` base constructor carries `RequiresUnreferencedCode`; annotating the public constructor would warn every caller and every `TypeConverterAttribute` use. |
| `SerializerDescriptor` constructor, `OpenTypeApplicationFontResource.GetAssemblyLocation` | `IL3000` | WPF exposes `Assembly.Location` unchanged; an empty value is the correct result for a bundled or Native AOT assembly. |
| `UIElement.GetDelegateInvokeMethod` | `IL2070` | The `Invoke` method of a delegate type is always preserved by the trimmer; the lookup takes an arbitrary delegate type from a handler instance. |

Verified on Linux. Not verified on Windows or macOS.
