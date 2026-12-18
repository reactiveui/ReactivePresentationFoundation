# Wrapped text benchmark

This benchmark measures four wrapped labels from the dashboard's binding-validation workspace with the portable Skia text backend. Each operation creates and measures new `TextBlock` instances at a 220-DIP width. It exercises repeated prefix shaping; it does not measure a native window, the compositor, or cold application startup.

Build and run from the repository root:

```powershell
dotnet build benchmarks/RPF.TextLayout.Benchmarks/RPF.TextLayout.Benchmarks.csproj -c Release -m:1
dotnet benchmarks/RPF.TextLayout.Benchmarks/bin/Release/net10.0/RPF.TextLayout.Benchmarks.dll --filter '*WrappedTextBenchmarks*' --inProcess --warmupCount 5 --iterationCount 15
```

On 13 November 2026, separate in-process BenchmarkDotNet runs on a Windows 11 i7-12650H using .NET 10.0.14 measured 65.43 ± 0.41 ms before bounded shaper reuse and 1.757 ± 0.030 ms afterward. Managed allocation was 770.16 KB and 640.65 KB per operation respectively. These are warm detached-control measurements on one machine, not general startup or cross-platform guarantees. The normal out-of-process BenchmarkDotNet harness exceeded its two-minute build limit on that machine, so the reported runs used the in-process toolchain in separate application processes.

For an end-to-end check, three alternating cold launches of the same Windows portable dashboard output differed only in the `RPF.Wpf.Skia` assembly. Constructing and showing the validation window together took 3.01, 7.33 and 7.25 seconds before the change, and 0.74, 0.70 and 0.61 seconds with the initial pool implementation. All six runs produced passing collection and validation receipts. A subsequent launch with the final, testable factory implementation took 1.05 seconds for construction and `Show` together. These observations do not replace interactive visual checks or establish Fedora or native desktop performance.

A separate GC-verbose EventPipe recording of the optimized benchmark contained about 2.01 GB of sampled allocation weight across the full benchmark process. About 46.2 MB of sampled weight had a `SkiaShaperPool` frame; the largest attributed types were the glyph and position arrays returned by SkiaSharp. The samples also included about 2.8 MB attributed to the pool's stack objects. These sampled totals include warmup and harness activity and are not per-operation allocation counts; use the BenchmarkDotNet managed allocation column for that comparison.

## Block container range text

`BlockContainerRangeTextBenchmarks` reads `TextRange.Text` for a whole document of 64 paragraphs with 0, 8 or 64 block containers. A container now adds a paragraph break to the text, as `TextRangeBase.GetTextInternal` writes it.

On 10 December 2026, on a 4-core Linux container, in-process BenchmarkDotNet runs (10 warmup, 25 iterations) of the unchanged and changed builds in separate processes gave these means with the 99.9% error half-interval:

| Runtime | Containers | Before | After |
|---|---:|---:|---:|
| net10.0 | 0 | 1.997 ± 0.295 µs | 1.923 ± 0.014 µs |
| net10.0 | 8 | 3.528 ± 0.293 µs | 4.477 ± 0.299 µs |
| net10.0 | 64 | 4.515 ± 0.308 µs | 5.233 ± 0.171 µs |
| net11.0 | 0 | 1.932 ± 0.191 µs | 2.012 ± 0.066 µs |
| net11.0 | 8 | 3.270 ± 0.221 µs | 4.136 ± 0.268 µs |
| net11.0 | 64 | 4.562 ± 0.254 µs | 5.685 ± 0.541 µs |

Documents without containers are unchanged (overlapping intervals). Documents with containers read about 0.7 to 1.1 µs slower, which is the longer text; the intervals do not overlap. No EventPipe allocation trace or profile was collected, so this records no allocation finding. Windows and macOS were not run, and a single machine with a short in-process run is the measurement limit.

## Fixed document editor

