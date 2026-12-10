# Performance measurements of the recent batches

Timing and allocation of the workloads that the batches `bind3` (MultiBinding status and sentinels, FindAncestor through the inheritance context), `text5` (collapse of lines that keep state), `colorfmt` (packed colour-converted formats), `richtext2` (HTML tables and lists) and `winframe2` (theme mode key filter) added under `benchmarks/`, and the two changes that the measurements led to.

## Method and limits

- Machine: Intel Xeon 2.70 GHz virtual machine, 4 cores without SMT, Ubuntu 24.04, SDK 11.0.100, runtimes 10.0.15 and 11.0.0, BenchmarkDotNet 0.15.8, Release. Timing runs hold the machine exclusively, are pinned with `taskset` to cores 2 and 3, use the workstation, non-concurrent GC, and take 5 warmup and 15 measured iterations in one launch. Mean is given with the half width of the 99.9 percent interval (`Error`); a change whose interval overlaps the one of the baseline is *inconclusive*.
- BenchmarkDotNet 0.15.8 knows no `net11.0` runtime moniker, so every run is `--inProcess`, and the runtime is chosen by starting the DLL that was built for `net10.0` or `net11.0`.
- Baselines are worktrees of the parent of the feature commit with the benchmark project copied in: `04f0a35e` for `bind3` (feature `d1a67a6d`) and `16144c28` for `text5` (feature `04f0a35e`). The `colorfmt`, `richtext2` and `winframe2` workloads have no meaningful baseline (the formats and readers did not exist) and are measured on the current state only. For the two fixes below the baseline is the build of the state before the change, run in the same exclusive hold.
- Allocation traces use the runtime's own EventPipe file (`DOTNET_EnableEventPipe`, GC keyword at verbose level with the loader and JIT keywords, so allocation ticks of about 100 KB carry a stack) on `net10.0` only, and are attributed to the nearest frame of RPF or of the benchmark with a small TraceEvent tool kept outside the repository. `[EventPipeProfiler(GcVerbose)]` cannot be used: with the in-process toolchain its session never stops (the run stayed open for 25 minutes after the last iteration and left a truncated trace), and the out-of-process toolchain fails to build its generated project. Tick counts are given; fewer than 5 ticks would be unresolved. No CPU sampling profile was taken, so no sampled self or inclusive time is reported.
- `MemoryDiagnoser` gives the allocated bytes per operation in the tables; the traces only attribute them.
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

## Open: allocations and costs that the measurements found and nothing has changed yet

- `MultiBindingExpression` still allocates the child value array and a `ValuePublicationPhase` per transfer (280 B at 8 children); `ValuePublicationPhase` is 14 to 29 percent of the bytes of the multi-binding transfer and the theme switch.
- `FrameworkElement.ResolveStyleBindings` creates unsized lists (9 to 13 percent of the bytes of the brush re-resolution) and `ResourceStyleSelectionCache` stays quadratic in the depth of the chain.
- `Freezable.RaiseGraphChanged` allocates a list for each bitmap creation, and 134 KB of the 64 by 64 colour conversion were not attributed.
- HTML load and copy publish inherited properties through every text element with a new `ValuePublicationPhase` and certificate each, about 1.3 MB per table row.
- The 0-element theme switch allocates 217 KB and takes 670 to 740 µs: `ApplyNativeStyleSetter`, `PriorityBindingExpression.CreateChildExpressions`, `ResourceDictionary.GetEntriesSnapshot` and `ValuePublicationPhase` remain.
- Not measured: the baseline of FindAncestor through a brush (not applicable), CPU sampled self and inclusive time (no CPU profile was taken), dotMemory heap retention, and anything on Windows or macOS.

Verified on Linux. Not verified on Windows or macOS.
