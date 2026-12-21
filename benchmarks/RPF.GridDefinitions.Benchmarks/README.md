# Grid definition benchmark

This BenchmarkDotNet workload measures `Grid.ColumnDefinitions` with 4 and 32 columns. It has seven cases:

- `AddAndClear` adds one definition per column to the collection of a new grid and clears it.
- `InsertAndRemoveAtFront` inserts a definition at the front of the populated collection and removes it again.
- `IndexOfEach` looks up the index of every definition and reads it back through the indexer.
- `Enumerate` enumerates the definitions with `foreach`.
- `EditAndMeasure` removes the last column of a grid with one child per column, lays the grid out, adds the column back and lays it out again.
- `LogicalChildren` enumerates the logical children of the laid-out grid through `LogicalTreeHelper.GetChildren`.
- `Relayout` lays the same grid out again at an alternating width without an edit.

Run each target in Release without a profiler, for example:

```bash
dotnet build benchmarks/RPF.GridDefinitions.Benchmarks -c Release
dotnet benchmarks/RPF.GridDefinitions.Benchmarks/bin/Release/net11.0/RPF.GridDefinitions.Benchmarks.dll --filter '*GridDefinitionBenchmarks*' --inProcess --warmupCount 6 --iterationCount 20 --iterationTime 250 --artifacts /tmp/rpf-grid-definitions-bdn
```

For EventPipe captures, run the built DLL with `--trace <count>`. This runs 200,000 rounds of every case except `Relayout`; add a case name as a third argument to run only that case. Keep traces outside the repository.

## Linux measurement, 2026-12-20

In-process comparisons of the source before and after `ColumnDefinitionCollection` and `RowDefinitionCollection` became array-backed WPF-shaped collections, on one Linux x64 host with six warmups and 20 measured 250 ms iterations. Values are mean nanoseconds per operation ± BenchmarkDotNet error (half of the 99.9% confidence interval). The host ran other build and test processes at the same time, so every case was measured in two passes in opposite order, and `Enumerate` and `InsertAndRemoveAtFront` a third time after the last enumerator and shift changes. A case is faster or slower only when every pass agrees and the intervals do not overlap; otherwise it is inconclusive.

| Runtime | Case | Count | Baseline (ns) | Changed (ns) | Result |
| --- | --- | ---: | ---: | ---: | --- |
| .NET 10 | IndexOfEach | 4 | 21.46 ± 0.14 | 8.98 ± 0.27 | faster |
| .NET 10 | IndexOfEach | 32 | 769.9 ± 3.7 | 60.6 ± 2.4 | faster |
| .NET 10 | Enumerate | 4 | 19.93 ± 0.29 | 4.91 ± 0.39 | faster |
| .NET 10 | Enumerate | 32 | 76.34 ± 1.36 | 34.73 ± 0.36 | faster |
| .NET 10 | InsertAndRemoveAtFront | 4 | 4,513 ± 312 | 4,279 ± 81 | inconclusive |
| .NET 10 | InsertAndRemoveAtFront | 32 | 4,470 ± 182 | 4,309 ± 105 | inconclusive |
| .NET 10 | AddAndClear | 4 | 22,312 ± 354 | 24,815 ± 603 | inconclusive (first pass faster) |
| .NET 10 | AddAndClear | 32 | 135,463 ± 810 | 145,576 ± 9,244 | inconclusive (first pass faster) |
| .NET 10 | EditAndMeasure | 4 | 76,120 ± 1,289 | 75,439 ± 2,056 | inconclusive |
| .NET 10 | EditAndMeasure | 32 | 512,875 ± 7,442 | 496,266 ± 9,529 | faster (intervals barely separate) |
| .NET 10 | Relayout | 4 | 35,621 ± 348 | 36,173 ± 1,223 | inconclusive |
| .NET 10 | Relayout | 32 | 259,892 ± 2,615 | 244,889 ± 3,554 | inconclusive (first pass overlaps) |
| .NET 11 | IndexOfEach | 4 | 22.47 ± 0.97 | 8.94 ± 0.22 | faster |
| .NET 11 | IndexOfEach | 32 | 535.5 ± 9.6 | 63.2 ± 2.5 | faster |
| .NET 11 | Enumerate | 4 | 5.22 ± 0.10 | 4.36 ± 0.09 | inconclusive (earlier passes overlap) |
| .NET 11 | Enumerate | 32 | 29.48 ± 0.62 | 33.77 ± 1.12 | slower |
| .NET 11 | InsertAndRemoveAtFront | 4 | 4,045 ± 145 | 4,062 ± 117 | inconclusive |
| .NET 11 | InsertAndRemoveAtFront | 32 | 4,014 ± 109 | 3,955 ± 93 | inconclusive |
| .NET 11 | AddAndClear | 4 | 22,156 ± 3,016 | 26,284 ± 1,234 | inconclusive |
| .NET 11 | AddAndClear | 32 | 158,747 ± 25,666 | 136,065 ± 4,963 | inconclusive |
| .NET 11 | EditAndMeasure | 4 | 91,045 ± 18,370 | 74,694 ± 3,099 | inconclusive |
| .NET 11 | EditAndMeasure | 32 | 491,484 ± 22,859 | 639,028 ± 145,718 | inconclusive |
| .NET 11 | Relayout | 4 | 38,347 ± 4,166 | 35,991 ± 1,568 | inconclusive |
| .NET 11 | Relayout | 32 | 235,712 ± 8,827 | 297,267 ± 40,215 | inconclusive |

