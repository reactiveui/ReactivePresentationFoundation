# Word fitting beside figures and centered floaters

## Verification

Windows WPF 11 and RPF produced identical page counts and page assignments for the anchor content boundaries, anchor element end and following run boundaries across 156 cases. Each document used a 200 × 64 DIP page, zero padding and margins, four 16 DIP lines, and either a side figure or centered floater. The RPF test measurer used the 6.59667 DIP advance of a Consolas 12 lowercase x measured on Windows. The 90 single-word comparisons used 60, 180 and 190 DIP anchors and lengths from 1 to 160. The 66 repeated-word comparisons used 60, 160 and 180 DIP anchors with eight words of one to eleven letters. The [regression tests](../../tests/RPF.Presentation.Tests/FlowFigurePageTests.cs) use deterministic ten-DIP advances to test exact fits, overflow, emergency breaks and the distinction between the end of an anchor and the following word.

## Pagination timing

`FlowAnchorWordBenchmarks.Paginate` alternates two prebuilt strings on an attached run and computes the page count after each edit. Baseline bfdcfdf0 and the change used the same Windows x64 machine, BenchmarkDotNet in-process Release builds, concurrent workstation GC, six warmups and sixteen measured iterations. Values are means ± BenchmarkDotNet error in milliseconds. Timing followed the separate profiling runs with profilers off. Other tests were running on this host.

| Anchor | Letters | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---|---:|---:|---:|---:|---:|
| Figure | 8 | 1.609 ± 0.0381 | 1.478 ± 0.0523 | 1.670 ± 0.1294 | 1.483 ± 0.0278 |
| Figure | 32 | 1.627 ± 0.0769 | 1.567 ± 0.0275 | 1.525 ± 0.1446 | 1.463 ± 0.0086 |
| Centered floater | 8 | 1.538 ± 0.0624 | 1.514 ± 0.0999 | 1.490 ± 0.0931 | 1.444 ± 0.0051 |
| Centered floater | 32 | 1.467 ± 0.0575 | 1.606 ± 0.0856 | 1.447 ± 0.0390 | 1.444 ± 0.0047 |

The eight-letter figure means are lower on both runtimes. Concurrent load limits attribution. All other intervals overlap and are inconclusive. The long centered case now produces two pages where the baseline produced one.

## EventPipe profiles

Separate CPU samples across 2,000 edits with a 32-letter word and a centered floater gave the following counts for `FlowDocumentPaginator.Paginate`.

| Runtime | Baseline self | Baseline inclusive | Changed self | Changed inclusive |
|---|---:|---:|---:|---:|
| .NET 10 | 0 | 2,678 | 0 | 2,653 |
| .NET 11 | 8 | 2,469 | 16 | 2,497 |

GCVerbose attributed approximately 64.5 and 74.4 MB of sampled `InheritedChildRefresh` data to `DependencyObject.BeginInheritedChildRefresh` in the baseline and 67.0 and 65.3 MB after the change, in runtime order. These operations include document edits and inherited formatting. Baseline `AppendLongToken` sampled 4.05 and 3.41 MB of strings. No strings were sampled there in the changed runs.

A first line pushed below the anchor needs one additional `FlowPaginationUnit` in the existing list so the planner can break between the anchor and text. Combining them into one unit placed the following word on the previous page. Allowing an unconditional break separated short figures from their text in multi-column tests. The separate unit uses the existing keep-with-next rule. The .NET 11 trace sampled four allocation ticks at `PaginationCollector.AddLeadingAnchor` (about 430 KB), while .NET 10 sampled none there. Low sample counts cannot establish an exact rate or zero allocation. The figures above exclude harness sites and do not measure steady-state rendering.
