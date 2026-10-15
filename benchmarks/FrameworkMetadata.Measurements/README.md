# Framework metadata measurements

This standalone C# observer measures FrameworkPropertyMetadata allocation and mutable flag/default-value paths. It references prebuilt products and does not build them. Local Directory.Build files isolate repository analyzer/package imports; compiler warnings are errors. The original actor passed this standalone policy, without claiming repository-specific analyzer compliance.

Build products first. ReferenceDirectory defaults to the normal PresentationFramework Release/net10.0 directory. At execution, supply a coherent runtime directory containing Core, WindowsBase, System.Xaml, PresentationCore, PresentationFramework and their package dependencies:

```bash
dotnet run --project benchmarks/FrameworkMetadata.Measurements -c Release \
  -- /absolute/runtime-directory fresh-default
```

For a paired comparison, build once against an immutable baseline, then run the same frozen DLL in separate processes against each guarded runtime:

```bash
dotnet build benchmarks/FrameworkMetadata.Measurements -c Release -m:1 \
  -p:UseSharedCompilation=false -p:ReferenceDirectory=/absolute/baseline-runtime
actor="$PWD/benchmarks/FrameworkMetadata.Measurements/bin/Release/net10.0/Metadata.Measurements.dll"
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/baseline-runtime fresh-default
DOTNET_GCHeapHardLimit=0x20000000 dotnet "$actor" /absolute/candidate-runtime fresh-default
```

Freeze the DLL/deps.json/runtimeconfig.json and source, and guard complete runtime directories before and after. Do not use two dotnet run invocations for the comparison because they can rebuild the actor. This source is byte-identical to the first successful frozen observer; moving it did not rebuild that actor.

Cases:

- `fresh-default`
- `fresh-default-value`
- `fresh-flags`
- `fresh-callback-inputs`
- `warm-flag-set-read`
- `warm-default-value-set-read`
- `merge-fresh`
- `allocation-gc-positive-control`

Each case warms 128 operations and measures 4096 on the owning thread. Default objects and immutable callback/coercion delegates are created before measurement. Fresh objects escape through the last result, and flags, default values and callback identities are checked. Warmed cases mutate one unsealed metadata object and read both states after each change. The GC control allocates escaping arrays and requires a real gen0 collection.

The optional merge case discovers the framework-specific protected Merge override during setup. Its real call delegate and one dependency-property registration are prepared outside measurement; it reports unavailable when the override is absent. Each measured operation creates fresh metadata and invokes actual Merge. It measures **fresh metadata plus Merge**, not isolated Merge time or registration cost. No reflection invocation, registration or dynamic-type creation occurs inside measurement. There is no CreateInstance/factory probe.

## Recorded results

The baseline is published commit `610d2deeddf872a1e49fc9d7791b17f5c1e7bf0c`. Final candidate products are frozen under `artifacts/framework-metadata-merge-products/final-005`. The exact same first actor ran both phases:

| Case | Baseline B/op | Final B/op |
|---|---:|---:|
| Four fresh metadata construction/input shapes | 56 | 56 |
| Warmed flag toggle/read pair | 0 | 0 |
| Warmed default-value toggle/read pair | 0 | 0 |
| Fresh metadata plus framework Merge | Unavailable | 56 |

All eight candidate cases passed coherence. The allocation control measured 65560 bytes per operation with six gen0 collections in both phases; ordinary cases observed zero collections. The same five existing allocation/lifetime actors also passed all 54 cases against the candidate. Their construction, first-use, warmed mutation/read and inherited-context allocation values matched the published baseline exactly. Actual reentry/throw lifetime, dedicated-thread and allocation/GC controls passed. Metadata construction remains 56 bytes; no object-size improvement is claimed.

The first successful observer DLL SHA256 is `d325dc52ddca492683c9f7592a35239435d4097592bc761114db12cf82540bb1`, with Source.cs SHA256 `4f41ec1772f0bfbfe4755c27803b2c06eee3b84bc03dcc8b212ac14776b9f152`. Source, actor, products and complete runtime guards passed. The original compiled actor remains frozen separately for candidate replay; this reusable project was not rebuilt merely to move its source.

Selected raw observations and guards are in [the allocation evidence](../../docs/validation/framework-property-metadata/allocations/README.md); complete local receipts remain under `artifacts/parity-recovery/metadata-merge-610d`. Allocation counts describe these bounded workloads. Elapsed ticks during parallel work are diagnostic and do not establish a CPU ranking, native WPF performance or universal allocation behavior.
