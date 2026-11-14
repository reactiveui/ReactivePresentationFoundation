# Native AOT analysis in the build

RPF code is written to work under Native AOT and trimming wherever that is possible: no reflection over types the compiler cannot see, no code generated at run time, no dependence on the files of the application. Code that cannot avoid this says so with `RequiresUnreferencedCode` or `RequiresDynamicCode`, so that its callers are warned.

## Projects that are checked on every build

A project that is free of such code imports `build/NativeAotAnalysis.props`. The import turns on the trim, Native AOT and single-file analyzers of the .NET SDK, and because warnings are errors in this repository, new code that Native AOT cannot handle fails the build.

| Project | Assembly |
| --- | --- |
| `RPF.PresentationFramework.Aero`, `.Aero2`, `.AeroLite`, `.Classic`, `.Luna`, `.Royale` | The six theme assemblies |
| `RPF.Ribbon` | `System.Windows.Controls.Ribbon` |
| `RPF.System.Printing`, `RPF.System.Printing.Full` | `System.Printing` |
| `RPF.ReachFramework`, `RPF.ReachFramework.Full` | `ReachFramework` |
| `RPF.Wpf.Skia` | `RPF.Wpf.Skia` |

The analysis makes no claim about an assembly. It does not mark the assembly as trimmable or as compatible with Native AOT, so applications are trimmed as before, and it does not replace publishing an application with Native AOT and running it. `RPF.Core` and `RPF.Browser.Servo` go further and declare `IsAotCompatible`.

## Adding a project

Build the project once with the analyzers on:

```bash
dotnet build src/<Project>/<Project>.csproj -c Release --no-dependencies --no-incremental -p:IsAotCompatible=true
```

When the build reports no `IL2xxx` or `IL3xxx` findings, add the import after the first property group of the project file:

```xml
<Import Project="../../build/NativeAotAnalysis.props" />
```

## Projects that are not checked yet

These were analyzed for net11.0 on 2026-11-14 and still have findings, so they do not import the file.

| Project | Distinct findings | Where |
| --- | ---: | --- |
| `RPF.PresentationCore` | 15 | The generated runtime registrations (`IL2111`), `DataObject.SetDataAsJson` and `TryGetData`, which serialize any type with reflection-based JSON (`IL2026`, `IL3050`), and `ShaderEffectTypeRegistry` (`IL2026`) |
| `RPF.PresentationFramework` | 116 | Mostly the generated runtime and value serializer registrations (`IL2111`, `IL2026`); the rest is in the XAML and BAML type mapping, the markup object model, `ObjectDataProvider`, `DataGrid`, the document serializers and viewers, `Glyphs`, `PropertyGroupDescription`, `BindingListCollectionView` and the script interop |

The other projects have not been analyzed this way.
