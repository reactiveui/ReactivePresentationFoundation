# Decorator content allocation measurements

This standalone C# observer measures the current thread's allocations and checks public ownership/context/layout behavior. It uses existing FrameworkElement and Border APIs and can run on the ecf9 baseline, where Decorator does not exist. It is an RPF-reference observer, not a Microsoft WPF fixture or native rendering test.

The project references prebuilt products without rebuilding them. `ReferenceDirectory` defaults to `src/RPF.PresentationFramework/bin/Release/net10.0`; set it explicitly for an isolated baseline. Local Directory.Build files intentionally isolate this utility from the repository analyzer/package policy. Both the original observer and this portable project wrapper compiled with SDK 11.0.100-rc.2.26504.105 targeting net10.0, warnings as errors, zero warnings/errors; repository-specific analyzer compliance is not claimed. Source.cs is byte-identical to the frozen observer source used for paired measurements.

## Reproduce one workload

Supply a complete, coherent runtime directory containing PresentationFramework, PresentationCore, RPF.WindowsBase, RPF.Core, System.Xaml, and their package dependencies. The built Presentation test consumer directory is one convenient complete runtime. Product-library output alone can omit the package DLLs.

```bash
# From the repository root, after building the product/test consumer:
dotnet run --project benchmarks/DecoratorContent.Measurements -c Release \
  -p:ReferenceDirectory="$PWD/src/RPF.PresentationFramework/bin/Release/net10.0" \
  -- "$PWD/tests/RPF.Presentation.Tests/bin/Release/net10.0" warm-owned-child-context
```

Each invocation runs one case in a fresh process. The eight common allocation cases are:

- `framework-construction`
- `border-construction`
- `warm-child-add-clear` (one add/clear pair)
- `warm-child-replacement` (two replacements)
- `warm-owned-child-context` (two distinct preallocated context writes)
- `warm-empty-context` (two context writes with no child)
- `cached-measure-arrange`
- `invalidated-measure-arrange`

`foreign-thread` separately requires a real child assignment to reject foreign-thread access without changing ownership. `decorator-construction` discovers the public type once and builds a factory outside measurement; absent types explicitly report `measured:false`. `allocation-gc-positive-control` allocates one 65536-byte array per operation into one escaping sink and requires positive allocation plus a real gen0 collection. It allocates about 256MiB cumulatively, retains one array, and never forces GC.

Setup, delegates, reflection/factory compilation, and 128 warmup operations are outside the measured loop. Each allocation row measures 4096 operations. JSON includes allocated bytes, bytes per operation, GC counts, thread identity, elapsed diagnostic ticks, and final coherence. The separate logical-parent observation records the actual ownership distinction between old visual-only Border and canonical Decorator; it does not pretend the baseline already has logical ownership.

## Compare one frozen observer against two runtimes

Build once against the baseline products. Keep that exact DLL, deps.json, runtimeconfig.json, source, and configuration unchanged for both phases. Guard every runtime DLL before and after. Candidate runtime composition belongs in a separate directory and includes the common package DLLs; never overwrite the baseline. For example:

```bash
dotnet build benchmarks/DecoratorContent.Measurements -c Release \
  -m:1 -p:UseSharedCompilation=false -p:ReferenceDirectory=/absolute/baseline-runtime
actor="$PWD/benchmarks/DecoratorContent.Measurements/bin/Release/net10.0/DecoratorContent.Measurements.dll"
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/baseline-runtime warm-owned-child-context
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/candidate-runtime warm-owned-child-context
```

Do not use dotnet run separately for the two phases: it may rebuild the observer. Run each row as a fresh process. Do not infer a CPU ranking from diagnostic ticks under build or system contention. Allocation results describe these bounded workloads and this runtime; they do not establish native WPF timing or general throughput.

## Recorded paired allocation results

The same frozen observer DLL (`e67a15fddf89085e1291ad6c7eba6f14d286432ea0b1aedd45a5aa4af70a86b2`) ran against the pristine ecf9 baseline and final candidate PF `8edd83a53940ef7fdd4160b2707998a3d04430b291297a04232e7c865fa3a75a`. Both used net10.0 on Linux x64 with a 512MiB GC heap cap; setup and warmup were excluded. Each row ran in a fresh process, with complete runtime and observer guards before and after.

| Operation | Baseline B/op | Candidate B/op |
|---|---:|---:|
| FrameworkElement construction | 1744 | 1744 |
| Border construction | 1752 | 1752 |
| Child add/clear pair | 0 | 0 |
| Two child replacements | 0 | 0 |
| Two context writes with one child | 0 | 0 |
| Two context writes without child | 0 | 0 |
| Cached measure/arrange | 0 | 0 |
| Invalidated measure/arrange | 72 | 72 |

All common rows reported coherent results and no GC collections. New Decorator construction measured 1752B/op; that type was unavailable in the baseline. Foreign-thread mutation was rejected coherently in both phases. The allocation/GC positive control measured 65560B/op with six gen0 and one gen1 collections in each phase. Attached child paths reported real logical ownership in the candidate; the baseline used visual ancestry.

These bounded observations show no allocation regression in the common workloads. Other builds could run concurrently, so diagnostic ticks do not support a CPU ranking or a general WPF performance claim. Raw observations, source/runtime guards, and the comparison JSON are under `artifacts/parity-recovery/decorator-allocation-observer`.
