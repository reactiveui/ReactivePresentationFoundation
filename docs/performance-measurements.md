# Performance measurements of the recent batches

Timing and allocation of the workloads that the batches `bind3` (MultiBinding status and sentinels, FindAncestor through the inheritance context), `text5` (collapse of lines that keep state), `colorfmt` (packed colour-converted formats), `richtext2` (HTML tables and lists) and `winframe2` (theme mode key filter) added under `benchmarks/`, the audit `perfaudit` of five later workloads (glyph runs of text lines, MultiBinding children, flow figure columns, fixed page structure, package signatures), and the changes that the measurements led to; `perf3` measures the three hot spots that `perfaudit` left open.

## Method and limits

- Machine: Intel Xeon 2.70 GHz virtual machine, 4 cores without SMT, Ubuntu 24.04, SDK 11.0.100, runtimes 10.0.15 and 11.0.0, BenchmarkDotNet 0.15.8, Release. Timing runs hold the machine exclusively, are pinned with `taskset` to cores 2 and 3, use the workstation, non-concurrent GC, and take 5 warmup and 15 measured iterations in one launch. Mean is given with the half width of the 99.9 percent interval (`Error`); a change whose interval overlaps the one of the baseline is *inconclusive*.
- BenchmarkDotNet 0.15.8 knows no `net11.0` runtime moniker, so every run is `--inProcess`, and the runtime is chosen by starting the DLL that was built for `net10.0` or `net11.0`.
- Baselines are worktrees of the parent of the feature commit with the benchmark project copied in: `04f0a35e` for `bind3` (feature `d1a67a6d`) and `16144c28` for `text5` (feature `04f0a35e`). The `colorfmt`, `richtext2` and `winframe2` workloads have no meaningful baseline (the formats and readers did not exist) and are measured on the current state only. For the two fixes below the baseline is the build of the state before the change, run in the same exclusive hold.
- Allocation traces use the runtime's own EventPipe file (`DOTNET_EnableEventPipe`, GC keyword at verbose level with the loader and JIT keywords, so allocation ticks of about 100 KB carry a stack) on `net10.0` only, and are attributed to the nearest frame of RPF or of the benchmark with a small TraceEvent tool kept outside the repository. `[EventPipeProfiler(GcVerbose)]` cannot be used: with the in-process toolchain its session never stops (the run stayed open for 25 minutes after the last iteration and left a truncated trace), and the out-of-process toolchain fails to build its generated project. Tick counts are given; fewer than 5 ticks would be unresolved. No CPU sampling profile was taken, so no sampled self or inclusive time is reported.
- `MemoryDiagnoser` gives the allocated bytes per operation in the tables; the traces only attribute them.
- The `perfaudit` section takes its baselines from the parent commits named there and adds EventPipe CPU samples, which the earlier sections did not have.
- Measurement limits: one machine, one launch per case, a shared virtual machine. A first session measured the baseline before the change and showed 11 to 23 percent for MultiBinding `UpdateTarget` with a converter or a format; the repeat with the order reversed did not reproduce it (see below), so a single ordered pair is not trusted for differences of this size.

## bind3: MultiBinding transfer (`MultiBindingTransferBenchmarks`, `UpdateTarget`)

Second session (change measured before the baseline), net11.0, mean with error, allocated bytes the same on both sides unless stated:

| Scenario | Children | Baseline | Change | Result |
| --- | --- | --- | --- | --- |
| Converter | 2 / 8 / 32 | 810 ± 9 / 1572 ± 50 / 4200 ± 106 ns | 802 ± 5 / 1517 ± 3 / 4200 ± 88 ns | inconclusive; 8 children 3.5 percent faster |
| FallbackValue | 2 / 8 / 32 | 831 / 1555 / 4333 ns | 829 / 1546 / 4236 ns | inconclusive |
| Format | 2 / 8 / 32 | 933 / 1682 / 4282 ns | 903 / 1641 / 4315 ns | inconclusive (8 children 2.5 percent faster) |
| Format, no converter, object target | 2 / 8 / 32 | 1079 / 1930 / 4675 ns | 940 / 1748 / 4458 ns | 13 / 9.5 / 4.6 percent faster: nothing is transferred, as in WPF |
| Child converter returns DoNothing | 2 / 8 / 32 | 253 / 959 / 3860 ns, 184 / 664 / 2584 B | 827 / 1549 / 4190 ns, 376 / 856 / 2776 B | slower: the baseline skipped the transfer, the change keeps the child value and transfers |

On net10.0 the second session gives the same picture (Converter, FallbackValue, Format inconclusive; object target 9.5 to 12 percent faster; DoNothing slower for the same reason). The first session (baseline first) had shown Converter, Format and FallbackValue 11 to 23 percent slower on both runtimes with identical allocation; the reversed order made the difference disappear, so it was drift of the machine and not a cost of the change. Raw results: `perf1/results/bind-*`, `bind2-*`.

Allocation of the transfer (GC trace, Format with 8 children, 71,240 ticks; the Converter trace has 67,462) is the same before and after the change, 856 to 904 B per operation: per child a `List<object>` of 32 B from `MultiBindingChildExpression.TryCollectErrors` (29 percent of the sampled bytes, 18,592 ticks), a closure of about 40 B from the child source resolution (31 percent, 23,255 ticks, reported at `BindingValueObserver.ResolveXmlQuery`), `ValuePublicationPhase` (19 percent, 14,054 ticks, in `DependencyObject.SetExpressionValue`), the `object[]` of the values (9 percent) and, with a format, the formatted string. The list and the closure are avoidable and were not changed (see the open list).

## bind3: FindAncestor through a brush (`FindAncestorBrushBenchmarks`)

The baseline cannot run the workload: its setup checks that the search reaches the owner of the brush, which the baseline does not do. Current state, net11.0:

| Benchmark | Depth 1 | Depth 8 | Depth 32 |
| --- | --- | --- | --- |
| `SetBindingThroughBrush` | 2.92 ± 0.08 µs, 3.17 KB | 2.95 ± 0.06 µs, 3.17 KB | 3.22 ± 0.14 µs, 3.17 KB |
| `ReresolveWhenBrushReturns` | 7.07 ± 0.08 µs, 3.86 KB | 35.7 ± 1.4 µs, 11.1 KB | 496.7 ± 4.4 µs, 118.2 KB |

`ReresolveWhenBrushReturns` grows faster than linearly in the depth (8 to 32 elements: 14 times the time and 10.7 times the bytes). Traces (depth 32, 103,671 ticks; depth 8, 160,866 ticks): 33 percent of the bytes are `List<(WeakReference<DependencyObject>, ulong, WeakReference<object>, WeakReference<FrameworkTemplate>, ulong)>` growth in `FrameworkElement.ResourceStyleSelectionCache`'s constructor, reached from `RefreshResourcesCore` of every element of the chain; the rest is `BindingExpression`, `BindingValueObserver`, `Action` and event-handler delegates of the binding that is re-created for each `InheritanceContextChanged` that the elements raise. Not changed (see the open list).

## text5: `TextLine.Collapse` (`TextLineCollapseBenchmarks`)

Baseline `16144c28` against the state after the batch, net10.0 and net11.0 agree:

| Paragraph | Characters | Baseline | Change |
| --- | --- | --- | --- |
| Simple | 10 / 100 / 1000 | 8.1 to 8.5 ns, 32 B | 8.2 to 8.5 ns, 32 B: inconclusive on net10.0 and net11.0 |
| AlwaysCollapsible | 10 / 100 / 1000 | 8.3 ns, 32 B (returns the line unchanged) | 4.1 µs / 11.5 µs / 99 µs, 5.5 / 17.9 / 159 KB |
| TabLeader | 10 / 100 / 1000 | 8.4 ns, 32 B (returns the line unchanged) | 5.2 µs / 13.4 µs / 101 µs, 6.4 / 19.4 / 160 KB |

The 32 B of the simple path are the `params` array that the benchmark builds for every `Collapse` call. The baseline did not collapse a line that keeps state without overflowing, so the larger figures are the cost of the behaviour of the batch and not a regression. Traces (collapse of 1000 characters, 24,675 ticks; tab leader of 100, 190,570 ticks): collapsing formats the line again; 62 percent of the bytes were the `Dictionary<int, int>` that `SkiaTextLayout.GetUtf8Offsets` built for every shaped run (`Entry[int,int][]`, 15,195 ticks) and 34 percent the `int[]` of `ProviderRunShaper.TryConvert`.

### Change: UTF-8 offset map without a dictionary

`Utf8OffsetMap` replaces `GetUtf8Offsets`: no allocation for text that holds ASCII characters only (the byte offset is the character offset), one `int[]` otherwise. The old dictionary grew without a size. Before and after in the same hold, mean ± error and allocated bytes:

| Paragraph / characters | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
| --- | --- | --- | --- | --- |
| AlwaysCollapsible 10 | 3820 ± 118 ns, 5512 B | 3512 ± 51 ns, 4584 B | 4028 ± 53 ns | 3621 ± 136 ns |
| AlwaysCollapsible 100 | 11981 ± 353 ns, 17864 B | 8183 ± 85 ns, 10320 B | 11412 ± 132 ns | 8296 ± 236 ns |
| AlwaysCollapsible 1000 | 104352 ± 5428 ns, 159000 B | 79047 ± 489 ns, 85680 B | 97459 ± 1928 ns | 78935 ± 665 ns |
| TabLeader 10 | 5562 ± 172 ns, 6360 B | 4135 ± 72 ns, 5440 B | 5028 ± 36 ns | 4232 ± 147 ns |
| TabLeader 100 | 13788 ± 408 ns, 19352 B | 9033 ± 368 ns, 11424 B | 13144 ± 174 ns | 9128 ± 238 ns |
| TabLeader 1000 | 100705 ± 1650 ns, 160473 B | 80375 ± 1023 ns, 86768 B | 98751 ± 3247 ns | 79945 ± 489 ns |

Every collapse case is 8 to 35 percent faster (intervals do not overlap) and allocates 46 percent fewer bytes at 1000 characters. The allocation trace after the change contains no `Entry[int,int][]` (0 of 105,527 ticks). The simple path does not call the changed code: net10.0 is inconclusive (+0.0 to +2.7 percent) and net11.0 shows 0.4 to 0.7 ns on 8 ns (5 to 9 percent, intervals just apart), which is a difference between two builds of the benchmark assembly and not a cost of the change; it is stated because it was seen. The change is used by every shaped line (`GetShapedRuns`, `BuildClusters`), not only by collapsing.

