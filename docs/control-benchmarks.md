# Portable control microbenchmarks

The separate [scoped Menu runner](../benchmarks/RPF.Menu.Measurements/README.md) measures current construction/layout/owned-popup operations in fresh processes and records worker-notification, reentry and bounded-lifetime observations. Its [shared example and rendering guide](desktop-menu-visuals.md) separates software-Skia evidence from genuine Microsoft source compilation and the existing historical ListBox/TabControl comparison below.

`benchmarks/RPF.Control.Benchmarks` measures the managed ListBox and TabControl feature slices on Linux, Windows, and macOS. It has no additional benchmark package dependency. It references the existing RPF.Wpf.Skia backend and registers the production SkiaTextMeasurer, so actual Skia font measurement is included in layout work. It is separate from the existing Windows dashboard benchmark, whose Microsoft WPF comparison remains intact.

Build once, then run a bounded sweep (normally well below 60 seconds on a development machine):

```sh
dotnet build benchmarks/RPF.Control.Benchmarks/RPF.Control.Benchmarks.csproj -c Release
dotnet run --project benchmarks/RPF.Control.Benchmarks/RPF.Control.Benchmarks.csproj -c Release --no-build -- --preflight
dotnet run --project benchmarks/RPF.Control.Benchmarks/RPF.Control.Benchmarks.csproj -c Release --no-build
```

Each sweep checks correctness before measuring 16, 128, and 1,024 items. ListBox uses generated ListBoxItem containers for string data. TabControl uses explicit TabItems containing persistent Border visuals. Preflight checks selection, container retention, collection restoration, layout validity, and attachment of the selected visual content.

The workloads cover selection changes, repeated valid retained layout, explicitly invalidated retained layout, and an append/layout/remove/layout pair. TabControl also switches selected visual content and completes layout. A selection-only operation includes the control's synchronous selection work but does not explicitly measure or arrange. A collection operation includes two layouts and is reported as one append/remove pair. Appended objects are reused; ListBox container generation and cleanup remain included. Setup, preflight, calibration, and warmup allocations are excluded from the reported measurements.

The runner calibrates each batch toward 20 ms, capped at 4,096 operations, performs three warmup batches, then takes seven measured batches. CSV output reports the median and minimum/maximum nanoseconds and managed bytes per operation, plus GC collection counts during the measured batches. Every result is consumed. Allocation uses `GC.GetAllocatedBytesForCurrentThread`; the workloads are synchronous, but this metric excludes other-thread and native allocations. Runtime, OS, architecture, and clock frequency are included in the output. Redirect stdout to save a report.

Treat these results as local regression evidence. The simple runner does not isolate cases in separate processes, subtract delegate/loop overhead, pin CPUs, or provide BenchmarkDotNet's statistical analysis. Tiered compilation, machine load, GC, case order, and power settings can affect results; compare repeated Release runs with the same runtime, hardware, and installed fonts. The existing Skia native runtime and usable system fonts must be available; font fallback can vary across operating systems. The 60-second expectation excludes build and restore and is not a hard deadline on slow machines. These workloads cover eager managed control layout and selection; they include Skia font measurement but do not measure native window hosting, native input, raster rendering, virtualization, or accessibility. They make no Microsoft WPF performance or API parity claim.

## Recorded desktop comparison — 13 October 2026

A Release comparison on Debian 13 x64 with .NET 10.0.12 ran A1/B1/B2/A2 in separate processes, without concurrent builds or tests. A is the initial development control closure; B includes the final reviewed occurrence/cleanup/source-lifetime corrections and performance changes. Both ran the same workload definitions and passed their benchmark preflight. This compares two RPF development implementations; it does not isolate a single optimization or compare Microsoft WPF. The table averages the two run medians for each variant.

| Control / workload (1,024 items) | A time, µs | B time, µs | A / B | A managed bytes | B managed bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| ListBox / selection_change | 315.23 | 131.40 | 2.40× | 50,664 | 1,560 |
| ListBox / append_remove_layout | 10,696.67 | 2,193.91 | 4.88× | 598,496 | 489,848 |
| TabControl / selection_change | 431.49 | 221.36 | 1.95× | 66,568 | 17,000 |
| TabControl / append_remove_layout | 12,037.76 | 2,226.74 | 5.41× | 576,320 | 511,608 |

Container staging uses source-index mapping instead of repeated entry searches. Tab membership checks build one reference set per snapshot, and selection skips dependency-property writes for unchanged flags. At 1,024 items the append/remove pair improved by 4.88× for ListBox and 5.41× for TabControl; selection allocations fell by about 97% and 74%, respectively. Repeated valid layout allocated zero managed bytes in all four runs. Containers remain eager, and collection operations still allocate snapshots and lookup storage; these results do not establish virtualization or optimal memory use. The weak source-subscription lifetime correction has separate GC regressions; these local-item workloads do not measure observable-source notification cost or retained memory.

The [complete CSV](benchmarks/desktop-controls-2026-10-13.csv) preserves all 108 workload/run rows, sample ranges, allocations, GC counts, run order and closure hashes. Sample spreads include GC and tiered-compilation effects; small timing differences should not be treated as conclusive. The compiled closures are local development artifacts under `artifacts/desktop-bench-a` and `artifacts/desktop-bench-b`, not distribution packages.
