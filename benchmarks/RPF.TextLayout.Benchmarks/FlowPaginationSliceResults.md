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

## Comparing changed pages

CompareEditedPages toggles one character of the first paragraph with a
PagesChanged subscriber and reads the completed page count. The baseline
is d71512d6 with the same benchmark driver. This measures the synchronous
path through the same comparison used by dispatcher slices. The interrupted
comparison test separately checks when the event becomes observable.

The same Windows host, Release runtimes, GC, warmups and iteration count
were used with 96 invocations per iteration after shorter pilot iterations.
The sliced version ran first. The randomized tests continued in separate
processes. All confidence intervals overlap, so timing is inconclusive.

| Runtime | Paragraphs | Baseline ms ± error | Sliced ms ± error |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 100 | 2.931 ± 0.5319 | 2.298 ± 0.6504 |
| .NET 10.0.15 | 500 | 9.185 ± 0.6408 | 9.873 ± 1.4326 |
| .NET 11.0.0 | 100 | 1.996 ± 0.1563 | 2.275 ± 0.2606 |
| .NET 11.0.0 | 500 | 8.570 ± 0.6218 | 8.785 ± 0.2044 |

Separate --compare-pages profiles covered setup and 40 edits to one
100-paragraph document. EventPipe sampled thread time gave the following
self / inclusive counts.

| Method | .NET 10 baseline | .NET 10 sliced | .NET 11 baseline | .NET 11 sliced |
| --- | ---: | ---: | ---: | ---: |
| PaginateSlice | 0 / 609 | 0 / 569 | 1 / 556 | 0 / 525 |
| FindChangedPages or ComparePages | 0 / 72 | 0 / 131 | 0 / 104 | 0 / 55 |
| ComputeBandFingerprints | 5 / 77 | 10 / 133 | 2 / 111 | 3 / 61 |

Fingerprinting includes calls before an edit mutates the prior layout.
It remains a separate source of dispatcher latency. The comparison now
uses the published and pending lists directly, avoiding snapshots of
both lists. GcVerbose sampled only one PageRange[] allocation at
CaptureEarlierPages on the .NET 10 baseline. That is insufficient to
estimate savings. Layout stacks for RichGlyph at AppendTextGlyphs
accounted for 2,664,168 and 2,770,256 weighted bytes on .NET 10 and
2,664,160 and 2,023,864 on .NET 11 (baseline then sliced). These samples
include initial layout. They cannot establish per-edit allocation.

## Resuming column fingerprints

The comparison workload above ran again against the framework from
50162223 and the version with resumable fingerprinting. The baseline ran
first with the same Release host, GC and 96 invocations per iteration.
All intervals overlap, including the .NET 10 case with 500 paragraphs.
Throughput is inconclusive. This workload measures a full edit. It does
not measure dispatcher latency.

| Runtime | Paragraphs | Baseline ms ± error | Sliced ms ± error |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 100 | 1.888 ± 0.0829 | 2.005 ± 0.1309 |
| .NET 10.0.15 | 500 | 7.767 ± 0.6001 | 8.429 ± 0.0670 |
| .NET 11.0.0 | 100 | 1.775 ± 0.0810 | 1.798 ± 0.0572 |
| .NET 11.0.0 | 500 | 8.121 ± 0.4032 | 8.056 ± 0.1972 |

Separate EventPipe sampled thread time traces over 40 edits showed
ComputeBandFingerprints at 9 / 101 self / inclusive samples on .NET 10
and 3 / 55 on .NET 11. StyleMemo.Advance recorded 1 / 142 and 1 / 135
respectively. The samples include first execution and waits. The increased
inclusive count merits monitoring on large layouts.

GcVerbose attributed 2,025,568 and 2,877,872 weighted bytes on .NET 10
and 1,705,608 and 2,023,872 on .NET 11 to RichGlyph in AppendTextGlyphs
(baseline then sliced, including initial layout). The cursor retains
the layout and result in the existing style memo. No separate cursor
allocation was sampled. Sampling cannot resolve the size change of
the memo or prove zero allocations.