## colorfmt: packed destinations (`ColorConvertedBitmapPackedBenchmarks`), current state

Each operation creates the converted bitmap (`Convert`) or creates it and copies the pixels (`ConvertAndCopyPixels`). Both agree within 1 to 5 percent, so the table gives `Convert`. net10.0 and net11.0 differ by less than 4 percent.

| Destination | Side | net10.0 | net11.0 | Allocated |
| --- | --- | --- | --- | --- |
| Bgr555 | 64 | 591 ± 4 µs | 620 ± 25 µs | 379 KB |
| Bgr565 | 64 | 595 ± 5 µs | 628 ± 27 µs | 379 KB |
| Bgr101010 | 64 | 601 ± 12 µs | 621 ± 25 µs | 411 KB |
| Bgr555 | 512 | 26.9 ± 0.7 ms | 27.9 ± 1.1 ms | 7.8 MB |
| Bgr565 | 512 | 27.4 ± 1.2 ms | 28.2 ± 1.4 ms | 7.8 MB |
| Bgr101010 | 512 | 27.9 ± 1.0 ms | 27.9 ± 1.1 ms | 9.8 MB |

Traces (side 64, 57,886 ticks; side 512, 7,369 ticks): at side 64 about 55 percent of the bytes are the parsing of the colour profile for every conversion (`IccCurve.IsMonotone` allocates a `float[]`, 15,350 ticks, and `IccCurve.ParseSampled` a `ushort[]`, 13,407 ticks), 12 percent are the `List<Freezable>` of `Freezable.RaiseGraphChanged` in `BitmapSource.Create` (5,803 ticks); at side 512 the bytes are the pixel arrays: `BitmapSource.Create`, `CopySnapshot`, `IccPixelConverter.Convert`, `GetStraightPixels` and `ExpandBgr565` each take one array of the size of the image (5,686 of 7,369 ticks are `byte[]`). Not changed (see the open list).

## richtext2: HTML tables and lists (`RichHtmlStructureBenchmarks`), current state

| Benchmark | Rows | net10.0 | net11.0 | Allocated |
| --- | --- | --- | --- | --- |
| `LoadTablesAndLists` | 3 | 18.0 ± 0.7 ms | 17.3 ± 0.5 ms | 4.6 MB |
| `CopyRangeIntoTable` | 3 | 9.1 ± 0.1 ms | 9.4 ± 0.6 ms | 3.76 MB |
| `CopyRangeAcrossList` | 3 | 4.3 ± 0.2 ms | 4.1 ± 0.3 ms | 1.86 MB |
| `LoadTablesAndLists` | 200 | 1396 ± 28 ms | 1356 ± 24 ms | 269 MB |
| `CopyRangeIntoTable` | 200 | 602 ± 14 ms | 597 ± 28 ms | 235 MB |
| `CopyRangeAcrossList` | 200 | 138 ± 6 ms | 135 ± 5 ms | 62 MB |

Cost per row is about 7 ms and 1.3 MB for the load and 3 ms and 1.2 MB for a copy into the table, so 200 rows are about 78 times the 3 rows. Traces (200 rows; load 47,939 ticks, copy into the table 42,689, copy across the list 35,092): the bytes are the publication of inherited properties through the text tree: `ValuePublicationPhase` and `InheritedPropagationCertificate` from `TextElement.RefreshInheritedProperty` and `RefreshChildren` (about 25 to 30 percent together), the `Entry[DependencyProperty, InheritedPropagationCertificate][]` and its dictionary, and the `ResourceStyleSelectionCache` scope list (about 6 percent). Not changed (see the open list).

## winframe2: theme mode key filter (`ThemeModeKeyFilterBenchmarks`), current state

One process per parameter combination, because a process allows one `Application` and an in-process run starts each combination on a new thread (the benchmark class and the README say so). Mean ± error, allocated bytes the same before and after on a switch for the cases not listed:

| Elements | Reference a theme key | net10.0 | net11.0 | Allocated |
| --- | --- | --- | --- | --- |
| 0 | no | 791 ± 53 µs | 704 ± 18 µs | 297 KB |
| 0 | yes | 715 ± 10 µs | 713 ± 13 µs | 297 KB |
| 1000 | no | 929 ± 19 µs | 839 ± 16 µs | 297 KB |
| 1000 | yes | 4.62 ± 0.29 ms | 4.12 ± 0.11 ms | 1.04 MB |
| 5000 | no | 1.37 ± 0.10 ms | 1.32 ± 0.04 ms | 297 KB |
| 5000 | yes | 22.0 ± 2.2 ms | 21.2 ± 1.5 ms | 4.03 MB |

Elements that read no resource cost 0.12 µs each and allocate nothing, which is what the key filter is for; an element that refers to a theme key costs 4.1 to 4.4 µs and 0.75 KB. The 0-element switch is a fixed 700 to 790 µs and 297 KB. Trace (0 elements, 23,744 ticks): `ThemeManager.CollectKeys` allocated 30 percent of the bytes (`Entry[object][]` 3,314 ticks, `int[]` 1,336, plus the `object[]` copy of `ResourceDictionary.Keys` 928), `ApplyNativeStyleSetter` 12 percent, `PriorityBindingExpression.CreateChildExpressions` and `StyleTriggerEvaluator` about 5 percent each.

### Change: one growth of the changed-key set

`ThemeManager.CollectKeys` counts the keys of the dictionaries first, grows the `HashSet<object>` once, and adds the keys through the new internal `ResourceDictionary.AddLocalKeysTo` instead of copying `Keys` into an array and growing the set step by step. Before and after, same hold:

| Case | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
| --- | --- | --- | --- | --- |
| 0 elements | 750 ± 30 µs, 297.1 KB | 727 ± 19 µs, 276.8 KB | 710 ± 5 µs, 288.6 KB | 673 ± 6 µs, 268.3 KB |
| 1000, reference | 4.41 ± 0.21 ms, 1.04 MB | 4.33 ± 0.04 ms, 1.02 MB | 4.08 ± 0.01 ms, 1.03 MB | 3.99 ± 0.01 ms, 1.01 MB |
| 5000, no reference | 1.32 ± 0.02 ms, 297.1 KB | 1.26 ± 0.01 ms, 276.8 KB | 1.32 ± 0.03 ms, 290.7 KB | 1.26 ± 0.02 ms, 270.4 KB |

The allocation falls by 20 KB (7 percent) in every case. Time is 4.3 to 5.3 percent shorter where the intervals do not overlap (net10.0 5000 elements, net11.0 all three); net10.0 with 0 and 1000 elements is inconclusive. The gain is small: the change was kept because the byte reduction is exact and the time never got worse.

## perf2: the hot spots that the traces above found

Four of the open items were changed and measured with the same method: baseline (the parent commit plus the benchmark project) and change built in separate copies, one exclusive hold per set, order base, change, change, base on net11.0 and base, change on net10.0, cores 2 and 3, 5 warmup and 15 measured iterations, in-process. "Faster" is given only where the 99.9 percent intervals do not overlap; where the two orders disagree the result is called inconclusive. Allocation is the `MemoryDiagnoser` figure per operation of the same runs, and traces are `net10.0` GC traces attributed to the nearest RPF frame. The traces of the baseline and the change sample a different number of operations, so shares and the ticks per `ValuePublicationPhase` (one per transfer, unchanged by these changes) are compared, not raw ticks.

### MultiBinding transfer: no error list and no closure per child

Two allocations per child and per transfer are gone. `MultiBindingChildExpression.TryCollectErrors` creates its `List<object>` only when a source reports errors through `INotifyDataErrorInfo`, and `RefreshNotifyErrors` publishes the empty list that already exists otherwise. `BindingValueObserver.SetXmlDocument` allocated the closure of its document handler on every call, because the compiler creates the closure at method entry for the captured parameters even when no document is observed; the closure now lives in its own method, `ObserveXmlDocument`, which only runs for an XML source. A first attempt wrote `errors ?? []` for the publication: the empty literal takes the type of `errors`, so it created a list again and the transfer kept 536 B at 8 children (only the closures were gone, 8 times 40 B). The published form tests for null and passes the shared empty list.

Converter and Format, net11.0, two orders (base then change, change then base), `UpdateTarget`:

| Scenario | Children | Baseline | Change | Result |
| --- | --- | --- | --- | --- |
| Converter | 2 | 808 ± 11 / 820 ± 15 ns, 376 B | 756 ± 1 / 768 ± 13 ns, 232 B | 6.5 / 6.3 percent faster |
| Converter | 8 | 1564 ± 2 / 1557 ± 3 ns, 856 B | 1355 ± 2 / 1402 ± 67 ns, 280 B | 13.3 / 10.0 percent faster |
| Converter | 32 | 4307 ± 157 / 4275 ± 6 ns, 2776 B | 3536 ± 4 / 3547 ± 5 ns, 472 B | 17.9 / 17.0 percent faster |
| Format | 2 | 890 ± 1 / 879 ± 4 ns, 424 B | 838 ± 1 / 837 ± 1 ns, 280 B | 5.9 / 4.7 percent faster |
| Format | 8 | 1676 ± 2 / 1605 ± 4 ns, 904 B | 1457 ± 2 / 1478 ± 3 ns, 328 B | 13.1 / 7.9 percent faster |
| Format | 32 | 4487 ± 11 / 4369 ± 50 ns, 2824 B | 3667 ± 6 / 3796 ± 81 ns, 520 B | 18.3 / 13.1 percent faster |

On net10.0 (one pair): Converter 845 ± 1 / 1590 ± 4 / 4456 ± 6 ns for 2 / 8 / 32 children became 785 ± 1 / 1383 ± 3 / 3512 ± 2 ns (7.1, 13.0 and 21.2 percent faster); Format 918 ± 1 / 1711 ± 3 / 4536 ± 3 ns became 879 ± 28 / 1471 ± 1 / 3694 ± 56 ns (4.2, 14.0 and 18.6 percent faster). The bytes are the same as on net11.0 within 0.1 KB. The first timing set, taken before the list fix, had shown the closure alone worth 4.8 to 12.9 percent at 296 / 536 / 1496 B.

