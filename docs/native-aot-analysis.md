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
| `RPF.UIAutomationTypes`, `RPF.UIAutomationProvider`, `RPF.UIAutomationClient`, `RPF.UIAutomationClientSideProviders` | The UI Automation assemblies |
| `RPF.Accessibility`, `RPF.Linux.AtSpi`, `RPF.Linux.DBus` | The accessibility mirror and its Linux bridge |
| `RPF.Media`, `RPF.Rendering`, `RPF.Rendering.Skia`, `RPF.Gpu`, `RPF.Viewport`, `RPF.Native` | Text, imaging and rendering |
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

These were analyzed for net11.0 on 2026-12-05 and still have findings, so they do not import the file. The count is the number of distinct findings (file, line, column and message).

| Project | Findings | Where |
| --- | ---: | --- |
| `RPF.WindowsBase` | 17 | `DependencyPropertyDescriptor` (`IL2026`, `IL2070`), the package signatures (`SignedXml`, `IL2026`, `IL3050`), `RuntimeTypeRegistry` (`IL4000`) and `XamlWriterAttributeRegistry` |
| `RPF.PresentationFramework` | 4 | Three calls of the compiled markup loaders (`Application`, `XpsSourceStreamLoader`, `NavigationContentLoader`), which the loader interfaces mark with `RequiresUnreferencedCode`, and `ObjectDataProvider`, which stores `object.GetType()` of an object instance in the annotated `ObjectType` (`IL2072`; the return value of `GetType` cannot be annotated, and marking the public `ObjectInstance` setter would change the public surface) |
| `RPF.System.Xaml` | 9 | `XamlSchemaContext` (types by name, `IL2026`, `IL2055`), `EventConverter`, `XamlValueConverter`, and four feature guards whose body the analyzer cannot verify (`IL4000`) |
| `RPF.Wpf.Compatibility` | 9 | Loads the WPF assemblies of an installed runtime by path, which Native AOT cannot do |
| `RPF.WindowsBase.Facade` | 2 | `AttachedPropertyBrowsableWhenAttributePresentAttribute` |

`RPF.PresentationCore` and `RPF.Platform` reported no `IL2xxx`, `IL3xxx` or `IL4xxx` finding in the last analysis of net11.0 on 2026-12-06 (`DataObject` JSON data now goes through `RPF.DataObjectJsonResolverRegistry`, `ShaderEffectTypeRegistry` clones only registered types unless reflection discovery is on, and the application icon path no longer reads `Assembly.Location`). They do not import the file yet.

The generated registrations no longer produce findings. The generator records `System.Type`, the reflection types of the base class library and value types with annotated public members through an attribute reader instead of a registration that keeps all members; see `native-aot-type-registration.md`.

`RPF.Reactive` and `RPF.Reactive.Ribbon` have no finding in their portable targets; their Windows targets compile against WPF on Windows and were not analyzed, so they do not import the file. The source generators, `RPF.Sdk` and `RPF.Xaml.Compiler` are build tools and are not analyzed.

Verified on Linux. Not verified on Windows or macOS.
