# Figure page lookup

`FlowFigurePageBenchmarks.Lookup` calls `DynamicDocumentPaginator.GetPageNumber` on the start of the last run after attachment and pagination. Two paragraphs place the run inside the figure. Ten place it beyond the fourth visible line while the anchor paragraph continues. The clipped case returned 0 at baseline 9487cec8 and −1 with the change.

## Timing

Windows x64, Release, concurrent workstation GC, BenchmarkDotNet in process, six warmups and sixteen measured iterations per case. The same benchmark assembly ran against both versions on each runtime. Values are mean ± BenchmarkDotNet error in microseconds. Profilers were off during timing. Other builds and tests on this machine contributed load.

| Figure paragraphs | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---|---:|---:|---:|---:|
| 2 | 3.630 ± 0.291 | 4.035 ± 0.920 | 2.991 ± 0.115 | 3.252 ± 0.245 |
| 10 | 3.959 ± 0.513 | 3.340 ± 0.322 | 3.124 ± 0.213 | 3.339 ± 0.257 |

Every comparison has overlapping intervals. The timing effect is inconclusive.

## Profiling

Separate EventPipe sampled CPU traces over three million clipped lookups recorded the following self and inclusive sample counts for `GetPageNumber`.

| Runtime | Baseline self | Baseline inclusive | Changed self | Changed inclusive |
|---|---:|---:|---:|---:|
| .NET 10 | 156 | 5,779 | 185 | 5,530 |
| .NET 11 | 125 | 4,829 | 191 | 5,276 |

Separate GCVerbose traces sampled setup work including resource dictionary snapshots and font buffers. None of the four traces attributed a sampled allocation to the lookup itself. Sampling cannot prove zero allocation. The figure records carry two relative offsets and one line coordinate in the existing list. These measurements cover repeated lookups and exclude the cost of initial layout and pagination.