Trace (Converter, 8 children): baseline 33,780 ticks, 3.60 GB sampled, of which the closure 12,624 ticks (1.35 GB), the lists 10,077 (1.07 GB), `ValuePublicationPhase` 7,563 (806 MB); change 22,130 ticks, 2.36 GB, of which `ValuePublicationPhase` 14,195 (1.51 GB) and the `object[]` of the child values 7,850 (837 MB); the closure and the list no longer appear. Ticks per `ValuePublicationPhase`: 4.47 before, 1.56 after. What remains per transfer at 8 children (280 B) is the `ValuePublicationPhase` of the publication and the `object[]` for the child values, which the converter contract needs.

Tests: `MultiBindingTransferAllocationTests` (warmed up, `GC.GetAllocatedBytesForCurrentThread`, 8 children, bound 400 B per transfer; the state with the closure fixed and the list not fixed allocated 536 B and failed an earlier bound of 640 B for a different reason, the closure) and the same class checks that the errors of an `INotifyDataErrorInfo` child still reach the target.

### FindAncestor re-resolution: sized scope array

`ResourceStyleSelectionCache` counted nothing and grew a `List` of five-field tuples element by element while it walked the resource scopes of every element that refreshes its resources. It now walks twice, counts the scopes, and fills an array of exactly that size. The re-resolution is still quadratic in the depth, because each element of the chain walks its own scope chain; the array is half of the former growth garbage. `RelativeContextSubscription` also keeps its handler for `NameScopeParentChanged` and `InheritanceContextChanged` instead of creating a delegate for each subscribe and unsubscribe. The trace showed no re-creation of bindings for each `InheritanceContextChanged` (the open item guessed that); it shows the tuple growth (`ValueTuple`5[]` 878 MB of 1.51 GB at depth 8 in the baseline trace), and that is what changed.

`ReresolveWhenBrushReturns`, net11.0, base then change and change then base:

| Depth | Baseline | Change | Result |
| --- | --- | --- | --- |
| 1 | 7.24 ± 0.02 / 7.26 ± 0.01 µs, 3.86 KB | 7.17 ± 0.20 / 7.00 ± 0.01 µs, 3.60 KB | inconclusive in one order, 3.5 percent faster in the other |
| 8 | 37.3 ± 1.6 / 36.7 ± 1.3 µs, 11.06 KB | 37.1 ± 0.1 / 35.5 ± 0.1 µs, 7.52 KB | inconclusive (the intervals overlap in three of four pairs); 32 percent less allocation |
| 32 | 531 ± 1 / 555 ± 9 µs, 118.2 KB | 578 ± 1 / 516 ± 1 µs, 53.3 KB | inconclusive: the two change runs differ from each other by 11 percent, more than any error bound; 55 percent less allocation |

net10.0, one pair: depth 8 38.1 ± 0.1 to 38.3 ± 1.3 µs, depth 32 589 ± 1 to 561 ± 27 µs (both inconclusive), allocation 11.2 to 7.66 KB and 118.4 to 53.4 KB. `SetBindingThroughBrush` allocates 3.10 KB instead of 3.17 KB and its time is inconclusive. Trace, depth 8: the tuple arrays were 8,241 ticks per 947 `ResourceStyleSelectionCache` objects (8.7) and are 8,841 per 1,917 (4.6) after the change. The change is kept for its exact byte reduction; no time gain is claimed. `ResolveStyleBindings` still creates unsized lists (9 to 13 percent of the depth 8 bytes) and was not changed.

Tests: the existing `FindAncestorInheritanceContextTests`, `RelativeSourceTests`, `StyleResourceLookupTests` pass; no new test, because the cache contract did not change and a bound on the quadratic total would measure the benchmark.

### ColorConvertedBitmap: the profile is parsed once per colour context

Each conversion cloned both profiles (`ColorContext.GetProfileBytes`) and parsed them again (`IccProfileStages.Read`, `IccMatrixProfile`). `ColorContext` now keeps its immutable profile snapshot and a lazily created parse of it, in a nested `ParsedProfile` object (the type has `operator ==`, so it cannot hold mutable fields itself). The parse is created at most once per context (`Interlocked.CompareExchange`; concurrent first users may both parse, one result wins; a failed parse is not cached), is immutable, and lives as long as the context, so the owner is the context and nothing is shared between contexts. `ColorConvertedBitmap` and `IccBitmapColorTransform` read the stages and the matrix profile through the context.

`Convert` to `Bgr565`, side 64 and 512, base then change and change then base:

| Side | Runtime | Baseline | Change | Result |
| --- | --- | --- | --- | --- |
| 64 | net11.0 | 577.2 ± 1.1 / 597.4 ± 19.1 µs, 378.7 KB | 401.0 ± 1.8 / 404.6 ± 1.4 µs, 134.5 KB | 30.5 / 32.3 percent faster, 64 percent less allocation |
| 64 | net10.0 | 596.7 ± 4.6 µs, 378.7 KB | 403.4 ± 5.4 µs, 134.5 KB | 32.4 percent faster |
| 512 | net11.0 | 26.48 ± 0.11 / 26.75 ± 0.10 ms, 7967.6 KB | 25.45 ± 0.16 / 26.00 ± 0.72 ms, 7723.5 KB | 3.9 percent faster; inconclusive in the other order |
| 512 | net10.0 | 27.15 ± 0.07 ms, 7967.7 KB | 25.21 ± 0.08 ms, 7723.5 KB | 7.1 percent faster |

The allocation saving is the same 244 KB at both sizes, so it is 64 percent of the small case and 3 percent of the large one. The time saving is 177 µs at side 64; at side 512 it is 0.5 to 1.9 ms, which includes run-to-run drift of the 26 ms conversion, so only the side 64 figure is attributed to the parse. The 134 KB that remain at side 64 were not attributed.

Tests: `ColorContextParsedProfileTests` (the stages and the matrix are parsed once per context, the snapshot is shared and equal to the copy, 200 warmed-up packed conversions stay under 24 KB each, four threads converting with one context get the same pixels). The existing packed, wide, managed and extension-flow colour classes and the ICC reference class pass (11 run, 9 skipped there as before). The allocation bound could not be run against the baseline, which does not have the API the test calls; it was set from the 250 KB the baseline parse allocated per conversion.

### 0-element theme switch: one set sized for both dictionaries

`ThemeManager.AddOrUpdateThemeResources` collected the changed keys of the old and the new dictionary into one `HashSet<object>` that grew, in two steps. It now counts the keys of both and creates the set at the larger count, which a mode with almost the same keys in both dictionaries fills without a growth.

| Case | Runtime | Baseline | Change | Result |
| --- | --- | --- | --- | --- |
| 0 elements | net11.0 | 696.6 ± 3.7 / 688.2 ± 10.9 µs, 270.3 KB | 692.6 ± 11.5 / 668.3 ± 7.4 µs, 217.2 / 218.6 KB | inconclusive (4 of 4 pairings overlap or disagree); 19 percent less allocation |
| 0 elements | net10.0 | 720 ± 9 µs, 277.5 KB | 741 ± 29 µs, 225.7 KB | inconclusive |
| 1000, reference | net11.0 | 4.48 ± 0.27 / 4.68 ± 0.10 ms, 1.01 MB | 4.48 ± 0.01 / 4.41 ± 0.10 ms, 875.7 KB | inconclusive in two pairings, 4.3 and 5.8 percent faster in two |
| 1000, reference | net10.0 | 4.61 ± 0.35 ms, 1.02 MB | 4.62 ± 0.02 ms, 882 KB | inconclusive |

Trace, 0 elements: the key sets were 20 percent of the sampled bytes in the baseline trace (628 of 3,154 ticks, `CollectKeys`) and are 9 percent after the change (1,565 of 18,081, attributed to `OnApplicationThemeChanged`, which includes the set). The change is kept for the 20 percent byte reduction; the time is not claimed. The rest of the 0-element switch is `ApplyNativeStyleSetter` (25 percent), `PriorityBindingExpression.CreateChildExpressions` (9 percent), `ResolveStyleBindings`, `ValuePublicationPhase` and `ResourceDictionary.GetEntriesSnapshot`; none of them was changed. Tests: `FluentThemeModeTests` (13) and `FluentThemeSwitchTests` (14) pass.

### Not changed

- The HTML text tree publishes inherited properties through every text element with a new `ValuePublicationPhase` and certificate each. A `ValuePublicationPhase` is created for each independent publication attempt and compared by identity (`ReferenceEquals(_activePublicationPhase, this)` and the `ValuePublication.Phase` checks), and the certificate is part of the inherited-property machinery in `WindowsBase`; reusing them needs a redesign of that publication model, not a local change in the HTML reader, so no attempt was made and nothing was measured for it.

### Measurement limits of perf2

One machine, a shared virtual machine held exclusively for timing, one launch per case. The two orders agree for the multi-binding transfer and the colour conversion; for the FindAncestor depth 32 case the run-to-run difference of the same build (516 and 578 µs) is larger than the error bounds, so that timing is not claimed. The baseline traces were taken before the first change, the first change trace before the list fix; the multi-binding trace was repeated after it. No CPU profile (dotTrace) was taken, so no sampled self and inclusive time is reported; the costs were located by the allocation traces and the timed comparison. Not measured: Windows and macOS, `net11.0` GC traces (the tool reads the `net10.0` runs), retained heap.

## perfaudit: benchmarks that were compiled and not yet run

Five workloads had benchmarks in the tree but no measured baseline: `IndexedGlyphRunBenchmarks` (feature `50ff8732c`, merged as `61ca2f120`), `FlowFigureColumnBenchmarks` and `MultiBindingAttachBenchmarks` (both in `76694f6ce`), the page structure of fixed documents (`fbeb53efd`, which had no benchmark; `FixedPageStructureBenchmarks` was added) and `RPF.PackageSignature.Benchmarks` (`0c94c1048`). The method is the one of the sections above (exclusive hold, cores 2 and 3, `nice -n -20`, workstation non-concurrent GC, 5 warmup and 15 measured iterations, in-process, mean with the 99.9 percent error, "faster" and "slower" only where the intervals do not overlap), with these additions.

- Baselines are the parent commits in scratch worktrees outside the repository, with the benchmark sources of the current tree compiled in: `0c94c1048` (the parent of the merge `61ca2f120`) for the glyph runs and `61ca2f120` for the flow figure and binding workloads (whose features are in `76694f6ce`, so the baseline there is the state just before it), `e7589cd3e` for the fixed page structure and `fbeb53efd` for the signatures. "Landed" below is `a01c8f257`, the state this audit started from; "changed" is the state with the changes of this section.
- Three sets: landed against baseline (net11.0 base then landed, net11.0 landed then base, net10.0 base then landed), landed against changed (the same three orders), and, for the glyph runs, a third set after the last change.
- CPU samples come from the EventPipe sample profiler (`Microsoft-DotNETCore-SampleProfiler`) on `net10.0` and are attributed by inclusive frame below the benchmark method. They include setup and warmup unless the iteration count says otherwise, and they count samples, not milliseconds; shares are compared, not totals.
- Allocation traces are the GC verbose traces of the method section (one tick about every 100 KB), `net10.0`, attributed to the nearest RPF frame. A trace samples a different number of operations in each run, so shares and ticks per operation are compared, not raw ticks; tick counts are given and fewer than about 5 ticks is unresolved.

### IndexedGlyphRun: `PortableTextLine.GetIndexedGlyphRuns`

The landed feature decides for each call whether the line is a simple text line (the nominal glyph check of `NominalGlyphs.Check`: a cmap lookup of every character in the face, then the typography of the face) and the baseline did not. net11.0, `GetIndexedGlyphRuns` on a line that was formatted once (mean ± error, allocation identical on both sides):

| Characters | Baseline | Landed | Changed | Allocation |
| --- | --- | --- | --- | --- |
| 10 | 96.9 ± 0.7 ns | 222.9 ± 2.1 ns (2.3 times slower) | 77.5 ± 1.8 ns | 336 B, changed 320 B |
| 100 | 336.3 ± 7.7 ns | 1,443.7 ± 59.6 ns (4.3 times slower) | 156.3 ± 1.1 ns | 512 B, changed 496 B |
| 1000 | 2,145 ± 12 ns | 13,206 ± 411 ns (6.2 times slower) | 856 ± 24 ns | 2,312 B, changed 2,296 B |

The three passes (both net11.0 orders and net10.0) agree: landed against baseline never overlaps at any length (net10.0 233 ± 5 / 1,449 ± 10 / 13,509 ± 214 ns against 102 ± 1 / 335 ± 6 / 2,086 ± 24 ns), and changed against landed never overlaps (changed 77.7 to 78.9 / 156 to 163 / 841 to 856 ns). CPU profile of the landed build (repeated call): 74 percent self in `OpenTypeFontMetrics.MapDirectCharacter` (the binary search of the cmap, about 11 ns per character) and 13.6 percent in `IsSegmentSimple`.

Changes: `PortableTextLine.IsSimpleTextLine` keeps its decision in a state byte of the line (`_simpleState`), so the paragraph, line and segment checks run once for each line; `GetIndexedGlyphRuns` sizes its list from the flow order; `NominalGlyphs.Check` records in two 64-bit words which ASCII characters the face was already asked about, so a text looks each ASCII character up once (other characters are still looked up each time). The repeated call is now 1.25, 2.1 and 2.5 times faster than the baseline at 10, 100 and 1000 characters, which is not attributed (the cached decision also skips the segment check that the baseline made on every call; the baseline was not profiled).

The first call on a fresh line pays the decision once. `FormatLineAndGetIndexedGlyphRuns` (a new benchmark: format a line, then ask for its runs) at 1000 characters, third set, mean ± error in µs, order net11.0 base then landed, net11.0 landed then base, net10.0:

| Build | net11.0 | net11.0, reversed | net10.0 |
| --- | --- | --- | --- |
| Baseline | 94.75 ± 1.08 | 95.42 ± 0.45 | 96.22 ± 2.02 |
| Landed | 109.57 ± 4.63 | 109.44 ± 2.82 | 108.31 ± 3.61 |
| Changed | 95.16 ± 0.56 | 99.46 ± 5.90 | 96.63 ± 0.95 |

The landed build costs 12 to 15 µs more than the baseline for 1000 characters (12 to 15 ns per character, the cmap lookups); the changed build is 13, 9 and 11 percent faster than the landed one in the three passes (non-overlapping) and equal to the baseline (the intervals overlap). The state with only the cached decision (before the ASCII record) measured 106.4 ± 1.0 µs, so the record is what removes the first-call cost. At 100 characters the changed build is 9.44 ± 0.45 µs against 10.40 ± 0.34 µs landed and 9.10 ± 0.07 µs baseline (faster than landed in one pass; the other two overlap); at 10 characters all three builds are within 2.56 to 2.74 µs, the changed and landed ones 4 to 7 percent above the baseline, so the first call on a short line is not solved. `FormatLine` alone (without the runs) is the same in the three builds (93 to 96 µs at 1000 characters, 72,465 B).

Allocation: the trace of the repeated call (net10.0, 100 characters, landed 40,385 ticks, changed 312,349 ticks because the faster build ran more operations) puts 99 percent in `GetIndexedGlyphRuns` itself, and the types are the same in both builds: `Char[]` (the `ToCharArray` of the text) 43.9 percent landed and 45.1 percent changed, `GlyphRun` 32.7 and 34.0, `IndexedGlyphRun[]` 10.9 and 8.1, `List<IndexedGlyphRun>` 6.2 and 6.4, `IndexedGlyphRun` 6.1 and 6.4. The nominal check allocates nothing (no ticks in `NominalGlyphs`), and the per-operation figures differ by the 16 B of the sized list only. The `Char[]` and the `GlyphRun` are part of the contract (a `GlyphRun` per run owns its characters) and were not changed. In the format-and-get trace (100 characters, 82,041 ticks baseline, 82,037 landed, 81,874 changed) `GetIndexedGlyphRuns` is 4,984, 4,990 and 4,816 ticks; the rest is shaping (`ProviderRunShaper.TryConvert` 32,644, `SkiaTextLayout.GetShapedRuns` 17,652, `LineFetcher.Fetch` 10,911 in the baseline).

Tests: `TheSimpleTextLineDecisionIsMadeOncePerLine` counts the reads of the paragraph properties over repeated calls (seen failing before the change: 8 reads against the expected 6, and passing after) and `RepeatedCharactersAreCheckedAgainstTheFace` (not failing before; it guards the ASCII record: a repeated text is accepted, a letter that the face lacks still makes the text fail at the start and at the end).

### MultiBinding: children are `BindingExpression` instances (`MultiBindingAttachBenchmarks`)

`AttachAndClear` creates the multi-binding on an element and clears it, so it measures `CreateChildren` and `ReleaseChildrenAndObservers`. net11.0 (both orders) and net10.0, base against landed:

| Children | Baseline net11.0 | Landed net11.0 | Baseline net10.0 | Landed net10.0 | Allocation |
| --- | --- | --- | --- | --- | --- |
| 2 | 3.787 ± 0.071 / 3.782 ± 0.027 µs | 3.876 ± 0.056 / 3.877 ± 0.040 µs | 4.073 ± 0.171 µs | 4.167 ± 0.150 µs | 3.98 KB, landed 4.71 KB |
| 8 | 7.897 ± 0.082 / 7.902 ± 0.020 µs | 8.737 ± 0.408 / 8.549 ± 0.258 µs | 8.401 ± 0.227 µs | 9.134 ± 0.437 µs | 12.54 KB, landed 15.48 KB |
| 32 | 24.26 ± 0.23 / 24.23 ± 0.10 µs | 26.57 ± 0.41 / 26.71 ± 0.44 µs | 26.29 ± 0.84 µs | 28.63 ± 0.64 µs | 50.4 KB, landed 62.15 KB |

The landed build is 8.2 to 10.6 percent slower at 8 children and 8.9 to 10.2 percent slower at 32 on net11.0 (non-overlapping in both orders; net10.0 is 8.7 and 8.9 percent slower at 8 and 32 children, also non-overlapping); 2 children is inconclusive (2.5 percent in one order, overlapping in the other). The cost is about 367 B per child more than the baseline: each child is now a full `BindingExpression`. Trace (landed, 8 children, 160,887 ticks, 17.1 GB sampled): `CreateChildren` 111,861 ticks (69.5 percent) of which `BindingExpression` 38,309, `BindingValueObserver` 31,881, `MultiBindingChild` 8,179, `Dictionary<(Type, string), PropertyInfo>` 6,261, `object[]` 4,918, `List<ValidationError>` 4,790, `IDisposable[]` 4,753, `Action` 4,740; `ReleaseChildrenAndObservers` 18,228; `BindingValueObserver.Initialize` 10,961. The baseline trace (131,288 ticks) has `CreateChildren` at 82,715 (63.0 percent) with `MultiBindingChildExpression` 16,332 and the same `BindingValueObserver` (31,336).

Changes: `BindingExpressionBase` creates its two validation error lists (`_attachedValidationErrors`, `_notifyValidationErrors`) on first use instead of in every expression (64 B per binding expression and per child), and `ReleaseChildrenAndObservers` releases the target subscription through a static helper instead of a closure and delegate for each release. Landed against changed, allocation: 4.71 to 4.48 KB (2 children), 15.48 to 14.87 KB (8), 62.15 to 60.04 KB (32) on net11.0, 4.91 to 4.64, 15.96 to 15.31 and 63.76 to 61.61 KB on net10.0 (about 66 B per child). Time is inconclusive: net11.0 `AttachAndClear` with 8 children 8.517 ± 0.074 to 8.473 ± 0.205 µs in one order (overlapping) and 8.815 ± 0.341 to 8.116 ± 0.055 µs in the other (7.9 percent faster), net10.0 9.219 ± 0.387 to 8.643 ± 0.093 µs (6.3 percent faster), the 2 and 32 children cases overlap everywhere except 32 children on net10.0 (28.25 ± 0.28 to 27.63 ± 0.31 µs, 2.2 percent faster). The trace of the changed build (154,352 ticks) no longer has `List<ValidationError>` among the top types and `Action` falls from 5,561 to 5,048 ticks; `BindingExpression` stays at 37,972 ticks (24.6 percent of the sampled bytes, 23.8 percent landed).

What remains is the size of the child itself: a `BindingExpression` (about 460 B), a `BindingValueObserver` with its arrays and dictionary of property infos, a `MultiBindingChild`, the `IDisposable[]` and the handler delegates. A lighter child would have to give up being a `BindingExpression`, which is the WPF contract, so no further change was attempted; a lazily created `BindingValueObserver` property dictionary was tried and gave nothing, because the dictionary is created for every observer anyway. Tests: the existing `MultiBindingChildExpression` and validation error classes (the full `RPF.Presentation.Tests` run, see below); no new test, because behavior is unchanged and the allocation bound would measure the benchmark.

### Flow figure columns (`FlowFigureColumnBenchmarks`)

`EditAndPaginate` edits a flow document with figures and paginates it again; `BuildEveryPage` builds all pages of a paginated document. net11.0 base then landed, landed then base, and net10.0 (three runs per row, `EditAndPaginate`, mean ± error, allocation):

| Paragraphs | Baseline | Landed | Allocation |
| --- | --- | --- | --- |
| 100 | 62.05 ± 1.56 / 62.47 ± 2.29 / 66.51 ± 3.41 ms | 237.2 ± 4.0 / 228.7 ± 2.6 / 231.4 ± 2.7 ms | 23.8 MB, landed 84.5 MB |
| 500 | 256.6 ± 1.7 / 297.0 ± 8.3 / 259.3 ± 2.6 ms | 1,232.7 ± 26.6 / 1,217.7 ± 25.6 / 1,242.9 ± 30.2 ms | 112.5 MB, landed 414.6 MB |

The landed build is 3.5 to 3.8 times slower at 100 paragraphs and 4.1 to 4.8 times slower at 500, non-overlapping in every pass, with 3.5 and 3.7 times the allocation. `BuildEveryPage` (100 paragraphs 3.19 ± 0.08 / 3.18 ± 0.09 / 3.30 ± 0.09 ms against 2.67 ± 0.03 / 2.64 ± 0.05 / 2.69 ± 0.05 ms; 500 paragraphs 75.4 ± 2.5 / 76.9 ± 3.1 / 76.0 ± 2.6 ms against 69.9 ± 2.3 / 67.0 ± 2.0 / 69.0 ± 3.4 ms) is 7 to 18 percent faster, but the two builds do not lay out the same pages (figure columns change the pagination), so that comparison is not like for like and only the slowdown of `EditAndPaginate` is a finding.

CPU (net10.0, only `EditAndPaginate`): 19,761 samples landed against 7,029 baseline (2.8 times); `FlowPaginationRun.BeginLayout` 8,437 against 1,669, `FlowDocument.Clone` 6,134 against 2,230, `LayoutBlocksUntil` 10,570 against 3,649. The cause is in the structure: when a figure moves (`RepeatForFigures`, `Restart`) the run starts `BeginLayout` again, up to `MaxFigurePasses` (3) times, and each pass clones the whole `FlowDocument` through `CreateDocumentHost` and lays it out from the start. Allocation trace of `EditAndPaginate` (100 paragraphs, landed, 12,521 ticks, 1.43 GB sampled): `RichChunk` 1,428, `TextCluster[]` 1,013, `Symbol[]` 403, `RichGlyph` 839, the same types as the baseline with more passes; the figure-specific allocations are small (`FlowExclusion[]` 67 ticks), and `FlowFigurePlacement.ComputeHints` runs once for each layout pass and is not a hotspot. `BuildEveryPage` (100 paragraphs, landed, 31,254 ticks) puts 14,011 ticks in `FlowDocumentPaginator.CreateColumn` (`String` 8,190, the `int[]` of `StringInfo.ParseCombiningCharacters` 4,116).

An attempt to reuse the host between passes (`_host ??= CreateDocumentHost`) removed most of the clone cost and broke nine `FlowSplitTests` that check figure positions, because the second pass needs the state of a fresh clone; it was reverted and no flow change is in this commit. Landed against changed (no flow change; a check that the other changes did not move it) is identical within the errors on both runtimes (net11.0 100 paragraphs 233.4 ± 6.3 and 231.9 ± 8.8 ms, 500 paragraphs 1,209 ± 10 and 1,220 ± 44 ms).

### Fixed documents: page structure (`FixedPageStructureBenchmarks`, new)

The benchmark builds a `FixedDocument` of 10, 50 and 200 pages of 20 `Glyphs` lines, hosts it in a `DocumentViewer`, and reads the text of every page through the viewer's command path (`ReadAllPagesThroughCommand`), back to front after an invalidation (`ReadPagesBackToFront`), and asks again for a page that was read (`ReadPageAgain`). The first two run once per iteration (invocation count 1, the container is invalidated in the iteration setup). Baseline `e7589cd3e` against landed, net11.0 base then landed, landed then base, net10.0:

| Pages | Baseline | Landed | Result |
| --- | --- | --- | --- |
| 10 | noisy | noisy | inconclusive |
| 50 | 6.52 ± 0.06 / 6.43 ± 0.09 ms (net10.0 6.53 ± 0.09) | 7.34 ± 0.06 / 7.44 ± 0.06 ms (net10.0 7.76 ± 0.13) | 12 to 19 percent slower, non-overlapping |
| 200 | 26.73 ± 0.88 / 25.95 ± 0.44 ms (net10.0 30.7 ± 1.6) | 28.98 ± 0.83 / 27.45 ± 0.45 ms (net10.0 28.6 ± 0.6) | 6 to 8 percent slower on net11.0, inconclusive on net10.0 |

Allocation of `ReadAllPagesThroughCommand`: 2,505,496 B (10 pages), 12.36 MB (50), 49.42 MB (200) in the baseline, 2,556,360 B, 12.61 MB, 50.42 MB landed (2 percent, about 5 KB per page). The slower read is not explained: steady-state CPU profiles of both builds (50 pages, 400 iterations) have the same shape. Of the samples under the benchmark method, `FixedSomTextRun.CreateAll` is 74.6 percent landed and 74.1 percent baseline, `DependencyObject.PublishEffectiveValue` 48.8 and 48.9, `Thread.PollGC` (waiting for collections) 43.1 and 42.5, `Buffer.MemmoveInternal` 15.9 and 15.8, and the totals are 3,635 and 3,210 samples. So the extra time is spread over the same frames and no function of the 50ff8732c to `a01c8f257` range is singled out; a candidate that was not proven is the `Lazy<TypographyAvailabilities>` that each font data object gained. The read of one page is dominated by loading the font: the sampled bytes of `ReadAllPagesThroughCommand` (15.97 GB landed, 15.96 GB baseline; 42,084 and 41,927 ticks, each tick of a large object weighs its size) are about 93 percent `OpenTypeFontSource.CopyBoundedBytes` (10.86 GB, 26,003 ticks), `GlyphTypeface.Initialize` (2.42 GB, 3,188) and `ReadBoundedBytes` (1.53 GB, 2,013), the same in the baseline (10.86 GB, 2.73 GB and 1.22 GB): every `Glyphs` element copies the full font file (about 750 KB) again, and each `GlyphTypeface` keeps its copy, so 500 pages of 40 lines ran out of memory in an early version of this benchmark.

`ReadPageAgain` is the exception that was changed. Landed and baseline both allocate 176 B and take 52 to 57 ns for a page that was read, because `FixedTextContainer.PageCount` and `Locate` called `GetDocuments()`, which creates a `List<FixedDocument>` and its array, for every query. Trace of the landed build (net10.0, 50 pages, 221,938 ticks): 221,603 ticks (99.8 percent) in `GetDocuments`, `FixedDocument[]` 141,200 and `List<FixedDocument>` 80,403. `PageCount` now reads the page count of a single `FixedDocument` directly or sums the references of a sequence in a loop, and `Locate` has a single-document path and a loop for a sequence. After the merge of `fixedmodel2` the test still found 32 B per query: that change added `structure.SetRunBounds(index => GetBounds(flow.Runs[index], root))` to `GetPageText`, and because the lambda captures `root` the compiler creates its closure object on every call, before the cache lookup. The read of a page that was not cached now lives in `ReadPageText`, so only that path creates the closure and a cached page allocates nothing (the test passes again). The changed build allocates 0 B and takes 14.9 to 18.3 ns, 3.5 times faster, non-overlapping in both net11.0 orders and net10.0; the trace of the changed build has 330 ticks in all, none in `FixedTextContainer` (the remaining ones are the font load of the setup: `CopyBoundedBytes` 100 ticks, 41.8 MB). `ReadAllPagesThroughCommand` and `ReadPagesBackToFront` are unchanged within the errors (the landed build alone varied between 7.3 and 8.3 ms at 50 pages across sessions).

Tests: `QueriesOfPagesThatWereReadAllocateNothing` (reflection delegates to the structure query and the page count, 50 warmup queries, then 1,000 queries must allocate 0 bytes on the thread; seen failing before the change with 176,000 B, passing after).

### Package signatures (`RPF.PackageSignature.Benchmarks`)

The commit `0c94c1048` only added the benchmark, so the comparison of `fbeb53efd` against landed shows the effect of the commits between them. 1 and 16 signed parts, net11.0 base then landed, mean ± error in µs:

| Benchmark | 1 part, baseline | 1 part, landed | 16 parts, baseline | 16 parts, landed |
| --- | --- | --- | --- | --- |
| `Sign` | 828.6 ± 23.7 | 784.7 ± 30.4 | 549.8 ± 22.2 | 519.8 ± 24.7 |
| `Countersign` | 987.2 ± 31.8 | 962.6 ± 27.3 | 505.2 ± 24.3 | 497.8 ± 12.6 |
| `Verify` | 528.7 ± 75.9 | 456.8 ± 60.2 | 600.6 ± 10.7 | 525.8 ± 20.7 |
| `OpenOnly` | 37.35 ± 0.74 | 36.62 ± 0.75 | 50.19 ± 0.51 | 49.23 ± 0.63 |

Only `Verify` with 16 parts is resolved: 12 percent faster, with the same result in the reversed order (604.6 ± 17.5 to 529.2 ± 14.2 µs) and on net10.0 (621.7 ± 14.7 to 531.4 ± 8.3 µs); everything else is inconclusive. (A 1-part `Sign` takes longer than a 16-part one in this pass; this was not investigated.) The benchmark uses its own job attributes and has no `MemoryDiagnoser`, so the bytes per operation are not in the table. GC traces (net10.0, 16 parts): `Sign` 235 ticks, 25 MB sampled (124 ticks with no RPF frame, `PackageDigitalSignatureManager.Sign` 37, `SignatureManifest.CreateReferenceUri` 11), `Countersign` 306 ticks, 32.8 MB (`SignatureXmlCodec.Serialize` 17, `SignatureCanonicalizer.Canonicalize` 16). `Verify` is 22,047 ticks and 2.35 GB: 5,815 with no RPF frame, `SignatureXmlCodec.Parse` 2,813, `SignatureCertificateStore.FindPart` 1,920, `SignaturePackageIndex.GetSignatureParts` 1,863, `SignaturePackageIndex.FindOrigin` 1,699, `PackageDigitalSignature.VerifyEntries` 1,594, `ReadEntry` 1,402 and `SignatureManifest.ParsePartUri` 1,138. Most of that is the `System.IO.Packaging` part enumeration and the XML reader below those frames, and each verification enumerates the signature parts and the origin again (`GetSignatureParts`, `FindOrigin`, `FindPart`). No change was made: sharing one enumeration between the calls needs a cache of the package contents that is invalidated by `Sign`, `Countersign` and `Remove`, which has to be designed with the manager, and the measured time (inconclusive for all but one case) gives no reason to do it in this audit. Entry point for a later pass: `SignaturePackageIndex` and `SignatureCertificateStore` in `RPF.WindowsBase`.

### Test runs of perfaudit

Release, `net11.0`, analyzers on, no suppressions; `RPF.PresentationCore` and `RPF.PresentationFramework` also build for `net10.0` without errors. `RPF.Presentation.Tests` after the merge of `origin/main` (`fixedmodel2`, `flowdocs9`): 20,192 tests, 20,054 passed, 135 skipped, 3 failed, all known failures that do not involve these changes (`StreamsAndSaveProbesDoNotTruncateUntilOpenFile` and `UnprocessedQueueDoesNotRetainClientsAndPrunesOnlyOnOwner` with both parameters); the focused `FixedPageStructureTests` class passes 9 of 9. `RPF.Media.Tests`: 4,608 tests, 4,593 passed, 15 skipped, 0 failed. Before the merge `RPF.Presentation.Tests` ran 20,160 tests with 1 known failure.

### Measurement limits of perfaudit

One machine, a shared virtual machine held exclusively for timing, one launch per case and pass. Not run: Windows and macOS, a comparison with real WPF, dotMemory (so no retained heap: the per-`Glyphs` font copy of the fixed documents is shown only by allocation and by the out-of-memory of a large early version), `net11.0` GC and CPU traces (the tools read `net10.0`), a Native AOT build. The traces include setup and warmup; the fixed-document traces are dominated by the first font load, so ticks between builds are not compared. The 6 to 19 percent slower fixed page read, the first-call cost at 10 characters and the 3.5 to 4.8 times slower figure re-pagination are measured and not fixed. The cold parse of the typography tables (`OpenTypeLayoutTypography.Read`, once for each font data) was not measured separately.

## perf3: the three hot spots that perfaudit left open

The baseline is the unchanged parent commit, a copy of the tree with only the benchmark files added (`GlyphTypefaceFileBenchmarks`, `MultiBindingAttachBenchmarks.AttachAndClearWithPath`). Method as above: exclusive hold, cores 2 and 3, `nice -n -20`, workstation non-concurrent GC, 5 warmup and 15 measured iterations, in-process, one launch; net11.0 base then change, net11.0 change then base, net10.0 base then change. Mean ± the 99.9 percent error; "faster" only where the intervals do not overlap in a pass, otherwise "inconclusive". Allocation per operation is the `MemoryDiagnoser` column; the attribution is from EventPipe `GcVerbose` traces (net10.0, 3 warmup and 10 measured iterations, baseline and change in the same session). No CPU profile was taken for these changes.

### 1. Font data shared by file (`GlyphTypefaceFileBenchmarks`, new)

Change: `OpenTypeFontDataCache` (internal; 16 files and 64 MiB of font bytes, least recently used first) keeps the parsed `OpenTypeFontData` for a font file, keyed by path and face index and valid only for the write time and length that the file had when it was read. `GlyphTypeface.Initialize` of a file URI takes the shared data, so the file is read and parsed once and not for every `Glyphs` element. A file that is replaced, deleted or changed in size is read again; a file written less than two seconds ago is neither served nor kept (a first version without this rule failed six `GlyphTypeface*SnapshotTests`, which replace a font file of the same size within one timestamp granule); data larger than the byte bound is not kept; a typeface keeps its data after eviction. Reads of a seekable stream now allocate one array of the exact size instead of growing a `MemoryStream`. Fonts from packages, resources and web addresses are unchanged (see the open list).

`CreateTypeface` is a `new GlyphTypeface(uri).GlyphCount` after one warm load; `GlyphsToGlyphRun` is a new `Glyphs` element with `FontUri`, a 16-character text and `ToGlyphRun()`. Mean ± error, allocation:

| Pass | `CreateTypeface` baseline | `CreateTypeface` change | `GlyphsToGlyphRun` baseline | `GlyphsToGlyphRun` change |
| --- | --- | --- | --- | --- |
| net11.0 base, change | 951.2 ± 15.4 µs, 2.75 MB | 2.642 ± 0.083 µs, 352 B | 1,782.7 ± 147.3 µs, 2.77 MB | 12.638 ± 0.402 µs, 9,864 B |
| net11.0 change, base | 962.3 ± 8.5 µs, 2.75 MB | 2.644 ± 0.099 µs, 352 B | 1,805.8 ± 166.9 µs, 2.76 MB | 12.670 ± 0.433 µs, 9,864 B |
| net10.0 base, change | 875.5 ± 33.7 µs, 2.75 MB | 2.690 ± 0.047 µs, 368 B | 1,798.5 ± 147.9 µs, 2.77 MB | 12.689 ± 0.241 µs, 10,024 B |

The typeface of a file that was loaded before is 360 times faster and allocates about 8,000 times less; the glyph run of a `Glyphs` element is about 140 times faster with about 290 times less allocation. The baseline holds a copy of the file for every typeface that stays alive (748 Gen2 collections per 1,000 operations in the table above).

`FixedPageStructureBenchmarks.ReadAllPagesThroughCommand` (the timed operation reads text of pages whose glyph runs exist already) does not load fonts, so its allocation is identical in both builds (4,957,152, 24,593,968 and 98,152,432 B for 10, 50 and 200 pages on net11.0). Its time at 200 pages is 61.4 ± 1.2 against 74.4 ± 1.2 ms and 64.2 ± 1.8 against 77.3 ± 6.1 ms (net11.0, both orders; faster, non-overlapping) and 71.0 ± 6.8 against 74.1 ± 1.4 ms (net10.0, inconclusive); at 50 pages net10.0 is 16.7 ± 0.6 against 18.0 ± 0.5 ms (faster) and net11.0 is inconclusive in both orders; at 10 pages every pass is inconclusive (errors of 5 to 7 ms). The cause of the 200-page difference was not established; it is not a font read in the timed operation, so it is reported as measured and not attributed.

Allocation trace (`ReadAllPagesThroughCommand`, 50 pages, whole process including the setup that builds and lays out the pages): baseline 10,110 allocation ticks, 3.29 GB sampled; `OpenTypeFontSource.CopyBoundedBytes` 5,000 ticks and 2.09 GB (63.5 percent), `ReadBoundedBytes` 1,000 ticks and 0.76 GB (23.1 percent), `Byte[]` 2.85 GB (86.7 percent of the bytes). Change: 3,743 ticks, 0.40 GB; neither frame and no `Byte[]` among the frames and types that carry more than 10 MB, the largest are the dependency property stores (`AcceptEffectiveEntry` 37.5 MB, `SetAdmittedValueCore` 27.9 MB, `Freezable..ctor` 27.8 MB). The sampled total fell by 88 percent for the same workload; the tick counts differ because the faster setup lets the harness run more iterations, so the shares and the per-operation tables are what to compare.

Tests (Media): `GlyphTypefaceSharedFontDataTests` (10: a repeated file allocates under 64 KiB for a 1 MB font; a replaced file of the same or another length and a file written just now are read again; a deleted file is not served; an evicted face stays usable; the byte budget and the entry bound apply; eight threads share one copy; an entry follows its stamp) and `OpenTypeFontSourceReadTests` (7: exact-size allocation, remaining bytes only, refusal of a stream over the budget, an understated and an overstated length, a stream that cannot seek). With the cache hit switched off `ARepeatedFontFileIsNotCopiedAgain` failed at 1,134,583 B per typeface against the bound of 65,536 B; the other tests guard behavior and pass without the cache by design. The new tests are not shown failing against the baseline source.

### 2. Flow figure columns: one clone for all figure passes (`FlowFigureColumnBenchmarks`)

Change: `FlowPaginationRun.BeginLayout` creates the clone of the `FlowDocument` and its host once (`_host ??=`) and `Restart` lays out the same clone again; it creates a new one only when the clone holds embedded UI stand-ins. The earlier attempt with `_host ??=` broke nine `FlowSplitTests` because `RichTextBox.BuildLayout` returns `_cachedLayout` first (its key leaves out the page context and the figure hints), so a second pass read the layout of the first. `CompleteIncrementalLayout` and `InvalidateRichLayout` now drop that cache (`DiscardCachedLayout`). Not done: laying out again only from the first block that a moved figure touches (see the open list).

`EditAndPaginate`, mean ± error and allocation:

| Paragraphs | Pass | Baseline | Change |
| --- | --- | --- | --- |
| 100 | net11.0 base, change | 225.3 ± 15.9 ms, 84.66 MB | 149.6 ± 3.5 ms, 50.37 MB |
| 100 | net11.0 change, base | 240.2 ± 13.0 ms, 84.66 MB | 158.1 ± 4.3 ms, 50.37 MB |
| 100 | net10.0 base, change | 236.0 ± 4.6 ms, 84.75 MB | 153.6 ± 3.8 ms, 50.39 MB |
| 500 | net11.0 base, change | 1,206.8 ± 26.2 ms, 418.73 MB | 662.9 ± 11.2 ms, 252.96 MB |
| 500 | net11.0 change, base | 1,248.2 ± 36.3 ms, 418.73 MB | 711.4 ± 15.9 ms, 252.96 MB |
| 500 | net10.0 base, change | 1,259.8 ± 24.7 ms, 419.19 MB | 709.2 ± 33.1 ms, 253.07 MB |

Faster in every pass (non-overlapping): 34 to 35 percent less time and 40 percent less allocation at 100 paragraphs, 43 to 45 percent less time and 40 percent less allocation at 500. This is still 2.4 times (100 paragraphs, against 62 ms before the figure columns) and 2.6 times (500, against 257 ms) the time of the build before the figure columns: each of up to three passes still shapes and lays out the whole document. `BuildEveryPage` is the same within the errors (100 paragraphs 2.666 ± 0.080 against 2.693 ± 0.102 ms, 500 paragraphs 72.1 ± 3.5 against 69.6 ± 1.8 ms on net11.0, base then change).

Allocation trace (`EditAndPaginate`, 100 paragraphs, net10.0): the frames of cloning the document (`TextSymbolSnapshot.AppendContent`, `TextElement.RefreshInheritedProperty`, `FrameworkContentElement.BeginInheritedValueUpdate`, `TrackContentProperty`, `TextElement.RefreshDocumentPresentation`) are 650 MB of the 2.94 GB sampled in the baseline (22.1 percent) and 368 MB of 2.65 GB in the change (13.9 percent); `AppendContent` alone is 342 MB (11.6 percent) against 237 MB (9.0 percent), because the clone is still taken once. What remains is the layout itself: `TextServices.ShapeFormatted` 494 MB (18.7 percent), `RichLayoutBuilder.AppendTextGlyphs` 400 MB (15.1 percent), `AppendSegmentRange` 290 MB (10.9 percent) and `FlowBlockLayoutBuilder.AppendLines` 257 MB (9.7 percent), all shaped again by each pass.

Tests (Presentation): `FlowFigurePassTests.FigurePassesShareOneCopyOfTheDocument` (a two-column document of 24 paragraphs whose figures are wider than a column: more than one page, more than one layout pass, and exactly one document host created; the host count is an internal `[ThreadStatic]` counter in `FlowDocumentPaginator`). All 13 `FlowSplitTests` (nine failed with the first attempt), and the figure, incremental pagination, page geometry, slice, delay and span classes, pass. The new test was not run against the baseline source, where each pass creates a host.

### 3. MultiBinding children: one slot array (`MultiBindingAttachBenchmarks`)

Change: `BindingValueObserver` held seven arrays for the path segments (owner, property, property type, owner type, notification, dependency and currency subscriptions) and a dictionary of property infos for every child. It now holds one array of a `PathSlot` struct (a shared empty array for a binding without a path) and creates the dictionary on first use. Behavior is unchanged. `AttachAndClearWithPath` (children that read `Length` of their source) was added to the benchmark, because the children without a path no longer pay for the path arrays.

| Case | Baseline | Change |
| --- | --- | --- |
| 2 children, net11.0 base, change | 3.874 ± 0.155 µs, 4.48 KB | 3.851 ± 0.095 µs, 3.95 KB |
| 8 children, net11.0 base, change | 8.205 ± 0.137 µs, 14.87 KB | 7.891 ± 0.084 µs, 12.74 KB |
| 8 children, net11.0 change, base | 8.411 ± 0.148 µs | 8.265 ± 0.360 µs |
| 8 children, net10.0 base, change | 8.709 ± 0.161 µs, 15.31 KB | 8.539 ± 0.399 µs, 13.19 KB |
| 32 children, net11.0 base, change | 26.545 ± 0.697 µs, 60.04 KB | 24.210 ± 0.543 µs, 51.54 KB |
| 32 children, net11.0 change, base | 27.147 ± 1.113 µs | 24.505 ± 0.808 µs |
| 32 children, net10.0 base, change | 28.123 ± 0.725 µs, 61.61 KB | 27.028 ± 1.092 µs, 53.11 KB |
| 8 children with a path, net11.0 base, change | 10.633 ± 0.497 µs, 16.49 KB | 10.242 ± 0.450 µs, 14.99 KB |
| 8 children with a path, net11.0 change, base | 10.708 ± 0.342 µs | 10.070 ± 0.143 µs |
| 32 children with a path, net11.0 base, change | 33.949 ± 0.296 µs, 66.54 KB | 33.438 ± 1.132 µs, 60.54 KB |

Allocation falls by 12 to 14 percent without a path (272 B for each child) and by 9 percent with one (about 190 B for each child) in every pass. Time: 32 children without a path is 9 to 10 percent faster on net11.0 in both orders (net10.0 inconclusive); 8 children is faster in the first net11.0 order only (3.8 percent) and inconclusive otherwise; 2 children and every case with a path except 8 children in the second net11.0 order (6 percent faster) are inconclusive. The attach is still 8 to 10 percent slower than before the children became `BindingExpression` instances (perfaudit), so the time of that change is not recovered, only part of its allocation.

Allocation trace (8 children, both methods, net10.0): `BindingValueObserver` 62,630 ticks in the baseline and 55,321 in the change; `Object[]` 24,326 and 14,075 ticks; `Type[]` (9,797 ticks) and `IDisposable[]` (10,434 ticks) no longer appear; the `Dictionary<(Type, string), PropertyInfo>` 12,302 and 6,336 ticks (only the path method creates it); the new `PathSlot[]` 12,556 ticks. `BindingExpression` (75,825 and 75,312 ticks), `DependencyPropertyChangedEventHandler`, `MultiBindingChild`, `Action` and `EventHandler` are unchanged: the child graph is still a `BindingExpression`, a `BindingValueObserver`, a `MultiBindingChild` and its handlers.

Test (Presentation): `MultiBindingTransferAllocationTests.AttachAndClearStaysBelowTheBound` (8 children without a path, warmed up, `GC.GetAllocatedBytesForCurrentThread`, bound 14,000 B for one attach and clear; the baseline allocates about 15,200 B and the change 13,050 B in the benchmark). The test passes with the change; it was not run against the baseline source (the bound is derived from the benchmark numbers above). The existing `MultiBindingChildExpressionType`, `MultiBindingChildParity`, `MultiBindingStatus`, `MultiBinding` and `BindingPathParameter` classes pass.

### Test runs of perf3

Release, `net11.0`, analyzers on, no suppressions; `RPF.PresentationCore` and `RPF.PresentationFramework` also build for `net10.0` with 0 errors. `RPF.Media.Tests`: 4,625 tests, 4,610 passed, 15 skipped, 0 failed. `RPF.Presentation.Tests`: 20,194 tests, 20,058 passed, 135 skipped, 1 failed (`StreamsAndSaveProbesDoNotTruncateUntilOpenFile`, a known failure that does not involve these changes).

### Measurement limits of perf3

One machine, a shared virtual machine held exclusively for timing, one launch per case and pass. The `net10.0` traces and the `FlowFigureColumn`, `FixedPageStructure` and `MultiBinding` timing passes of the first session used a `net10.0` text layout benchmark build from before the two-second rule of the font cache (no benchmark file is that young, so the code path is the same); the glyph group was measured again on rebuilt binaries (the table above). Not measured: CPU profiles of these changes, dotMemory (retained heap: the baseline's per-typeface copies are shown only by allocation and Gen2 counts), `net11.0` allocation traces (the tool reads `net10.0`), a font from an XPS or pack package, a font file that other processes replace while documents are open, and anything on Windows or macOS. A same-size replacement of a font file that keeps its write time and is older than two seconds (for example a copy that preserves times) is not detected; the cache stamp is the write time and the length.

## floater2: floater pieces formatted per column (`FlowFloaterColumnBenchmarks`, new)

`FlowFloaterColumnBenchmarks` paginates a two column document (380 wide columns, 816 by 1056 pages, 10 point text, a measurer that gives every character half the font size) in which every seventh paragraph anchors a left floater of 24 one line paragraphs, 150 wide. Most of the floaters are taller than what is left of their column, so they are cut. `EditAndPaginate` changes the text of a paragraph in the middle of the document and asks for the page count again; `BuildEveryPage` builds every page of the paginated document. Probe on the changed build (100 paragraphs, 4 pages): 7 cuts of floaters, and after the edit 50 top level blocks are laid out and 50 are taken from the earlier layout, which is one layout pass; the cuts do not change.

Change: the planner cuts a floater at the last line boundary that leaves the bottom edge of the piece in the column and records the cut (`FlowFloaterBreak`); the next layout makes one box for each piece (own width, edges, place and exclusion area) and the planner decides the cuts again on that layout, with the pieces of a floater measured as one floater (`FlowObstacle.Tall`). A pagination starts from the cuts of the pagination before it (`FlowPaginationBaseline.Hints`), takes the cuts that the resumed plan did not make again, and repeats the layout only from the first block that holds a floater with other cuts (`FlowPaginationRun.RepeatForFloaters`, at most three repeats, then the old logic).

Baseline: the unchanged source of commit `c1328bab` with only the new benchmark file added, built in its own output directory. Change: the changed source. Release, `--inProcess --warmupCount 5 --iterationCount 15`, the DLL built for `net10.0` or `net11.0`, one launch per case, baseline then change. Mean ± half width of the 99.9 percent interval; allocation from `MemoryDiagnoser`.

`FlowFloaterColumnBenchmarks.EditAndPaginate`:

| Paragraphs | Runtime | Baseline | Change | Ratio |
| --- | --- | --- | --- | --- |
| 100 | net10.0 | 181.806 ± 7.420 ms, 52.2 MB | 186.964 ± 7.540 ms, 52.24 MB | 1.03, overlapping |
| 500 | net10.0 | 864.359 ± 17.641 ms, 272.64 MB | 879.630 ± 26.736 ms, 272.84 MB | 1.02, overlapping |
| 100 | net11.0 | 176.487 ± 3.849 ms, 52.12 MB | 182.783 ± 4.934 ms, 52.16 MB | 1.04, overlapping |
| 500 | net11.0 | 859.452 ± 35.347 ms, 272.26 MB | 893.220 ± 51.567 ms, 272.45 MB | 1.04, overlapping |

Two repeats on net11.0 (baseline then change each): 100 paragraphs 185.6 ± 11.6 and 181.3 ± 6.6 ms against 185.0 ± 4.9 and 178.9 ± 7.8 ms; 500 paragraphs 910.9 ± 64.4 and 833.9 ± 6.5 ms against 837.0 ± 9.4 and 829.5 ± 10.8 ms. All the intervals overlap, so no difference in either direction is established; the change is within 1.2 times the baseline in every pass (largest ratio 1.04), and the allocation is 0.04 to 0.2 MB (0.1 percent) higher.

`FlowFloaterColumnBenchmarks.BuildEveryPage` (the pieces are built as boxes of their own): 100 paragraphs 4.686 ± 0.102 against 5.030 ± 0.138 ms on net10.0 (7 percent slower, not overlapping) and 4.860 ± 0.202 against 4.800 ± 0.186 ms on net11.0 (overlapping); 500 paragraphs 67.907 ± 1.244 against 70.093 ± 3.618 ms on net10.0 and 69.687 ± 2.071 against 71.207 ± 2.557 ms on net11.0 (both overlapping). Allocation 2.39 MB and 41.4 MB in both.

`FlowFigureColumnBenchmarks` (no floaters; checks that the figure passes did not become slower), `EditAndPaginate`: net10.0 100 paragraphs 185.784 ± 6.795 against 200.705 ± 12.554 ms, 500 paragraphs 946.418 ± 12.820 against 982.960 ± 44.953 ms; net11.0 100 paragraphs 172.906 ± 2.194 against 180.937 ± 5.925 ms, 500 paragraphs 925.810 ± 21.920 against 961.983 ± 16.242 ms. Two repeats on net11.0 (baseline then change): 100 paragraphs 183.1 ± 3.0 and 185.4 ± 2.6 ms against 173.5 ± 2.3 and 191.0 ± 15.0 ms; 500 paragraphs 932.2 ± 7.2 and 949.1 ± 20.8 ms against 997.0 ± 66.8 and 928.4 ± 17.3 ms. The first pass is 4 to 8 percent slower with overlapping or touching intervals, the repeats go both ways; the figures are not different from the baseline within the noise of this machine, which was shared with other builds. Allocation is the same (50.3 and 253.0 MB, +0.03 and +0.1 MB). `BuildEveryPage` is 3.224 ± 0.054 against 3.382 ± 0.086 ms (net10.0, 100 paragraphs) and the other cells overlap; every layout box holds three more fields (`FloaterOrdinal`, `FloaterContent`, `PieceDy`), which is the likely cause of a few percent.

Tests (Presentation, Release, net11.0, analyzers on): `FlowFloaterPieceTests` (8: piece width, explicit width, right alignment, own edges, three pieces for a floater that continues twice, no text lost or repeated, a floater that fits is not cut, an edit after cut floaters reuses blocks and gives the pagination of a fresh paginator), `FlowIncrementalPaginationTests` 16 of 16 (random edits compared with a full pagination), `FlowSplitTests` 13, `FlowFloaterTests` 11, `FlowFigurePassTests` 1. On the unchanged source four of the eight new tests fail (width of the pieces, right alignment, own edges, three pieces); the other four hold for both.

Measurement limits of floater2: one machine, a shared virtual machine that other builds used during the runs (the timing passes were not pinned to cores and did not hold the machine exclusively), one launch per case and pass, three passes at most for the repeats. No CPU samples (EventPipe `CpuSampling` or dotTrace) and no allocation trace (EventPipe `GcVerbose`) were taken for this change: the allocation figures are `MemoryDiagnoser` totals per operation. Per cut floater the layout allocates the boxes and glyph arrays of its pieces, one `double[]` with the lines of all pieces (`RichTextBox.PaginationCollector.LinkPieces`) and a `List<int>` in `FlowFloaterCuts.FindRestartBlock`; these were not attributed. Nothing was measured on Windows or macOS, and the pieces were not compared with the output of WPF.

## Open: allocations and costs that the measurements found and nothing has changed yet

- `MultiBindingExpression` still allocates the child value array and a `ValuePublicationPhase` per transfer (280 B at 8 children); `ValuePublicationPhase` is 14 to 29 percent of the bytes of the multi-binding transfer and the theme switch.
- `FrameworkElement.ResolveStyleBindings` creates unsized lists (9 to 13 percent of the bytes of the brush re-resolution) and `ResourceStyleSelectionCache` stays quadratic in the depth of the chain.
- `Freezable.RaiseGraphChanged` allocates a list for each bitmap creation, and 134 KB of the 64 by 64 colour conversion were not attributed.
- HTML load and copy publish inherited properties through every text element with a new `ValuePublicationPhase` and certificate each, about 1.3 MB per table row.
- The 0-element theme switch allocates 217 KB and takes 670 to 740 µs: `ApplyNativeStyleSetter`, `PriorityBindingExpression.CreateChildExpressions`, `ResourceDictionary.GetEntriesSnapshot` and `ValuePublicationPhase` remain.
- Flow figure columns: `EditAndPaginate` is still about 2.4 to 2.6 times slower than before the figure columns (perf3 reuses the clone and its host for the figure passes and is 34 to 45 percent faster). Each of up to three passes still shapes and lays out the whole document; the next step is to lay out again only from the first block that a moved figure touches (`FlowPaginationRun.ContinueFrom` and the checkpoints, whose `IsSameKind` check refuses layouts that have hints; the hints affect only blocks from the first changed figure on). `FlowDocumentPaginator.CreateColumn` also allocates strings and the `StringInfo.ParseCombiningCharacters` array for each column.
- Fixed documents: font files are now read once and shared (perf3). Fonts from an XPS or pack package are still copied for each typeface (`OpenTypeFontPackageCache` clones its bytes, and the cached streams are writable, so sharing parsed data by the identity of the cached array is not safe yet), as are `ReadPackageEmbeddingFlags`, resources and web fonts. The cause of the faster 200-page read in perf3 and the 6 to 19 percent slower read of perfaudit was not established.
- Glyph runs: `GetIndexedGlyphRuns` still copies the text with `ToCharArray` and creates a `GlyphRun` for each run (about 78 percent of its bytes); the cmap lookup of the nominal check (`OpenTypeFontMetrics.MapDirectCharacter`, a binary search) still costs 12 to 15 ns for each non-ASCII character and for the first look-up of each ASCII character, and the first call on a 10-character line is 4 to 7 percent above the baseline.
- MultiBinding children: a child is still a `BindingExpression` of about 460 B with a `BindingValueObserver`, a `MultiBindingChild`, handler delegates and one `Action` (perf3 removed the per-path arrays and the eager dictionary: 12 to 14 percent less allocation per attach, 272 B for each child); packing the flags of `BindingExpression` and the per-child `Action` are the next candidates, and attaching 8 or 32 children is still 8 to 10 percent slower than with the former child type.
- Package signatures: `Verify` enumerates the signature parts, the origin and the certificate part again in `GetSignatureParts`, `FindOrigin` and `FindPart` (about 25 percent of the 22,047 ticks sampled for 16 parts); a package index shared by the calls is the entry point.
- Not measured: the baseline of FindAncestor through a brush (not applicable), dotMemory heap retention, `net11.0` traces, the cold parse of the typography tables, and anything on Windows or macOS.

Verified on Linux. Not verified on Windows or macOS.

## Rights management encrypted stream, identical writes (12 December 2026)

Workload: `benchmarks/RPF.RightsManagement.Benchmarks` (`EncryptedStreamBenchmarks`) writes clear text through `RightsManagementEncryptedStream` and flushes, over an in-memory base stream and a byte-add cipher. Windows 11, Release, `net10.0` and `net11.0`, in-process toolchain, 30 iterations, baseline (`7c84a8651~1`) and change measured in the same session.

| Case | Size | net10.0 baseline | net10.0 change | net11.0 baseline | net11.0 change |
|---|---|---|---|---|---|
| Write identical content | 4 KB | 15.3 ± 2.2 us | 1.8 ± 0.1 us | 13.4 ± 1.9 us | 1.6 ± 0.1 us |
| Write identical content | 1 MB | 2275 ± 15 us | 1153 ± 10 us | 2247 ± 15 us | 1025 ± 5 us |
| Write changed content | 4 KB | 17.0 ± 0.4 us | 18.3 ± 0.4 us | 14.4 ± 0.5 us | 16.1 ± 1.2 us |
| Write changed content | 1 MB | inconclusive | inconclusive | 1951 ± 21 us | 1785 ± 30 us |

Writing text that the window already holds no longer marks the window dirty, so the flush neither encrypts nor writes. The 1 MB changed case on `net10.0` is inconclusive: three baseline runs in one session ranged from 1.9 to 4.7 ms with error bounds near 1 ms, as did the change. Limits: no EventPipe `CpuSampling` or `GcVerbose` trace was collected, so no allocation claim is made; Linux and macOS were not measured. The benchmark reaches the internal stream through a signed `InternalsVisibleTo` entry for `RPF.RightsManagement.Benchmarks`.

## Centered floater wrapping (20 December 2026)

The owner-approved centered-floater behavior uses the left and right text strips
on the same row when both are at least one line height wide, otherwise neither.
`FlowFloaterColumnBenchmarks.BuildEveryPage` now covers left and centered floaters
at 100 and 500 paragraphs. Windows x64 Release, BenchmarkDotNet in-process,
3 warmups and 10 measured iterations, changed implementation only (mean +/-
99.9% error): centered 100/500 paragraphs were 6.142 +/- 0.7334 ms and
27.633 +/- 1.9454 ms on .NET 10, and 5.565 +/- 0.4078 ms and
25.633 +/- 1.5593 ms on .NET 11. The machine was also compiling tests;
these results do not establish a performance improvement or regression.
An unchanged baseline comparison and separate CPU/allocation trace attribution
remain outstanding; no allocation or zero-allocation claim is made.
Raw benchmark output is outside the repository under `C:/Projects/floater-perf`
and `C:/Projects/floater-perf10`. Linux and macOS execution and native WPF
comparison have not been performed for this change.

Windows Release Floater and split-piece suites pass 21/21 on both runtimes.
A broader net11.0 Flow* run was interrupted after 186 passed and zero failures
when a randomized BlockContainers incremental-pagination case stopped advancing;
that partial run is not counted as completed verification. MTP inspected the
focused coverage report: six lines of RichTextBox.Layout.Wrap.cs were missed,
including the next-fragment failure path; full branch coverage is not claimed.
