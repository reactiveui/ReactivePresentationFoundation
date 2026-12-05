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
| `RPF.WindowsBase` | 119 | 102 in the generated value serializer and runtime registrations (`IL2111`, `IL2026`); the rest in `DependencyPropertyDescriptor`, the package digital signatures (`SignedXml`), `RuntimeTypeRegistry` and `XamlWriterAttributeRegistry` |
| `RPF.PresentationFramework` | 105 | 89 in the generated value serializer and runtime registrations; the rest in the XAML and BAML type mapping (`XamlTypeMapper`, `Baml2006Tables`, `BamlMapTable`, `BamlTreeUpdateMap`), `ObjectDataProvider`, `PropertyGroupDescription`, `SerializerDescriptor`, `EventSetterHandlerConverter` and the script interop |
| `RPF.System.Xaml` | 83 | 68 in the generated schema member registrations; the rest in `XamlSchemaContext` (types by name, generic and array types made at run time), `ArrayExtension`, `XamlArrayRegistry`, `XamlValueConverter`, `EventConverter` and four feature guards (`IL4000`) |
| `RPF.Baml` | 28 | 10 in the generated runtime registrations; the rest in `BamlDocumentReader` and `BamlComponentLoader` (types, members and converters by name) |
| `RPF.PresentationCore` | 15 | 10 in the generated runtime registrations, `DataObject.SetDataAsJson` and `TryGetData`, which serialize any type with reflection-based JSON (`IL2026`, `IL3050`), and `ShaderEffectTypeRegistry` (`IL2026`) |
| `RPF.Wpf.Compatibility` | 9 | Loads the WPF assemblies of an installed runtime by path, which Native AOT cannot do |
| `RPF.WindowsBase.Facade` | 2 | `AttachedPropertyBrowsableWhenAttributePresentAttribute` |
| `RPF.Platform` | 1 | `PlatformWpfWindow.ApplyApplicationIcon` reads `Assembly.Location` (`IL3000`) |

Most of the findings come from three generated statements: a registration of `System.Type` itself in the value serializer and schema member registries, whose parameter keeps all members of the type, and a registration that reaches the annotated `DependencyProperty.Register` methods. They are fixed in `RPF.Aot.Generators` or in the annotations of the registries, not in each project.

`RPF.Reactive` and `RPF.Reactive.Ribbon` have no finding in their portable targets; their Windows targets compile against WPF on Windows and were not analyzed, so they do not import the file. The source generators, `RPF.Sdk` and `RPF.Xaml.Compiler` are build tools and are not analyzed.

Verified on Linux. Not verified on Windows or macOS.
