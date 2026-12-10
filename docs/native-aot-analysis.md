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

This project was analyzed for net11.0 on 2026-12-05 and still has findings, so it does not import the file. The count is the number of distinct findings (file, line, column and message).

| Project | Findings | Where |
| --- | ---: | --- |
| `RPF.Wpf.Compatibility` | 9 | Loads the WPF assemblies of an installed runtime by path, which Native AOT cannot do |

`RPF.PresentationCore` and `RPF.Platform` reported no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the last analysis of net11.0 on 2026-12-06 (`DataObject` JSON data now goes through `RPF.DataObjectJsonResolverRegistry`, `ShaderEffectTypeRegistry` clones only registered types unless reflection discovery is on, and the application icon path no longer reads `Assembly.Location`). Both now import the file and build clean with the analyzers on. Neither project sets `IsAotCompatible`, since the analysis makes no claim about the assembly.

The generated registrations no longer produce findings. The generator records `System.Type`, the reflection types of the base class library and value types with annotated public members through an attribute reader instead of a registration that keeps all members; see `native-aot-type-registration.md`.

`RPF.PresentationFramework` reported four findings: three calls of the compiled markup loaders (`Application.LoadComponent`, `XpsSourceStreamLoader`, `NavigationContentLoader`), which the loader interfaces mark with `RequiresUnreferencedCode`, and `ObjectDataProvider`, which stored `object.GetType()` of an object instance in the annotated `ObjectType` (`IL2072`). The three loader calls now run only while `RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled` is on, which is a feature guard for `RequiresUnreferencedCode`; with the switch off they throw `NotSupportedException`, because compiled (BAML) markup names types, members and converters by string. `ObjectDataProvider` reads the type of an object instance only while the switch is on; with it off `ObjectType` stays null for an instance, the instance is still published, and calling a method on it reports `NotSupportedException` through `Error` (or throws for a synchronous provider), because the members of an arbitrary instance cannot be preserved. The project now imports the file.

`RPF.Reactive` and `RPF.Reactive.Ribbon` have no finding in their portable targets; their Windows targets compile against WPF on Windows and were not analyzed, so they do not import the file. The source generators, `RPF.Sdk` and `RPF.Xaml.Compiler` are build tools and are not analyzed.

`System.IO.Packaging` signatures were the last findings of `RPF.WindowsBase`: `new SignedInfo()` (`PackageDigitalSignature.CreateSignature`) and `Signature.LoadXml` (`SignatureXmlCodec.Parse`) each reported `IL2026` and `IL3050`, because the XML signature classes of `System.Security.Cryptography.Xml` are not trim or Native AOT compatible. Both calls are guarded by `RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled` and `RuntimeFeature.IsDynamicCodeSupported`. With either off, creating a signature (`PackageDigitalSignatureManager.Sign`) and reading an existing one (`PackageDigitalSignature.Signature`, so also verification) throw `NotSupportedException`; the digest and signature algorithms that RPF implements itself are unchanged. Signing and verifying packages under Native AOT is therefore not supported.

The third pass removed the findings of `DependencyPropertyDescriptor`, `AttachedPropertyBrowsableWhenAttributePresentAttribute`, `EventConverter`, `XamlValueConverter` and the package signatures (see [type registration](native-aot-type-registration.md#reflection-switches-in-windowsbase-and-systemxaml)). The fourth pass tied the XAML schema to the general `RPF.ReflectionFallbackEnabled` switch and registered the XAML namespaces of each assembly (see [registered XAML namespaces](xaml-namespace-manifests.md)). The feature guards of that switch are one property, `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`, whose `IL4000` is suppressed once with a justification because the analyzer rejects any expression that reads a runtime switch; the other guards delegate to it. `XamlWriterAttributeRegistry` now reads the registered type description when the general switch is off. `RPF.System.Xaml` and `RPF.WindowsBase` reported no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the analysis of net11.0 on Linux and now import the file. Code that only compiles on Windows was not analyzed. `RPF.WindowsBase.Facade` has no assembly of its own, its sources are compiled into `WindowsBase`.

Verified on Linux. Not verified on Windows or macOS.
