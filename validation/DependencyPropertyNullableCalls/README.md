# Dependency-property nullable caller

`Genuine` and `SourceSdk` link the same physical `Shared/PropertyCalls.cs` with nullable analysis, analyzers and warnings treated as errors. Genuine uses the installed Windows WPF reference pack; SourceSdk imports the actual RPF SDK props and targets. No caller suppression or null-forgiving operator is used.

From the repository root, supply a complete directory containing the six RPF managed runtime DLLs:

```sh
dotnet build validation/DependencyPropertyNullableCalls/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/DependencyPropertyNullableCalls/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror -p:CandidateRuntimeDirectory=/absolute/path/to/products -p:RpfRuntimeDirectory=/absolute/path/to/products -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
dotnet build validation/DependencyPropertyNullableCalls/Observer/Observer.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false
dotnet validation/DependencyPropertyNullableCalls/Observer/bin/Release/net10.0/Observer.dll /absolute/path/to/products /absolute/path/to/frozen/Genuine.dll
```

Keep the genuine DLL compiled before the product change for the before/after runtime replay. `Observe()` runs valid writable/read-only registrations, requested-value validation, owner metadata lookup/override and key-authorized assignment/clear. Nullable argument forwarding elsewhere is a compile-only contract check, not evidence that invalid null arguments execute successfully. Windows WPF itself is not executed on Linux.
