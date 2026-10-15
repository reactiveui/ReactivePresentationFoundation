# Local dependency-property enumeration measurement definition

This independently authored probe separates `GetLocalValueEnumerator` snapshot capture, traversal of an existing snapshot, and capture plus traversal. It uses the real WindowsBase local-value store. Each of 0, 1, 16 and 128 local assignments is crossed with 0, 1, 16 and 128 style-only assignments. Registration and assignment occur before the timed work. Style values must never become local entries. No expression-shaped placeholder or synthetic origin is used.

The executable validates captured counts, property/value identities and traversal checksums before measurement, consumes every measured result, and emits CSV only after the batches finish. Each workload uses 1,000 discarded warmup calls and seven batches of 10,000 operations. Timing uses Stopwatch; managed allocation counters are for the executing thread only. The delegate call and checksum accumulation remain in the timed cost. These are coarse operation measurements, not a native allocation/RSS measure or a rendering throughput/FPS benchmark.

After root has reviewed/applied the WindowsBase feature and passed its correctness gates:

```bash
dotnet build benchmarks/RPF.LocalValueEnumeration.Benchmarks/RPF.LocalValueEnumeration.Benchmarks.csproj -c Release -f net10.0
# Run the built assembly without concurrent builds or other measurement workloads.
dotnet benchmarks/RPF.LocalValueEnumeration.Benchmarks/bin/Release/net10.0/RPF.LocalValueEnumeration.Benchmarks.dll > local-values-net10.csv
```

Repeat in separate processes, retain every CSV and record exact revision, source/output SHA256 values, framework/runtime version, OS/kernel, architecture, CPU quota/cpuset and whether other work was active. Report batch and process variation before ranking implementations. A future change should use the same published probe against both committed revisions, with identical runtime/settings. The old revision lacks the new API, so this stage defines no before/after result or WPF baseline. The guarded enumeration overlay passed a strict .NET 10 probe build with zero warnings/errors. See the [feature validation record](../../docs/validation/local-value-enumeration/README.md).

Root executed the actual strict-built probe in one quiescent Linux x64 .NET 10 process: exit 0, 336 batches, all checksums independently verified, five source and fifteen runtime guards checked unchanged, and no builder/GUI processes observed before/after. All seven samples at each of four style-only counts produced these managed loop bytes per operation:

| Local assignments | Capture | Capture and traverse | Traverse captured |
| --- | ---: | ---: | ---: |
| 0 | 0 | 0 | 0 |
| 1 | 40 | 40 | 0 |
| 16 | 280 | 280 | 0 |
| 128 | 2,072 | 2,072 | 0 |

The [raw CSV](../../docs/validation/local-value-enumeration/records/root-benchmark/benchmark.csv.txt) and [final summary](../../docs/validation/local-value-enumeration/records/root-benchmark/benchmark-summary-final.json) retain every observation. Summary medians use the true even-sized median of 28 batch means per workload/local count and retain minimum/maximum values. Timings vary with tiering/runtime effects; this single-process observation does not establish a speed ranking. Allocation counters cover only the executing thread's warmed loop, excluding setup, validation, delegate creation and output. No forced GC, process-wide/native memory, other-OS or native WPF performance claim is made.

This feature intentionally matches current `ReadLocalValue`. Binding expressions currently live in FrameworkElement's separate binding table and publish resolved values into WindowsBase local storage. Real expression identity, SetValue/SetCurrentValue origin preservation and expression-aware Freezable rules require a separately reviewed integration; measuring them is deferred until that genuine feature exists. No resolved binding-value observation here is labeled WPF expression parity.
