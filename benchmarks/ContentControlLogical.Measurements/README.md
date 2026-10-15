# ContentControl logical-content measurements

These four standalone C# utilities measure ordinary dependency-property paths, content lifetime, first-use allocation, and inherited context. They complement the existing [markup observer](../ContentControlMarkup.Measurements/README.md). They reference prebuilt products and do not build product projects.

Each project has local Directory.Build files that isolate repository analyzer/package imports. Compiler warnings are errors. The original builds passed under this standalone policy; compliance with repository-specific analyzers is not claimed. The Source.cs files are byte-identical to the first successfully compiled sources used for the baseline. Moving these sources did not rebuild the frozen actors.

Build products first, then run one project with a complete managed runtime directory containing Core, WindowsBase, System.Xaml, PresentationCore, PresentationFramework and their package dependencies:

```bash
dotnet run --project benchmarks/ContentControlLogical.Measurements/Ordinary -c Release \
  -- /absolute/runtime-directory do-set-clear
```

ReferenceDirectory defaults to the normal PresentationFramework Release/net10.0 directory. Override it to build against a frozen coherent baseline:

```bash
dotnet build benchmarks/ContentControlLogical.Measurements/Ordinary -c Release -m:1 \
  -p:UseSharedCompilation=false -p:ReferenceDirectory=/absolute/baseline-runtime
actor="$PWD/benchmarks/ContentControlLogical.Measurements/Ordinary/bin/Release/net10.0/OrdinaryProperty.Measurements.dll"
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/baseline-runtime do-set-clear
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/candidate-runtime do-set-clear
```

For a paired comparison, build once, freeze the DLL/deps.json/runtimeconfig.json and source, then use that same DLL in separate processes for each runtime and case. Guard the complete runtime directories before and after. Do not use two dotnet run invocations for the comparison, since they can rebuild the actor.

## Ordinary dependency properties

Project: `Ordinary/OrdinaryProperty.Measurements.csproj`.

Cases for both prefixes `do-` and `fe-`:

- `construction`
- `set-clear`
- `current-clear`
- `replacement`
- `read`
- `callback-pair`

For example, `fe-current-clear` constructs the owner during setup, then measures warmed SetCurrentValue/read/ClearValue/read operations. Payload objects are preallocated. Real metadata-callback rows require exact callback counts. `foreign-thread` uses dedicated threads and records distinct owner/worker IDs for set/current/clear/read attempts on both owner types. `allocation-gc-positive-control` allocates escaping byte arrays and requires real allocation and a gen0 collection.

The observer warms 128 operations and measures 4096 on the owning thread. Output includes allocated bytes, GC counts, diagnostic elapsed ticks, exact callback counts and coherence.

## Lifetime

Project: `Lifetime/ContentLifetime.Measurements.csproj`.

Cases are `normal-fe`, `normal-fce`, `normal-object`, `reentry-fe`, `reentry-fce`, `reentry-object`, `throw-fe`, `throw-fce`, and `throw-object`.

The normal cases set and clear real content. Optional cases discover OnContentChanged during setup and emit a derived owner whose actual override calls base, then reenters or throws an exact marker exception. Products lacking that hook report measured=false. No reflection invocation occurs in the content operation, and no private state or pool is inspected.

Public Content/Parent state, exact callback counts and exception identity are checked. Static callback roots are cleared. Bounded forced-collection phases require retired content/replacement to be released while the owner stays alive, then require the owner to be released after a separate noninlined release helper. Further real content mutation must work between the phases. This utility is a lifetime proof, not an allocation or timing benchmark.

## First use

Project: `FirstUse/ContentFirstUse.Measurements.csproj`.

For both prefixes `content-` and `user-`, cases are `construction`, `first-set`, `first-set-clear`, and `first-template-clear`. Additional cases are `fce-construction`, `fce-default-context-read`, and `allocation-gc-positive-control`.

Each measured operation creates a fresh owner. The shared plain-object content and DataTemplate are created before measurement. The last owner and read result escape; retained/cleared state and exact owner types are checked. There is no ToString, layout, visual materialization or reflection. The FCE read uses the existing FrameworkElement.DataContextProperty identity, so it works without a new FCE CLR wrapper. This observer exposes first-write state costs that untouched constructors and warmed writes can hide.

## Retained-content context

Project: `Context/ContentContext.Measurements.csproj`.

Cases are `content-fe-context`, `user-fe-context`, `content-hidden-fce-context`, and `user-hidden-fce-context`.

A child is attached outside measurement. Each measured operation writes two distinct preallocated parent DataContext values and checks the child's effective value after both writes. Final Content and visual/logical ownership are checked. Hidden-FCE cases use a ContentTemplate without visual materialization; they explicitly report unavailable when the logical-content hook is absent. Reflection occurs only during setup.

## Recorded results and comparison limits

The frozen baseline is published commit `4bddce8f64bcb5c93931a73d65fa02f9f9b0f562`. Final candidate products are frozen in `artifacts/content-control-logical-products/final-026`, with PresentationFramework SHA256 `72a2c4c06d8a1c4c0c655bb3b035cf96634086d06b9846f149e0d05c3e2fc9a1`. The same first successful actors ran both phases without recompilation. The final replay includes the FCE observer correction; earlier final-018 observations remain preserved separately.

| Workload | Baseline B/op | Final B/op |
|---|---:|---:|
| Ordinary DependencyObject construction | 120 | 120 |
| Ordinary FrameworkElement construction | 1744 | 1744 |
| Warmed ordinary DO/FE mutation/read/callback cases | 0 | 0 |
| ContentControl/UserControl construction | 1832 | 1832 |
| Fresh control plus first object/template write | 2911.53515625 | 2967.53515625 |
| Untouched FCE construction or first default-context read | 160 | 160 |
| Retained FE child DataContext pair on CC/UC | 0 | 0 |
| Template-hidden FCE DataContext pair | Unavailable | 0 |

The first content or template write on a fresh control adds **56 bytes**, including when content is subsequently cleared. Untouched constructor sizes and warmed zero-allocation writes do not establish equivalent memory cost after first use. The fractional first-use values are exact aggregates: 11925648 baseline bytes and 12155024 final bytes, each divided by 4096 operations. No individual object is claimed to have a fractional size.

The fifth actor first found 128 bytes per inherited-context pair on a provisional candidate. Replaying the same actor after a PresentationFramework-only correction measured zero bytes for all four CC/UC FE/FCE cases. The provisional runtime and observations are preserved separately. The existing markup actor also retained zero-allocation warmed content/interface/virtual-dispatch operations.

All 54 final cases passed coherence. Dedicated-thread controls passed; real callback counts and override counts matched. Allocation/GC controls measured 65560 bytes per operation with real collections. All nine final lifetime cases released retired content, nested replacement and the owner; hook-specific reentry/throw cases were unavailable on the baseline, where the three normal retirement cases passed. Complete source, actor, producer and execution-directory guards passed.

Raw observations and `evidence/final-comparison-summary.json` are under `artifacts/parity-recovery/contentcontrol-logical-4bdd`. Elapsed ticks collected during parallel builds are diagnostic. These bounded workloads do not establish a CPU ranking, native WPF performance, or universal allocation behavior.