`FixedTextEditorBenchmarks` hosts a 24-page fixed document in a `DocumentViewer` (6 paragraphs of 4 lines per page, the first line of each paragraph short) and measures the editor of the viewer: `SelectByKeyboard` runs the selection commands of a line end, six lines down, two lines up, a line start and a word right and left from a caret on the second page; `HighlightAfterSelectionChange` selects from the second to the fourth page, draws the highlight visual of those pages and collapses the selection; `FindOnTheLastPage` searches the whole document for a text that only the last page holds. `HighlightAfterSelectionChange` used to parse the font again for every glyph of every draw (`OpenTypeGlyphGraph.ReadLocations` and `OpenTypeFontMetrics.Parse`, about 2.7 s per operation); the glyph tables of a face are now read once, the outline of a glyph is kept with its face, a run that is drawn again shares its frozen outlines, and a selection change redraws only the pages whose highlights changed (see the glyph outlines section).

## Glyph outlines

`GlyphRunOutlineBenchmarks` loads DejaVu Sans (Arial on Windows and macOS) once and reads the same 16 or 64 glyphs of one run on every operation: `GlyphOutlines` calls `GlyphTypeface.GetGlyphOutline` for each glyph, `RunGeometry` calls `GlyphRun.BuildGeometry` and `DrawRun` draws the run into a `DrawingGroup`.

The glyph tables of a face (`head`, `maxp`, `loca`, the glyph data and the instance table) are validated once per face (`OpenTypeGlyphGraph.GlyphTables`, held lazily by `OpenTypeFontData`, which typefaces of one file share), the horizontal metrics are the ones the face parsed when it was loaded, and the frozen outline of a glyph at a size is kept per face in two generations of at most 512 outlines (`OpenTypeGlyphGeometryCache`). A glyph run that is drawn more than once records, for every drawing after the first, one frozen `StreamGeometry` with the figures of `BuildGeometry` and one polyline segment per contour (`GlyphRun.GetDrawingGeometry`), so freezing it visits a few objects per contour instead of one per edge; `BuildGeometry` still returns a fresh geometry as in WPF. Measured on 18 December 2026 on Linux x64 (4 shared cores, .NET 10.0.16 and 11.0.1, SDK 11.0.101), Release, in process, 5 warm-up and 15 measured iterations, the unchanged and changed builds one after the other in one session; mean ± error (99.9 %):

| Runtime | Workload | Glyphs | Before | After |
| --- | --- | --- | --- | --- |
| net10.0 | HighlightAfterSelectionChange | | 2.670 ± 0.222 s | 1.335 ± 0.052 ms |
| net10.0 | GlyphOutlines | 16 | 39.52 ± 3.23 ms | 0.570 ± 0.013 ms |
| net10.0 | GlyphOutlines | 64 | 171.59 ± 14.39 ms | 2.581 ± 0.076 ms |
| net10.0 | RunGeometry | 16 | 41.20 ± 5.42 ms | 4.692 ± 0.385 ms |
| net10.0 | RunGeometry | 64 | 188.16 ± 19.97 ms | 22.85 ± 1.82 ms |
| net10.0 | DrawRun | 16 | 44.84 ± 4.38 ms | 9.78 ± 1.03 µs |
| net10.0 | DrawRun | 64 | 187.49 ± 18.71 ms | 10.49 ± 0.69 µs |
| net11.0 | HighlightAfterSelectionChange | | 2.704 ± 0.153 s | 1.212 ± 0.138 ms |
| net11.0 | GlyphOutlines | 16 | 37.36 ± 4.57 ms | 0.569 ± 0.046 ms |
| net11.0 | GlyphOutlines | 64 | 170.37 ± 16.54 ms | 2.526 ± 0.130 ms |
| net11.0 | RunGeometry | 16 | 45.96 ± 0.60 ms | 4.479 ± 0.455 ms |
| net11.0 | RunGeometry | 64 | 190.64 ± 20.68 ms | 24.84 ± 1.85 ms |
| net11.0 | DrawRun | 16 | 45.33 ± 3.92 ms | 10.64 ± 0.22 µs |
| net11.0 | DrawRun | 64 | 193.00 ± 15.52 ms | 10.75 ± 0.42 µs |

