# FrameworkContentElement name-service fixtures

The shared caller is ordinary WPF C# source. `Genuine` compiles it against the pinned public WindowsDesktop references; `SourceSdk` compiles the same physical files through the actual RPF SDK imports. Keep `IncludePolicyProbes` unset: the separate policy sketch is not part of the genuine compatibility caller. Both fixtures use nullable analysis and warnings as errors; they use the normal SDK analyzers rather than the repository's product analyzer packages.

From the repository root:

```bash
dotnet build validation/FceNameServices/Genuine/Genuine.csproj -c Release
dotnet build validation/FceNameServices/SourceSdk/SourceSdk.csproj -c Release \
  -p:RpfRepositoryRoot="$PWD" \
  -p:RpfRuntimeDirectory=/absolute/path/to/matching/normal/references \
  -p:CandidateRuntimeDirectory=/absolute/path/to/six-family/products \
  -p:RPFCompilerPath="$PWD/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll"
```

The portable SDK changes the requested Windows target to the corresponding portable .NET target. The fixture is a library; its output contains DLL/PDB/deps, not an executable runtimeconfig. `RecordReferences` saves the actual resolved compiler references. The reference directory must contain `RPF.Core.dll`, `RPF.WindowsBase.dll`, `WindowsBase.dll`, `PresentationCore.dll`, `PresentationFramework.dll` and `System.Xaml.dll`; do not label an implementation as a normal reference without recording that exception.

Run each public `FceNameServiceCalls` entry through the real `validation/DecoratorRecovery/PortableHost` in a complete managed RPF runtime. `Control`, `BaseAndDerivedEntryPoints`, `LogicalHostScope`, `DocumentReparentAndDetachedLookup`, `AuthoritativeNearestMiss` and `NullableForwarding` return 31 on success. The original frozen genuine DLL must be reused across a before/after comparison; rebuilding it against RPF would conceal missing binary contracts.

`Measures` is independently compiled against genuine public references before the candidate product. Run the same immutable DLL before and after. It reports construction, first lookup, warmed self/inherited/missing lookups and a real register/unregister pair, with a live escaped allocation control. Missing before members are reported as null, not zero. It measures allocated bytes on the current thread after 1,000 warmups over 10,000 operations; it does not measure CPU performance or subscriber callbacks.

`BodyAudit` reads two own PF implementations and the pinned Microsoft public reference. It compares every existing own type/member shape, field/property/event and symbolic method body. Only the exact six additional FCE methods are admitted. It never reads a Microsoft method body. Three canonical public method shapes are reported raw, including attributes, parameter names/defaults and slots; only an exact context-zero carrier could be stripped by its secondary comparison, and the measured candidate needs no such normalization. MVID/PDB/assembly build transport is outside this projection.

The permanent `FrameworkContentElementNameServiceTests` exercise the actual public APIs, including a finite adversarial ancestry fixture, callback authority, physical thread checks and held-owner lifetime controls. Platform policy limits and selected validation results are described in [the user guide](../../docs/framework-content-element-name-services.md).
