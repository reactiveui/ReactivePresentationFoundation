# Canonical DependencyObject.IsSealed callers

`Shared/PublicCalls.cs` is compiled unchanged in two ways: `Genuine` uses Microsoft's pinned WPF public reference assemblies; `SourceSdk` imports the actual RPF SDK and resolves a caller-supplied coherent RPF product directory. Neither caller suppresses nullable diagnostics. The original WPF binary runs through `Observer` in a private assembly-load context on Linux.

The methods test ordinary and frozen state, clone variants, freeze refusal and a distinct-thread frozen query. `ExistingFreeze` is the existing-call control. `Measure` records same-thread allocations with a 4,096-byte positive control. `ForeignFrozenState` genuinely cannot bind the getter before its introduction: the thread closure's JIT fails before its exception handler starts, producing process exit 134. The exact same binary succeeds afterward.

Example commands (provide absolute product, compiler and reference paths):

```sh
dotnet build validation/DependencyObjectSealing/Genuine/Sealing.Genuine.csproj -c Release
dotnet build validation/DependencyObjectSealing/Observer/Sealing.Observer.csproj -c Release
dotnet run --project validation/DependencyObjectSealing/Observer/Sealing.Observer.csproj -c Release -- /absolute/runtime /absolute/Sealing.Genuine.dll OrdinaryAndFrozenState
dotnet build validation/DependencyObjectSealing/SourceSdk/Sealing.SourceSdk.csproj -c Release -p:RpfRuntimeDirectory=/absolute/runtime -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

`Contracts` uses metadata-only loading of public WPF references. It compares the getter declaration, pre-existing RPF body tokens and dependency-object instance fields. It does not read Microsoft implementation bodies. Its arguments are WPF reference directory, .NET reference directory, before-products directory, after-products directory, saved baseline DependencyObject source, current DependencyObject source and a new JSON output path. Save `Freezable.cs` beside both DependencyObject source files for its body comparison.

[Frozen local results](../../docs/validation/dependency-object-sealing/README.md) retain source/product/actor guards and concise logs. Large raw test reports stay in ignored local artifacts and are identified by SHA-256.
