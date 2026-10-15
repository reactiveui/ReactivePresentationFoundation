# DependencyObjectType compatibility fixtures

`ReferenceFixture/PublicCalls.cs` contains the original genuine WPF-reference contract and seven construction/read/metadata measurement entries. `Host` loads a supplied fixture with the actual RPF runtime in a separate assembly load context and checks every entry's coherence result. Run it with a complete guarded runtime containing the WindowsBase facade, RPF.WindowsBase implementation and actual managed dependencies:

```sh
dotnet build validation/DependencyObjectTypes/ReferenceFixture -c Release -warnaserror
dotnet build validation/DependencyObjectTypes/Host -c Release -warnaserror
dotnet validation/DependencyObjectTypes/Host/bin/Release/net10.0/DependencyObjectTypes.Host.dll \
  /absolute/frozen/runtime /absolute/frozen/DependencyObjectTypes.ReferenceFixture.dll
```

`NullableCompatibility/Shared/Caller.cs` is a separate physically unchanged nullable-enabled source. The genuine build uses public WPF reference declarations. The `Candidate` project uses the ordinary Microsoft.NET.Sdk with three pinned runtime references; it checks source annotations, not the actual RPF SDK import. Its null-input methods are compilation probes and must not be executed.

```sh
dotnet build validation/DependencyObjectTypes/NullableCompatibility/Genuine -c Release -warnaserror
dotnet build validation/DependencyObjectTypes/NullableCompatibility/Candidate -c Release -warnaserror \
  -p:CandidateRuntimeDirectory=/absolute/frozen/products
```

`SourceSdk` imports the actual source RPF SDK props/targets. Its input retains `UseWPF` and `net10.0-windows`, while portable mode produces a `net10.0` library. It links both physical sources above without editing either caller, with nullable warnings treated as errors. Six frozen runtime references replace package delivery for this local check; `obj/Release/net10.0/resolved-references.txt` records the actual selected paths.

```sh
dotnet build validation/DependencyObjectTypes/SourceSdk/DependencyObjectTypes.SourceSdk.csproj \
  -c Release -warnaserror --disable-build-servers \
  -p:RpfRuntimeDirectory=/absolute/frozen/products \
  -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

Stage the resulting `DependencyObjectTypes.SourceSdk.dll` beside the complete frozen runtime and run the same Host command with that assembly path. Its `PublicCalls.Contract` must report result 31, and all eight entries must report coherence. The null-input methods remain compilation-only; a separate private observer may execute the valid KnownBase method. This SDK wrapper was authored during root integration after product edits; the two linked physical callers were frozen before their relevant feature/annotation corrections.

Inspect only public Microsoft reference metadata; do not execute or read Microsoft implementation bodies. Measurements are local managed diagnostics, not native WPF timing or Windows/macOS certification.
