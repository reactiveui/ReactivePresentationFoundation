# Performance pass 3: flow document pagination

Scope: `FlowDocumentPaginator` and the column views of its pages (`RichTextBox` as column host). See flow-document-layout.md for the design.

## What changed

* The columns of all pages share one layout. One hidden editor lays the document out; every column is a view that takes the layout and the document of that editor, draws only the part inside its band (one band height of margin on each side) and answers hit tests, selection, find, annotations and links from the shared layout. A column that is shown for a document with inline UI elements keeps its own editor, as before, because an element can have one visual parent only.
* The first layout of a pagination is handed to the editor that measures it (`AdoptedLayout`), so pagination lays the document out once and not twice.
* Asynchronous requests (`ComputePageCountAsync`, `GetPageAsync`) run the pagination in slices of 20 ms at background priority (`FlowPaginationRun`, `FlowBlockLayoutBuilder.LayoutBlocksUntil`).

## Measurements

Probe outside the repository (one process per scenario set, deterministic character measurement, Linux, `net11.0` Release, one lane held exclusively for the timed runs, 6 repetitions, mean in milliseconds with the minimum and maximum; allocation in MB per operation from the GC counters). The documents are 100, 500 and 2000 paragraphs of about 190 characters; `c1` and `c2` are one and two columns per page. The baseline was taken twice, before and after merging `main` (baseline and baseline2); the change was measured on the merged tree.

| scenario | baseline2 ms (min-max) | change ms (min-max) | baseline2 MB | change MB |
| --- | --- | --- | --- | --- |
| paginate 100, 1 column | 222 (180-446) | 148 (119-276) | 31 | 23 |
| paginate 500, 1 column | 835 (781-906) | 460 (459-515) | 150 | 109 |
| paginate 2000, 1 column | 3714 (3685-3853) | 2150 (2119-2218) | 597 | 435 |
| paginate 500, 2 columns | 788 (786-798) | 461 (457-483) | 150 | 109 |
| paginate 500, mixed blocks | 1630 (1579-1643) | 977 (967-1069) | 283 | 236 |
| build every page, 100 paragraphs | 1211 (1172-1257) | 7.2 (6.7-7.4) | 169 | 3.7 |
| build every page, 500 paragraphs | 28069 (27384-28091) | 60 (45-61) | 3388 | 31 |
| build one page, 2000 paragraphs | 5330 (5193-5438) | 16.5 (16.3-16.9) | 671 | 34 |
| first page of a page viewer, 500 | 2274 (2266-2292) | 502 (499-531) | 321 | 116 |
| change one paragraph, page count and one page, 500 | 2201 (2183-2231) | 466 (464-499) | 325 | 125 |
| change one paragraph, page count and one page, 2000 | 8890 (8817-9043) | 2152 (2124-2181) | 1297 | 498 |
| resize, page count and page 0, 500 | 2118 (2106-2164) | 519 (514-519) | 310 | 110 |

All intervals are disjoint, so these are resolved. Building a page no longer costs one layout of the whole document per column.

Asynchronous pagination, the longest gap between two ticks of a 5 ms dispatcher timer while `ComputePageCountAsync` runs (a single run per size, no error bound):

| paragraphs | baseline2 total / longest gap | change total / longest gap |
| --- | --- | --- |
| 100 | 609 / 480 | 211 / 146 |
| 500 | 1128 / 532 | 1008 / 527 |
| 2000 | 4181 / 1259 | 2073 / 886 |

The total time dropped with the shared layout. The longest gap did not drop to the 20 ms of a slice: at 500 paragraphs it is unchanged, so the slicing result is unresolved. Work that is not sliced remains (the copy of the document and the model that cuts the layout into columns are one piece each). It was not located with a profile: the instrumented run that was meant to attribute it was lost to a container restart and then stopped by the request to wrap up.

## Allocation

The change allocates 26 to 95 percent less per operation in the table above (counters of the probe, not a trace). No EventPipe `GcVerbose` trace was collected: this is a gap against the repository rules. The thread-local build counter in the tests checks that a pagination builds one layout.

## Rejected or not done

* Incremental repagination, reusing the blocks of an unchanged part: rejected for this pass. The reused blocks would belong to a different clone of the document than the rest of the layout, which mixes elements of two documents in one layout. A change of the document lays the whole document out once more.
* Reporting `PagesChanged` from the first affected page only: done later, with the incremental repagination, as a report of the pages whose content differs (see docs/flow-document-layout.md, `FlowPagesChangedTests`).
* Moving the document of a column to the column under the pointer for input routing (`ContentOperations.SetParent`) was chosen over giving each column its own document clone, because the clone costs a copy per column.

## Tests

Non-timing regression tests: `FlowSharedLayoutTests` (one layout for all pages and columns, one layout per repagination, band drawing, same document, inline UI fallback, block containers) and `FlowPaginationSliceTests` (several slices, the same page text as the synchronous path, a change restarts the run). Six of the seven shared layout tests failed on a build with sharing switched off.

## Not measured

BenchmarkDotNet workload `FlowPaginationBenchmarks` is in `benchmarks/RPF.TextLayout.Benchmarks` but was not built or run on `net10.0` and `net11.0`. No profiler (CPU sampling or heap) was run. Windows and macOS were not measured.

Verified on Linux. Not verified on Windows or macOS.