The table shows the last pass of each case. `IndexOfEach` is faster because `IndexOf` and `Contains` read the index that each definition keeps, as in WPF, instead of searching the list. Enumeration on .NET 11 with 32 columns is slower in every pass: the boxed list enumerator of the baseline is about 4 ns faster than the WPF-style class enumerator, which checks the version on every step. `Relayout` does not touch the changed code, so its spread shows the host noise.

Separate `gc-verbose` traces on .NET 11 with 32 columns and 200,000 rounds of each case sampled the same allocation weight before and after: `Enumerate` 3.50 MB in both, all of it the per-`foreach` enumerator (40 bytes, as for the boxed list enumerator); `InsertAndRemoveAtFront` about 419.5 MB in both and `EditAndMeasure` about 1,243.5 MB in both. Those two are dominated by inherited-property propagation when a definition's parent changes, the layout queue and the grid's cell cache, none of which this change touches. The collection allocates only the enumerator and its backing array when it grows. WPF exposes enumeration only through the interfaces, so the enumerator cannot be a struct. Sampled weights include harness and startup work and do not prove any path allocation-free.

### Grid logical children, 2026-12-20

A later change made the grid list its column and row definitions among its logical children, as WPF does, and made the definition setters adopt and detach collections as in WPF. `LogicalChildren` was compared in two passes in opposite order, with the same settings, against the source before that change, in which the logical children were only the child elements. The grid has one child per column, so the changed code yields twice as many logical children (8 or 64 instead of 4 or 32).

| Runtime | Count | Baseline (ns), passes 1 and 2 | Changed (ns), passes 1 and 2 | Result |
| --- | ---: | --- | --- | --- |
| .NET 10 | 4 | 99.6 ± 0.4, 125.5 ± 1.0 | 144.1 ± 1.5, 143.5 ± 1.8 | slower |
| .NET 10 | 32 | 237.4 ± 2.1, 338.4 ± 1.0 | 420.7 ± 3.6, 400.0 ± 5.9 | slower |
| .NET 11 | 4 | 118.4 ± 0.9, 101.1 ± 0.6 | 126.8 ± 1.0, 125.9 ± 0.7 | slower |
| .NET 11 | 32 | 347.8 ± 3.6, 249.9 ± 2.1 | 377.7 ± 2.3, 401.3 ± 3.2 | slower |

The cost per logical child is lower than before (about 6 ns instead of 7 to 11 ns with 32 columns), because the grid enumerator indexes the definition arrays and the child collection instead of using the visual collection enumerator. `Enumerate` and `InsertAndRemoveAtFront` were measured again in the same passes and did not change beyond the overlap of their intervals. `gc-verbose` traces on .NET 11 with 32 columns and 200,000 enumerations sampled 7.96 MB of child collection enumerators before and 15.61 MB of grid enumerators after: one enumerator per enumeration in both, now about twice as large because it tracks the two definition collections and the children, as WPF's grid enumerator does.

Verified on Linux. Not verified on Windows or macOS.
