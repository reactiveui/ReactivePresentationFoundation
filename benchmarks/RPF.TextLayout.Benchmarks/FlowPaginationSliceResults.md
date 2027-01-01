# Background page grouping and layout description

GroupForcedPages creates a fresh document, forces a page break before each
paragraph after the first, and pumps the dispatcher through completion.
The baseline uses the same benchmark against the unchanged framework at
b92142b3. Both builds used Release, Windows x64, Intel Core Ultra 9 185H
and concurrent workstation GC. BenchmarkDotNet ran in process with seven
warmups, 16 measured iterations, four invocations per iteration and an
unroll factor of one. The table gives mean milliseconds ± the half-width
of the 99.9% confidence interval. Profilers were off during timing.

| Runtime | Paragraphs | First measured | Baseline | Sliced |
| --- | ---: | --- | ---: | ---: |
| .NET 10.0.15 | 100 | Baseline | 70.83 ± 2.735 | 71.43 ± 5.666 |
| .NET 10.0.15 | 500 | Baseline | 382.85 ± 14.266 | 376.05 ± 18.085 |
| .NET 11.0.0 | 100 | Baseline | 64.86 ± 2.362 | 71.24 ± 1.013 |
| .NET 11.0.0 | 500 | Baseline | 352.72 ± 5.228 | 379.35 ± 17.857 |
| .NET 11.0.0 | 100 | Sliced | 67.65 ± 1.607 | 69.17 ± 3.157 |
| .NET 11.0.0 | 500 | Sliced | 361.64 ± 6.997 | 365.65 ± 5.795 |

Both .NET 10 intervals overlap. The first .NET 11 comparison showed a
slowdown at both sizes. Reversing the order produced overlapping intervals
at both sizes. A separate randomized test process was active during timing.
The throughput effect is inconclusive. The reason to keep the change is
that the dispatcher can regain control during description and page grouping.
The benchmark measures total time and cannot establish a maximum pause.

## Separate EventPipe profiles

Each --forced-pages run paginated 40 documents of 100 paragraphs.
The sampled thread time profile gave the following self / inclusive sample
counts. Inclusive counts can include waits.

| Method | .NET 10 baseline | .NET 10 sliced | .NET 11 baseline | .NET 11 sliced |
| --- | ---: | ---: | ---: | ---: |
| FlowDocumentPaginator.PaginateSlice | 0 / 1021 | 0 / 1363 | 0 / 1041 | 1 / 1294 |
| FlowPaginationRun.StepLayout | 0 / 648 | 0 / 628 | 0 / 572 | 0 / 611 |
| FlowPaginationRun.DescribeLayout | 0 / 33 | 0 / 40 | 0 / 25 | 2 / 35 |

GcVerbose sampled the following allocation weights in bytes across each run,
attributed to the nearest framework method. These rows exclude harness and
document setup stacks.

| Type and method | .NET 10 baseline | .NET 10 sliced | .NET 11 baseline | .NET 11 sliced |
| --- | ---: | ---: | ---: | ---: |
| TextCluster[] in TextServices.ShapeFormatted | 71,724,472 | 72,580,608 | 79,163,992 | 79,064,816 |
| RichGlyph in RichLayoutBuilder.AppendToken | 59,256,536 | 59,575,584 | 51,903,328 | 52,444,776 |

These buffers hold shaped text and layout data for each fresh document.
Publication now takes ownership of the completed slab list and alternates
page buffers. The baseline contained only one PageRange[] sample in
GroupPages on .NET 10 and one FlowSlab[] sample in Commit on .NET 11.
The samples are too sparse to quantify a saving or establish zero allocation.