No interval overlaps. The means are of warmed operations. The first two operations of `HighlightAfterSelectionChange` (BenchmarkDotNet's two jitting operations, which draw the selected runs for the first and the second time) took 2.97 s and 2.88 s before and 0.87 s and 1.34 s after on net10.0, and 3.00 s and 2.83 s before and 0.87 s and 1.32 s after on net11.0: the first drawing outlines the runs from the kept glyph outlines, the second outlines them once more and freezes the packed copy, and later drawings reuse it.

Allocation (EventPipe `GcVerbose` traces of the net11.0 benchmark runs, 3 warm-up and 8 measured iterations, sampled bytes divided by the operations of the trace run, first operations included): `HighlightAfterSelectionChange` went from about 442 MB per operation (5.74 GB over 13 operations, led by `OpenTypeGlyphGraph.ReadLocations` 311 MB, `OpenTypeFontMetrics.Parse` 239 MB and `OpenTypeGlyphGraph.Traverse` 232 MB of self allocation) to 662 MB in all, nearly all of it in the first two drawings (`GlyphRun.BuildGeometry` 619 MB, mostly the `LineSegment` objects of `GeometryAlgorithms.FromPolygons` and their property values; `GlyphRun.PackOutlines` about 30 MB); the 11 warmed operations sampled about 0.96 MB, all in the drawing group that `DrawingGroupRecording` builds for the highlight visual (`CreateScope`, `DrawingCollection.Add`), and nothing in font, glyph table or outline code. `GlyphOutlines` went from about 5.0 MB to 1.17 MB per operation; what remains is the copy that `GetGlyphOutline` returns (`PathGeometry.CreateFromGeometry` and `Freezable.CloneSession`, about 29 KB per glyph), which WPF's contract of a new geometry per call requires. `RunGeometry` went from about 12.7 MB to 9.1 MB per operation (the outlining in `GetOutlinedPathGeometry` and its segments). `DrawRun` went from about 13.2 MB to 13 KB per operation, which is the `GeometryDrawing` that closing the `DrawingGroup` builds (`DrawingGroupRecording.CreateGeometryDrawing`); `DrawGlyphRun` into a recorder allocates under 1 KiB once the run was drawn twice (`GlyphOutlineCacheTests`). CPU samples (`dotnet-sampled-thread-time`) of `HighlightAfterSelectionChange` fell from 30,324 to 1,726; most of what remains is freezing in the second drawing (`DependencyProperty.CaptureApplicableDefaults`, 616 self samples).

## Fixed document text range and insertion positions

`FixedTextSelectionBenchmarks` reaches the internal text container of a fixed document through its service provider, with deterministic character measurement, on pages of 10 or 40 lines. `ReadAllText` reads the text of the range of all text, `SelectAllAndClear` selects all text and clears the selection, and `WalkInsertionPositions` steps through every insertion position of the document with `ITextPointer.GetNextInsertionPosition`. The last one returns zero on a build without the interface member, so only the changed build has a result for it.

On 11 December 2026, on a 4-core Linux container, two in-process BenchmarkDotNet runs per runtime (5 warmup, 15 iterations) of the unchanged and changed builds in separate processes gave these means (the range of the two runs, each with a 99.9% error half-interval of 2 to 10%):

| Runtime | Lines | Benchmark | Before | After | Allocated before / after |
|---|---:|---|---:|---:|---|
| net10.0 | 10 | ReadAllText | 359 to 361 ns | 451 to 493 ns | 1432 B / 1.57 KB |
| net10.0 | 40 | ReadAllText | 1.01 to 1.07 µs | 1.08 to 1.19 µs | 4552 B / 4.62 KB |
| net10.0 | 10 | SelectAllAndClear | 2.35 to 2.40 µs | 2.60 to 2.70 µs | 2592 B / 2.68 KB |
| net10.0 | 40 | SelectAllAndClear | 7.90 to 8.14 µs | 7.93 to 8.55 µs | 8448 B / 8.4 KB |
| net11.0 | 10 | ReadAllText | 340 to 342 ns | 418 to 455 ns | 1432 B / 1.57 KB |
| net11.0 | 40 | ReadAllText | 951 to 967 ns | 1.03 to 1.09 µs | 4552 B / 4.62 KB |
| net11.0 | 10 | SelectAllAndClear | 2.30 to 2.41 µs | 2.56 to 2.61 µs | 2592 B / 2.68 KB |
| net11.0 | 40 | SelectAllAndClear | 7.83 to 8.23 µs | 7.98 to 7.99 µs | 8448 B / 8.4 KB |
| net10.0 | 10 | WalkInsertionPositions | none | 146 to 148 µs | 162 KB |
| net10.0 | 40 | WalkInsertionPositions | none | 599 to 619 µs | 663 KB |
| net11.0 | 10 | WalkInsertionPositions | none | 139 to 147 µs | 162 KB |
| net11.0 | 40 | WalkInsertionPositions | none | 595 to 617 µs | 663 KB |

At 10 lines the range of all text is about 80 to 130 ns slower and the selection about 200 to 300 ns slower, because the range now holds two frozen pointers instead of two place records (about 130 to 170 B more per operation); the intervals of the two builds do not overlap. At 40 lines the intervals overlap and the result is inconclusive. The walk over all insertion positions is new, so there is no earlier build to compare, and it allocates about 16 KB per line: each step clones pointers in `TextPointerBase` and `IsInsideCompoundSequence` allocates a two-element array. No EventPipe allocation trace or CPU profile was collected, so these allocation sources are from reading the code, not from sampled bytes. Windows and macOS were not run, and a single machine with a short in-process run is the measurement limit.

## Table cell range

`TableCellRangeBenchmarks` builds a table of 50 rows of 20 cells in which every seventh row and column holds a cell that spans two rows and two columns (about 1,000 cells). The range runs from the start of a cell in row 5 to the end of a cell in row 25, eight columns to the right, so its ends are in different cells. `CreateRange` builds `new TextRange(first, last)` and reads `IsEmpty`, `CreateRangeAfterSpanChange` first changes the `ColumnSpan` of a cell elsewhere in the table and then does the same (the change makes the cells be placed on the grid again), `ReadText` reads `TextRange.Text` of a prepared range, and `ApplyFormatting` applies `FontWeight` to a prepared range. The unchanged build keeps the range flat between its two offsets; the changed build finds the rectangle of cells between the ends (`TextRangeEditTables.BuildCellRange`), so the work and the selected text differ (the range of the changed build holds 21 rows of 9 cells, the unchanged one all text between the offsets), and `ReadText` and `ApplyFormatting` are not like-for-like operations.

The changed build keeps the grid of the cells on the table (`FlowTableGrid.Build`) until the document changes, the rows or cells of a table are reparented, or a span of a cell changes, creates the two segments at the ends of the range and the others only when the text, formatting or containment of the range is used, and formats all rows of a range in one pass over the document (`FlowDocument.ApplyProperty` with several ranges).

On 13 December 2026, on a 4-core Linux container, in-process BenchmarkDotNet runs (5 warmup, 15 iterations) of the unchanged and changed builds in separate processes gave these means with the 99.9% error half-interval:

| Runtime | Method | Before | After |
|---|---|---:|---:|
| net10.0 | CreateRange | 18.88 ± 0.71 µs | 88.23 ± 4.59 µs |
| net10.0 | CreateRangeAfterSpanChange | 896.01 ± 14.05 µs | 1,769.45 ± 28.83 µs |
| net10.0 | ReadText | 24.31 ± 0.28 µs | 16.41 ± 0.57 µs |
| net10.0 | ApplyFormatting | 1,320.65 ± 18.69 µs | 750.88 ± 12.19 µs |
| net11.0 | CreateRange | 18.51 ± 0.41 µs | 86.48 ± 1.64 µs |
| net11.0 | CreateRangeAfterSpanChange | 895.23 ± 22.45 µs | 1,703.63 ± 44.13 µs |
| net11.0 | ReadText | 26.96 ± 0.95 µs | 18.78 ± 0.38 µs |
| net11.0 | ApplyFormatting | 1,265.99 ± 28.40 µs | 700.24 ± 9.53 µs |

All intervals are far apart. Creating a range over cells in an unchanged table is about 4.6 times the unchanged build, formatting it takes about 0.55 times. When a span changed since the last range, the cells are placed on the grid again (the change itself costs about 0.9 ms in both builds, so the added cost is about 0.8 ms, which is almost all of `FlowTableGrid.Build`: enumerating the 1,000 cells and reading their spans). A first version of this change, without the cached grid, lazily created segments and the one pass formatting, measured 995 µs and 1,074 µs for `CreateRange` and 3.08 ms and 3.13 ms for `ApplyFormatting` on net11.0 and net10.0. No EventPipe CPU sample or GcVerbose allocation trace was collected for this change (no profiler is installed in this environment), so there is no allocation finding and the split of the remaining 70 µs of `CreateRange` is not measured. Windows and macOS were not run, and a single machine with a short in-process run is the measurement limit.

## List editing commands

`RichTextBoxListEditingBenchmarks` runs the list commands of a rich text box over 100 or 1000 paragraphs or list items: `ToggleBulletsOnAndOff` turns every paragraph into a list item and back with ToggleBullets, `SwitchMarkerStyle` changes the one list of the items from bullets to numbers and back with ToggleNumbering and ToggleBullets, and `IndentAndOutdent` indents all items of the list by one level and takes the level away again.

On 13 December 2026, on a 4-core Linux container, in-process BenchmarkDotNet runs (3 warmup, 12 iterations) of the unchanged build and the changed build in separate processes, one after the other, gave these means with the 99.9% error half-interval:

| Runtime | Items | Method | Before | After |
|---|---:|---|---:|---:|
| net10.0 | 100 | ToggleBulletsOnAndOff | 56.25 ± 2.51 ms | 55.73 ± 0.61 ms |
| net10.0 | 100 | SwitchMarkerStyle | 15.24 ± 0.45 ms | 14.68 ± 0.46 ms |
| net10.0 | 100 | IndentAndOutdent | 29.05 ± 0.69 ms | 29.79 ± 1.37 ms |
| net10.0 | 1000 | ToggleBulletsOnAndOff | 5,025.89 ± 172.02 ms | 4,799.13 ± 143.03 ms |
| net10.0 | 1000 | SwitchMarkerStyle | 194.60 ± 15.16 ms | 184.26 ± 3.14 ms |
| net10.0 | 1000 | IndentAndOutdent | 2,923.52 ± 58.37 ms | 2,856.17 ± 122.52 ms |
| net11.0 | 100 | ToggleBulletsOnAndOff | 50.35 ± 3.30 ms | 49.14 ± 1.59 ms |
| net11.0 | 100 | SwitchMarkerStyle | 13.30 ± 0.32 ms | 13.76 ± 0.57 ms |
| net11.0 | 100 | IndentAndOutdent | 24.45 ± 0.83 ms | 25.66 ± 1.10 ms |
| net11.0 | 1000 | ToggleBulletsOnAndOff | 4,342.06 ± 168.91 ms | 4,253.20 ± 376.51 ms |
| net11.0 | 1000 | SwitchMarkerStyle | 176.86 ± 4.37 ms | 164.94 ± 5.50 ms |
| net11.0 | 1000 | IndentAndOutdent | 2,902.52 ± 158.38 ms | 2,713.46 ± 105.48 ms |

Only `SwitchMarkerStyle` with 1000 items on net11.0 is a difference (the changed build is about 7% faster, which fits a style change that no longer looks at the neighbouring lists, though no profile confirms it); every other pair overlaps and is inconclusive. A first pair of runs of the changed build before the flow direction of a merge was limited to the moved items showed 11% more time for `IndentAndOutdent` with 1000 items; the final build was measured again with the unchanged build in the same session. The commands take seconds for 1000 items in both builds, and ToggleBulletsOnAndOff and IndentAndOutdent take about 90 to 120 times as long for ten times the items, so their cost grows faster than linearly in both builds; this is the existing cost, not a change. Where the time goes was not profiled: no EventPipe CPU sampling or allocation trace was collected, so this records no bottleneck and no allocation finding. Windows and macOS were not run; the container is shared and noisy (the unchanged build varied by 15% between two sessions), and the runs are short in-process runs.

## Caret across paragraph boundaries

`RichTextBoxParagraphBoundaryBenchmarks` runs the keys of a rich text box over a document of 100 or 400 paragraphs of 23 characters, without layout: `MoveAcrossBoundaries` puts the caret at the end of a paragraph in the middle and presses Right and Left 16 times each (every press crosses the paragraph boundary), `MoveByLinesAcrossBoundaries` presses Down, Up, End and Home 16 times each from the same place, `DeleteAtParagraphEnds` puts the caret at the end of 16 paragraphs spread over the document and presses Delete at each, and `BackspaceAtParagraphStarts` presses Backspace at the start of 16 other paragraphs. A fresh editor is built before each iteration (`IterationSetup`, one invocation per iteration), because the deleting methods change the document. A document of 1000 paragraphs was refused by the in-process toolchain as too slow for a single invocation, so 400 is the largest size.

The unchanged build cannot rest the caret at the end of a paragraph, so Delete and Backspace do nothing there and the two deleting methods measure 16 no-op key presses; the changed build joins 16 pairs of paragraphs (the method returns 84 or 384 paragraphs instead of 100 or 400). Their times are therefore not like-for-like and show what the new behaviour costs, not a regression of existing work. The movement methods run the same work in both builds (the caret positions differ at the boundary, the keys do not).

On 13 December 2026, on a 4-core Linux container, in-process BenchmarkDotNet runs (3 warmup, 12 iterations, one invocation per iteration) of the unchanged and changed builds in separate processes, one after the other, gave these means with the 99.9% error half-interval:

| Runtime | Paragraphs | Method | Before | After |
|---|---:|---|---:|---:|
| net10.0 | 100 | MoveAcrossBoundaries | 2.464 ± 0.119 ms | 2.284 ± 0.313 ms |
| net10.0 | 100 | MoveByLinesAcrossBoundaries | 4.308 ± 0.321 ms | 3.991 ± 0.090 ms |
| net10.0 | 100 | DeleteAtParagraphEnds | 2.321 ± 0.069 ms (no-op) | 89.62 ± 4.59 ms |
| net10.0 | 100 | BackspaceAtParagraphStarts | 2.729 ± 0.061 ms (no-op) | 99.21 ± 6.32 ms |
| net10.0 | 400 | MoveAcrossBoundaries | 8.321 ± 0.423 ms | 8.525 ± 0.473 ms |
| net10.0 | 400 | MoveByLinesAcrossBoundaries | 14.41 ± 0.93 ms | 14.90 ± 1.55 ms |
| net10.0 | 400 | DeleteAtParagraphEnds | 9.007 ± 1.316 ms (no-op) | 548.2 ± 21.5 ms |
| net10.0 | 400 | BackspaceAtParagraphStarts | 9.358 ± 0.571 ms (no-op) | 551.7 ± 66.4 ms |
| net11.0 | 100 | MoveAcrossBoundaries | 2.439 ± 0.126 ms | 3.256 ± 1.617 ms |
| net11.0 | 100 | MoveByLinesAcrossBoundaries | 4.156 ± 0.168 ms | 4.322 ± 0.363 ms |
| net11.0 | 100 | DeleteAtParagraphEnds | 2.234 ± 0.034 ms (no-op) | 89.00 ± 5.47 ms |
| net11.0 | 100 | BackspaceAtParagraphStarts | 2.699 ± 0.099 ms (no-op) | 89.11 ± 2.78 ms |
| net11.0 | 400 | MoveAcrossBoundaries | 8.278 ± 0.365 ms | 8.649 ± 0.932 ms |
| net11.0 | 400 | MoveByLinesAcrossBoundaries | 14.60 ± 1.33 ms | 14.50 ± 0.49 ms |
| net11.0 | 400 | DeleteAtParagraphEnds | 8.357 ± 0.455 ms (no-op) | 486.3 ± 48.8 ms |
| net11.0 | 400 | BackspaceAtParagraphStarts | 9.669 ± 0.634 ms (no-op) | 503.6 ± 31.4 ms |

Every pair of movement results overlaps, so the movement is inconclusive (no measurable cost for resolving the caret offset at a paragraph end, which runs one more offset comparison per pointer); the net11.0 `MoveAcrossBoundaries` run at 100 paragraphs has a median of 2.467 ms and one slow iteration. A join takes about 5.6 ms at 100 paragraphs and about 30 to 34 ms at 400 (six times for four times the paragraphs), the cost of the existing edit path (`RichTextBox.ReplaceSelection` captures a clone of the document before and after each edit, and the symbol snapshot and plain text are rebuilt), which selecting the paragraph break and pressing Delete paid before as well. Where the time goes was not profiled and no allocation trace was collected (no EventPipe or dotTrace collector is installed in this environment), so this records no bottleneck and no allocation finding. Windows and macOS were not run; the container is shared and the runs are short in-process runs.

## Pages changed after an edit

Workload: `FlowPagesChangedBenchmarks` (edit one paragraph, then `PageCount`, with a `PagesChanged` handler); the numbers and the comparison with the unchanged build are in docs/flow-document-layout.md. Run with `--filter '*FlowPagesChangedBenchmarks*' --inProcess --warmupCount 5 --iterationCount 15` on net10.0 and net11.0.

## Delete, Backspace, typing and caret direction at run boundaries and block containers

`RichTextBoxDeleteBackspaceBenchmarks` presses 16 keys per operation over 100 or 400 paragraphs (a bold run and a plain run each, 16 block containers spread over the document, no undo): `DeleteInsideRuns` and `BackspaceInsideRuns` inside run text, `DeleteAtRunBoundaries` and `BackspaceAtRunBoundaries` at the boundary of the two runs, `DeleteAcrossContainers` (two Delete presses at the end of the paragraph in front of a container) and `BackspaceAcrossContainers` (two Backspace presses at the start of the paragraph behind it), `TypeAtRunBoundaries` (Right, type, Left, type at the run boundary) and `ReadCaretDirection` (End, Home and `CaretPosition.LogicalDirection`). A fresh editor is built before each iteration. The run used `--inProcess --warmupCount 3 --iterationCount 12 --invocationCount 1 --unrollFactor 1` on `net10.0` and `net11.0`, unchanged build against changed build, in one session on a shared 4-core Linux container; the numbers are in the verification record of the task (rtb3) and in docs/missing-api-by-assembly.md when it is applied. The container cases are not comparable: the unchanged build deleted the container (Backspace) or did nothing (Delete) where the changed build moves the caret first.

Verified on Linux. Not verified on Windows or macOS.
