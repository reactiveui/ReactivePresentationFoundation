# Derived Freezable compatibility caller

Genuine and SourceSdk link the same physical Shared/Caller.cs and Shared/Node.cs. Both retain nullable analysis, analyzers and warnings-as-errors. The custom Freezable uses guarded CLR fields, child-context registration, all four clone hooks and a two-phase freeze hook. Its nullable clone source forwarding is permitted by WPF metadata.

The observer replays a frozen genuine-compiled DLL on a supplied complete RPF runtime directory. It checks actual fields, child identities, Changed propagation, independent mutable descendants, frozen clone descendants and parent/child immutable publication. Null clone sources are not executed. No reference implementation bodies are read, and Windows WPF itself is not executed on Linux.

```sh
dotnet build validation/FreezableNullableCalls/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/FreezableNullableCalls/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror -p:CandidateRuntimeDirectory=/absolute/path/to/products -p:RpfRuntimeDirectory=/absolute/path/to/products -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
dotnet build validation/FreezableNullableCalls/Observer/Observer.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false
dotnet validation/FreezableNullableCalls/Observer/bin/Release/net10.0/Observer.dll /absolute/path/to/products /absolute/path/to/frozen/Genuine.dll
```

The runtime directory contains RPF.Core, System.Xaml, RPF.WindowsBase, WindowsBase, PresentationCore and PresentationFramework DLLs. Preserve the original genuine DLL for the before/after replay. Diagnostic C# sources in EvidenceTools inspect public reference metadata and the RPF implementation; they have a separate analyzer policy from the strict caller.
