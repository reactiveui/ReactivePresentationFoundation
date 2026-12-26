# Paragraph page breaks

## Windows comparison

On Windows x64, WPF 11 and RPF agreed in 1,232 comparisons. Documents used one 200 × 64 DIP column, zero page padding, Consolas 12 and a 16 DIP block line height. RPF used a fixed advance of 6.59667 DIP for the indentation probe. The temporary programs used public paginator and text pointer APIs.

- 760 documents varied the first paragraph from one to four lines and the middle paragraph from one to ten lines, followed by two lines. Nineteen combinations covered independent and combined line minima, keeps, continuations, conflicting keeps and explicit breaks. Page counts and the page of an interior position on every line matched. WPF applies `MinWidowLines` to the fragment before the break and `MinOrphanLines` to the fragment after it.
- 160 documents varied adjacent bottom margins of 0, 8, 16 and 24 DIP and top margins of 0 and 16 DIP. Page assignments and page counts matched, including when the combined space pushed a paragraph to the next page.
- 312 documents varied the indent from −66 to 99 DIP in 33 DIP steps and the final run from 2 to 53 characters. Page counts, forward and backward positions before the last character, and the run end matched. When a page starts inside a run, a backward position at the split belongs to the preceding page.

The .NET 11 Flow, Paragraph and Block suites passed 666 tests each on Windows x64 and Fedora x64, with no failures or skips. The [regression tests](../../tests/RPF.Presentation.Tests/FlowPaginationKeepTests.cs) use deterministic character widths. The [benchmark](FlowParagraphKeepBenchmarks.cs) measures an edit and repagination with competing keeps, plus a separate backward lookup in an already paginated run.

## BenchmarkDotNet results

Windows x64, Release, in-process, six warmups and sixteen measured iterations. The same benchmark binary per runtime exercised the library at 5d7aa999 and the changed library. Means ± BenchmarkDotNet error in microseconds. Profilers were off during timing. Windows and Fedora regression tests ran concurrently on this machine, limiting attribution.

| Workload | Lines or wrapped pages | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
| --- | ---: | ---: | ---: | ---: | ---: |
| BoundaryPage | 3 | 3.608 ± 0.1483 | 3.151 ± 0.1570 | 3.030 ± 0.0251 | 3.273 ± 0.0453 |
| BoundaryPage | 32 | 3.292 ± 0.0834 | 3.257 ± 0.0490 | 3.068 ± 0.0357 | 3.159 ± 0.0217 |
| Paginate | 3 | 888.129 ± 24.7274 | 848.647 ± 14.2729 | 797.896 ± 14.2097 | 781.603 ± 18.9629 |
| Paginate | 32 | 7375.680 ± 147.5827 | 6987.941 ± 118.1535 | 6798.386 ± 138.7170 | 6537.257 ± 90.1483 |

The 32-page lookup on .NET 10 and three-line pagination on .NET 11 have overlapping intervals and are inconclusive. The .NET 11 lookup took 0.09–0.24 µs longer. It now returns page 0 for the backward position at the first split, where the baseline returned page 1. A lookup by offset alone loses this distinction.

## EventPipe

Separate CPU sampling and GCVerbose runs performed 2,000 edits and 200,000 lookups at size 32. The table gives baseline → changed sample counts, self / inclusive.

| Method | .NET 10 | .NET 11 |
| --- | --- | --- |
| FlowDocumentPaginator.ComputePageCount | 0 / 8951 → 0 / 8896 | 0 / 7993 → 0 / 7693 |
| FlowDocumentPaginator.GetPageNumber | 14 / 537 → 21 / 598 | 12 / 540 → 22 / 553 |
| FlowPaginationPlanner.Plan | 1 / 7 → 1 / 7 | 1 / 4 → 0 / 7 |

The largest sampled allocations came from inherited property updates while copying the document. Dictionaries at TextElement.RefreshInheritedProperty accounted for 380 → 383 MB on .NET 10 and 374 → 385 MB on .NET 11. InheritedChildRefresh at DependencyObject.BeginInheritedChildRefresh accounted for 379 → 378 MB and 386 → 390 MB. These paths maintain inherited state on the copy. Sharing the editable original would lose isolation.

FlowPaginationPlanner.Plan allocated FlowSlab arrays for the page plan (2.77 → 3.09 MB and 3.52 → 2.77 MB) and BandStart arrays for subsequent incremental edits (2.98 → 2.13 MB and 2.56 → 2.24 MB). Reusing those buffers while the prior plan is live would overwrite its data. No allocation ticks were attributed directly to the changed boundary methods. Counts exclude unattributed setup and harness samples. Sampling cannot establish zero allocations.
