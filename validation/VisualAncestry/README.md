# Visual ancestry compatibility fixtures

`Shared/Caller.cs` and `Shared/TreeVisual.cs` are the same physical sources for the genuine WPF and actual RPF SDK builds. They use canonical APIs and named arguments, with nullable analysis and warnings as errors. `Genuine` compiles against the installed WPF reference pack. `SourceSdk` imports RPF's real SDK props and targets and accepts a complete candidate runtime directory plus a compiler path. No generated substitute SDK is used.

From the repository root, after building a coherent runtime and compiler:

```sh
dotnet build validation/VisualAncestry/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/VisualAncestry/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror -p:CandidateRuntimeDirectory=/absolute/runtime -p:RPFCompilerPath=/absolute/compiler/RPF.Xaml.Compiler.dll
dotnet build validation/VisualAncestry/Observer/Observer.csproj -c Release
```

Preserve the genuine DLL before changing the product. The observer loads that unchanged binary against the candidate closure in a separate assembly-load context:

```sh
dotnet validation/VisualAncestry/Observer/bin/Release/net10.0/Observer.dll /absolute/runtime /absolute/frozen/Genuine.dll Control
dotnet validation/VisualAncestry/Observer/bin/Release/net10.0/Observer.dll /absolute/runtime /absolute/frozen/Genuine.dll MixedControl
dotnet validation/VisualAncestry/Observer/bin/Release/net10.0/Observer.dll /absolute/runtime /absolute/frozen/Genuine.dll Queries
```

The genuine binary is run on RPF here; this is binary admission and RPF operational evidence, not execution of native WPF on Linux. `Control` and `MixedControl` check the existing actual parent graph; `Queries` calls all three additions. The focused `VisualAncestryTests` contain the additional ownership, lifetime, and provisional edge-policy checks.

Build `Measurements/Measurements.csproj` with `CandidateRuntimeDirectory` and run its DLL to obtain JSON. It constructs actual graphs outside measurement, warms the identical measurement loop, records warmup and measured allocations separately, and requires zero bytes with an allocating positive control. Its diagnostic project disables analyzers; product, genuine caller, SDK caller, and test builds retain their normal strict analyzer policies. No CPU speed ratio is asserted.

`EvidenceTools` contains the exact C# sources used for metadata, field and IL comparisons. Inspector's pinned local reference-pack paths identify the captured environment; adjust those paths for another installation. Only RPF implementation bodies are inspected by the IL tool. The comparison separates raw nullable carrier placement from effective per-position annotations and other attributes. No Microsoft implementation bodies were inspected.

Captured receipts and limits: [validation record](../../docs/validation/visual-ancestry/README.md).
