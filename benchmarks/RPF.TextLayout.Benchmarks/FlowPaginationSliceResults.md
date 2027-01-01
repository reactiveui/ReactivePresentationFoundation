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
includes resumable layout description and grouping with the same driver. This measures the synchronous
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

The comparison workload above ran again after page comparison became
resumable, before and after adding resumable fingerprinting. The baseline ran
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

## Painted sections that span multiple pages

CompareNestedPages edits the first paragraph of two nested sections with
different backgrounds and listens for changed pages. This comparison
uses the text-chunk implementation with recursive box traversal and the resumable walk
with the same benchmark assembly. The baseline ran first. Both used
four invocations, seven warmups and 16 iterations under the same Release
runtime, host and GC settings as above.

| Runtime | Paragraphs | Recursive ms ± error | Sliced ms ± error |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 100 | 84.26 ± 6.412 | 88.62 ± 6.147 |
| .NET 10.0.15 | 500 | 437.76 ± 30.056 | 483.08 ± 21.949 |
| .NET 11.0.0 | 100 | 77.24 ± 5.356 | 75.22 ± 5.303 |
| .NET 11.0.0 | 500 | 393.69 ± 25.549 | 356.10 ± 6.297 |

Both .NET 10 intervals overlap. The .NET 11 intervals overlap for 100
paragraphs and separate in favor of the change at 500. Concurrent test
compilation varied during these runs, limiting that comparison. In the
zero-budget test, the original candidate fingerprint pass yielded three
dispatcher turns for 40 paragraphs on 20 pages. The iterative walk gives
at least 80 and can abandon an unfinished change before publication.

Separate --nested-pages EventPipe traces covered 40 edits to 100
paragraphs. StyleMemo.Advance had 0 / 48 and 0 / 51 self / inclusive
samples for .NET 10 and 0 / 41 for both .NET 11 runs. GcVerbose attributed
77,801,032 and 79,284,688 weighted bytes to TextCluster[] at
TextServices.ShapeFormatted on .NET 10, and 76,429,824 and 77,464,064 on
.NET 11. These include initial layout. No samples isolated the small stack
of parent positions created only when a box has children. It keeps a
parent reference and next sibling index per level while suspended.
Rescanning from the root would repeat completed work on every turn.

## Copying nested sections and lists

CopyNestedBlocks builds a fresh section containing a numbered list and
computes the page count through the dispatcher. The baseline used the
iterative fingerprint implementation with the original recursive copier.
The candidate also suspends copying between list items and child blocks.
The same Windows Release builds, GC settings, seven warmups, 16 measured
iterations and four invocations per iteration were used, baseline first.

| Runtime | Items | Recursive ms ± error | Sliced ms ± error |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 100 | 118.1 ± 7.00 | 125.1 ± 4.82 |
| .NET 10.0.15 | 500 | 633.5 ± 35.27 | 639.1 ± 46.29 |
| .NET 11.0.0 | 100 | 115.6 ± 4.96 | 96.36 ± 1.632 |
| .NET 11.0.0 | 500 | 567.9 ± 37.56 | 577.06 ± 16.788 |

Only .NET 11 with 100 items had separate intervals. Concurrent compilation
and tests varied between runs, limiting conclusions about throughput. The
four revision and interruption tests fail against the recursive copier
because it finishes the entire container before the observation turn.

Separate EventPipe runs used --nested-copy with 40 documents of 100 items.
ContinueCopy had 0 / 429 and 0 / 374 self / inclusive samples on .NET 10
and 0 / 338 and 1 / 389 on .NET 11. The new cursor's Advance method
had 2 / 357 and 1 / 373 respectively. GcVerbose sampled 2,345,200 and
2,664,232 weighted bytes of ListItem in CloneList on the two baselines.
CopyNextItem accounted for 1,918,800 weighted bytes on each runtime.
The detached copy requires separate ListItem instances to preserve the
original tree. A stack of value-type frames retains one position per
ancestor across dispatcher calls. No frame array appeared in the sampled
allocations, so its contribution cannot be quantified from these traces.

## Copying tables with formatted cells

CopyRichTable builds a fresh one-column table with three runs per row,
two inside nested bold and italic spans. It requests background pagination
and pumps the dispatcher until completion. The baseline already sliced
lists and sections. The same driver ran before and after slicing tables
and inline collections on Windows x64 with concurrent workstation GC,
Release, seven warmups, 16 measured iterations and four invocations per
iteration. Errors are half-widths of the 99.9% confidence intervals.

| Runtime | Rows | Recursive ms ± error | Sliced ms ± error |
| --- | ---: | ---: | ---: |
| .NET 10 | 100 | 225.2 ± 5.73 | 250.4 ± 12.44 |
| .NET 10 | 500 | 1,343.1 ± 33.20 | 1,365.7 ± 69.52 |
| .NET 11 | 100 | 256.4 ± 7.71 | 234.8 ± 13.99 |
| .NET 11 | 500 | 1,319.7 ± 17.15 | 1,184.8 ± 14.07 |

The smaller .NET 10 case was slower. Its 500-row intervals overlap and
are inconclusive. Both .NET 11 means were lower. Concurrent builds and
tests varied during measurement, so these results establish no general
throughput improvement. The eight interruption tests fail with the old
copier and pass with the new one, including edits during a detached copy.

Separate EventPipe runs used --rich-table-copy with 40 tables of 100 rows.
ContinueCopy had 0 / 1,510 and 0 / 1,520 self / inclusive CPU samples on
.NET 10 and 0 / 1,397 and 12 / 1,426 on .NET 11. Advance accounted for
0 / 927 and 0 / 1,033 respectively. GcVerbose attributed 2,129,952 and
1,812,200 weighted bytes of TableCell to CloneCell and 2,557,888 and
1,807,400 to CopyCell, excluding cells created by benchmark setup.
Each detached row needs its own cells because attaching an existing cell
would change the source tree. No frame array was sampled at the cursor.
These samples cannot establish a change in total allocations.
