# Framework metadata allocation evidence

The baseline is published `610d2deeddf872a1e49fc9d7791b17f5c1e7bf0c`. All six candidate producer families come from the immutable `artifacts/framework-metadata-merge-products/final-005` stage. The candidate PresentationFramework SHA256 is `de0a840549478556ff3c108a3c8e87f1c61fd34311d392cabd09131297dfae4f`; real WindowsBase is `9acacd396127e4b649badde5e7a66bfe82728488f8d0916159b9d97412218445`.

The same first successful metadata actor ran before and after. Its DLL SHA256 is `d325dc52ddca492683c9f7592a35239435d4097592bc761114db12cf82540bb1`, with source SHA256 `4f41ec1772f0bfbfe4755c27803b2c06eee3b84bc03dcc8b212ac14776b9f152`. Reusable C# source and build/run instructions are in [FrameworkMetadata.Measurements](../../../../benchmarks/FrameworkMetadata.Measurements/README.md). The actor was not rebuilt for the candidate or source relocation.

| Metadata workload | Baseline B/op | Final B/op |
|---|---:|---:|
| Default, default-value, flagged and callback-input construction | 56 | 56 |
| Warmed flag toggle/read pair | 0 | 0 |
| Warmed default-value toggle/read pair | 0 | 0 |
| Fresh metadata plus framework-specific Merge | Unavailable | 56 |

All eight final metadata cases passed. The baseline's framework-specific Merge case explicitly reported unavailable. Reflection/delegate setup and one dependency-property registration occur before warmup; the measured Merge operation creates fresh metadata and calls the real protected override. Its 56-byte result is not a measurement of pure Merge or property registration. All ordinary cases observed zero collections. The allocation control measured 65560 B/op and six gen0 collections in both phases. Metadata construction stays at 56 bytes; no object-size improvement is claimed.

The five existing frozen actors were also replayed unchanged. All 54 cases passed, and every recorded allocation value matched the published baseline exactly: DO construction 120 B, FE construction 1744 B, CC/UC construction 1832 B, FCE construction/default-context read 160 B, and fresh CC/UC first content/template writes 2967.53515625 B/op aggregate. Warmed ordinary property operations, content/interface/virtual operations and all four inherited-context pair cases remain at zero bytes. The existing first-use costs are unchanged by this metadata feature.

All nine real lifetime cases passed retired-content, replacement and owner release, including actual hook reentry and exact thrown-exception identity. Metadata callback counts, virtual-dispatch counts, dedicated-thread rejection and allocation/GC controls passed. The broader baseline observations are the preserved final-026 results: their runtime is byte-identical to the newly frozen 610d baseline. The original 027 test actor and b02b3d38 inheritance matrix remain locally preserved and guarded; their functional results are covered by the separate feature evidence.

`metadata-before.json`, `metadata-final.json`, `regressions-before.json` and `regressions-final.json` contain the complete per-case JSON observations grouped by actor. `comparison-summary.json` supplies supported/unavailable states, exact allocations, projection comparisons and lifetime/thread outcomes. The SHA256 inputs and `guard-results.json` record actual source, actor, producer, full runtime and preserved-test/matrix checks before and after. No implementation DLLs or reference assemblies are redistributed here.

The utilities warm 128 operations and measure 4096 on the owning thread with a 512 MiB heap cap. Input objects and delegates are created outside measurement. The fractional first-use number is an exact aggregate average, not an individual fractional object size. Forced collection is confined to the separate bounded lifetime utility. Elapsed ticks collected during concurrent work are diagnostic; these results do not establish a CPU ranking, native WPF performance or universal allocation behavior. Complete local receipts remain under `artifacts/parity-recovery/metadata-merge-610d`.
