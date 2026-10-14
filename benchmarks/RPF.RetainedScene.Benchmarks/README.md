# Retained scene resource allocation workloads

Run `dotnet run --project benchmarks/RPF.RetainedScene.Benchmarks -c Release`.
The sample verifies seven public-API workloads before emitting CSV, including
immutable foreign-thread reads, shared resource changes, graph copies, freezing
and real clock-driven invalidation. Clone/freeze setup is measured separately.
Animation uses public aligned seeks with deterministic offsets; it does not
measure natural timer scheduling. Current-thread allocation counters exclude
other threads, native memory, UI dispatch, rendering and codec work.

## Local allocation comparison

Strict Release builds and all 94 WindowsBase, 794 presentation and 131 Skia tests
pass on each of .NET 8–11 on Linux. Allocation measurement used .NET 10.0.12:
five fresh processes for each variant, normal runtime configuration, no active
builds, no forced collections and no processor affinity. Every analytical checksum,
change-count, shared-identity, frozen-state and thread-access check passed.

The implementation fills two already-owned graph dictionaries directly and
creates ordinary-owner notification lists only when that graph has ordinary owners.
Getter passes, origin checks, identity maps, reservations and callback ordering
remain in place. Each repeat measured the same allocation per iteration below.

| Workload | Baseline bytes/iteration | Optimized bytes/iteration |
| --- | ---: | ---: |
| frozen-named-brush-read-owner | 0 | 0 |
| frozen-named-brush-read-foreign | 0 | 0 |
| retained-mesh-and-group-cached-bounds | 0 | 0 |
| shared-mesh-mutation-and-bounds | 608 | 576 |
| shared-material-mutation-and-bounds | 1,216 | 1,184 |
| retained-scene-clone-freeze-setup | 109,232 | 99,184 |
| manual-time-aligned-seek-opacity-invalidation | 392 | 360 |

[All 70 raw rows](results/comparison-all-70-rows.csv), [baseline identity](results/baseline-metadata.json)
and [optimized identity](results/optimized-metadata.json) preserve batch sizes,
elapsed timer ticks, thread identity, CPU quota, source and module hashes.
This bounded runner warms sixteen iterations and grows complete batches toward
20 ms. Tiered compilation and scheduling affect its elapsed times; no throughput,
Microsoft WPF speed or whole-application memory improvement is claimed.
Windows/macOS and native hardware comparisons remain pending.
