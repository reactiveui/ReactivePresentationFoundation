# Performance pass 1: property system, routed events and layout hot paths

This page records the measurements and changes of the first optimisation pass over the three hottest generic paths of a presentation
application: dependency property reads and writes, routed event raising, and the measure and arrange passes. It also describes the
method, so that the next pass can repeat it and compare.

## Method

A console probe (`docs/performance-pass-1/Probe.Program.cs.txt` and `Probe.csproj.txt`; copy them to a folder outside the repository, rename
them to `Program.cs` and `perf1-probe.csproj`, and set `RpfRoot` to the repository root) references the built `WindowsBase`,
`PresentationCore` and `PresentationFramework` assemblies of the Release build and measures every scenario like this:

1. The scenario builds its objects (untimed `Setup`), then runs `Run(iterations)` once per measured run.
2. A warm-up runs the scenario for at least 400 ms (and three runs) so that tiered compilation with its defaults (tiered PGO on) has
   promoted the hot methods. `PROBE_WARMMS`, `PROBE_MINWARM` and `PROBE_RUNS` override the warm-up time, the minimum warm-up runs and
   the number of measured runs.
3. 15 measured runs follow (fewer for the slowest scenarios). The time per operation comes from `Stopwatch`; the allocation per operation
   from `GC.GetAllocatedBytesForCurrentThread` before and after the run, after a `GC.Collect()`. The table gives the median; the spread
   (minimum and maximum) is in the probe output.
4. Every run happens under the shared build lock (`flock -o /tmp/rpf-build.lock`), because other jobs on the machine make timings
   useless otherwise. Differences below roughly 10 percent between two runs of the same code are noise on this machine (for example the
   `a.get.*` rows, which no change of this pass touches).
5. The probe runs against a directory that holds the probe, the dependency list (`deps.json`) of the test project and the assemblies to
   compare, so the same probe binary measures the code before and after a change. The probe needs no profiler tool.

The scenarios:

| Prefix | Scenario |
| --- | --- |
| `a.get.*` | `GetValue` of a default, local, style, inherited (depth 10), coerced and bound value |
| `b.set.*` | `SetValue` of a local value without listeners, with a changed callback, with a coerce callback, on a two way binding target, on a property that affects measure (with the element dirty, and with a measure after every write) |
| `c.event.dD.classC.instI.handledH` | a bubbling routed event raised through D ancestors, with C class handlers on every ancestor (0, 1 or 5), instance handlers on every ancestor (I = 1) and a handled event (H = 1: the leaf handler sets `Handled`) |
| `d.<panel>.first`, `.leafinvalidate`, `.nodirty*` | first measure and arrange of a 10 by 10 `Grid` (auto, star and pixel tracks, `TextBlock` and `Border` children), a `StackPanel` of 1,000 `Button`s with their Aero2 templates, a `DockPanel`, a `WrapPanel`; re-layout through `UpdateLayout` after one leaf `InvalidateMeasure`; re-layout with nothing dirty |
| `d.stack1000.*.invalidateall` | `InvalidateMeasure` on all 1,000 children of a stack panel, then one `UpdateLayout` (time per child) |
| `d.listbox100k.*` | a `ListBox` (the probe takes the item count from `LB_ITEMS`) |
| `e.create1000buttons.*` | creating `Button`s with and without applying the template (time per button) |
| `f.*` | `FindResource`/`TryFindResource` through five dictionary levels, and `SetResourceReference` followed by `GetValue` |

## Results

Linux, Release, .NET 11, tiered PGO at its defaults. Time per operation and allocation per operation, before and after the pass. For the
`d.*.first` and `d.*.leafinvalidate` rows the operation is one complete pass; for `e.*` it is one button.

| Scenario | Time before | Alloc before | Time after | Alloc after |
| --- | --- | --- | --- | --- |
| a.get.default | 38.8 ns | 0.0 B | 20.3 ns | 0.0 B |
| a.get.local | 53.4 ns | 0.0 B | 53.7 ns | 0.0 B |
| a.get.style | 43.3 ns | 0.0 B | 44.0 ns | 0.0 B |
| a.get.inherited10 | 126.9 ns | 0.0 B | 137.7 ns | 0.0 B |
| a.get.coerced | 62.0 ns | 0.0 B | 65.9 ns | 0.0 B |
| a.get.bound | 55.1 ns | 0.0 B | 55.2 ns | 0.0 B |
| b.set.local | 734.5 ns | 704.0 B | 701.4 ns | 392.0 B |
| b.set.callback | 732.1 ns | 704.0 B | 678.2 ns | 392.0 B |
| b.set.coerced | 749.4 ns | 728.0 B | 694.1 ns | 416.0 B |
| b.set.bindingtarget | 2.47 us | 1.66 KB | 2.35 us | 1.05 KB |
| b.set.affectsmeasure.dirty | 747.2 ns | 704.0 B | 703.3 ns | 392.0 B |
| b.set.affectsmeasure.measured | 834.7 ns | 704.0 B | 773.0 ns | 392.0 B |
| c.event.d10.class0.inst0.handled0 | 1.48 us | 1.97 KB | 267.9 ns | 0.0 B |
| c.event.d10.class0.inst1.handled0 | 2.20 us | 2.34 KB | 608.5 ns | 0.0 B |
| c.event.d10.class0.inst1.handled1 | 2.10 us | 2.34 KB | 481.4 ns | 0.0 B |
| c.event.d10.class1.inst0.handled0 | 3.12 us | 3.67 KB | 696.6 ns | 0.0 B |
| c.event.d10.class1.inst1.handled0 | 3.18 us | 3.98 KB | 1.04 us | 0.0 B |
| c.event.d10.class1.inst1.handled1 | 2.94 us | 3.98 KB | 782.9 ns | 0.0 B |
| c.event.d10.class5.inst0.handled0 | 3.82 us | 4.84 KB | 1.25 us | 0.0 B |
| c.event.d10.class5.inst1.handled0 | 4.19 us | 5.16 KB | 1.61 us | 0.0 B |
| c.event.d10.class5.inst1.handled1 | 3.64 us | 5.16 KB | 871.7 ns | 0.0 B |
| c.event.d50.class0.inst0.handled0 | 7.16 us | 8.83 KB | 1.41 us | 0.0 B |
| c.event.d50.class0.inst1.handled0 | 10.85 us | 10.45 KB | 2.69 us | 0.6 B |
| c.event.d50.class0.inst1.handled1 | 10.28 us | 10.45 KB | 2.15 us | 0.6 B |
| c.event.d50.class1.inst0.handled0 | 13.35 us | 17.09 KB | 3.20 us | 0.0 B |
| c.event.d50.class1.inst1.handled0 | 12.90 us | 18.59 KB | 4.88 us | 0.6 B |
| c.event.d50.class1.inst1.handled1 | 14.08 us | 18.66 KB | 3.50 us | 0.6 B |
| c.event.d50.class5.inst0.handled0 | 17.17 us | 22.95 KB | 5.99 us | 0.0 B |
| c.event.d50.class5.inst1.handled0 | 19.46 us | 24.52 KB | 7.71 us | 0.6 B |
| c.event.d50.class5.inst1.handled1 | 15.51 us | 24.52 KB | 3.78 us | 0.6 B |
| d.grid10x10.first | 3.82 ms | 1.04 MB | 4.21 ms | 1.01 MB |
| d.grid10x10.leafinvalidate | 15.93 us | 5.86 KB | 17.30 us | 5.57 KB |
| d.grid10x10.nodirty.measurearrange | 36.7 ns | 0.0 B | 20.0 ns | 0.0 B |
| d.grid10x10.nodirty.updatelayout | 53.1 ns | 64.0 B | 56.5 ns | 64.0 B |
| d.grid10x10.nodirty | 78.2 ns | 68.4 B | 83.3 ns | 65.4 B |
| d.stack1000btn.first | 321.60 ms | 112.81 MB | 322.24 ms | 94.60 MB |
| d.stack1000btn.leafinvalidate | 17.26 ms | 5.48 MB | 16.47 ms | 2.49 MB |
| d.stack1000btn.nodirty.measurearrange | 53.1 ns | 0.0 B | 55.3 ns | 0.0 B |
| d.stack1000btn.nodirty.updatelayout | 120.7 ns | 64.0 B | 116.5 ns | 64.0 B |
| d.stack1000btn.nodirty | 180.42 us | 56.16 KB | 169.44 us | 25.48 KB |
| d.dock.first | 438.42 us | 104.05 KB | 485.83 us | 100.70 KB |
| d.dock.leafinvalidate | 14.33 us | 5.18 KB | 14.97 us | 5.17 KB |
| d.dock.nodirty.measurearrange | 19.5 ns | 0.0 B | 19.4 ns | 0.0 B |
| d.dock.nodirty.updatelayout | 54.1 ns | 64.0 B | 54.7 ns | 64.0 B |
| d.dock.nodirty | 76.4 ns | 64.1 B | 76.8 ns | 64.0 B |
| d.wrap.first | 6.06 ms | 2.26 MB | 6.06 ms | 2.19 MB |
| d.wrap.leafinvalidate | 20.16 us | 7.99 KB | 18.95 us | 6.08 KB |
| d.wrap.nodirty.measurearrange | 19.5 ns | 0.0 B | 19.6 ns | 0.0 B |
| d.wrap.nodirty.updatelayout | 56.8 ns | 64.0 B | 57.7 ns | 64.0 B |
| d.wrap.nodirty | 124.3 ns | 92.9 B | 117.1 ns | 73.2 B |
| d.stack1000.textblocks.invalidateall | 10.41 us | 393.5 B | 1.63 us | 393.5 B |
| d.stack1000.buttons.invalidateall | 12.47 us | 47.0 B | 1.09 us | 47.0 B |
| e.create1000buttons.applytemplate | 184.01 us | 106.94 KB | 205.41 us | 89.79 KB |
| e.create1000buttons.noTemplate | 35.21 us | 26.73 KB | 31.23 us | 21.03 KB |
| f.findresource.5levels | 1.46 us | 0.0 B | 1.49 us | 0.0 B |
| f.tryfindresource.miss | 1.73 us | 0.0 B | 1.68 us | 0.0 B |
| d.listbox100k.first | 2542.20 ms | 420.44 MB | 2798.29 ms | 344.44 MB |

`d.listbox100k.*` ran with 2,000 items (`LB_ITEMS=2000`): with 100,000 items the first layout did not finish in 30 minutes. The probe could
not find a `ScrollViewer` in the visual tree of the `ListBox` it laid out without a window, so `d.listbox100k.pagedown` does not run, and
every container is realized. That is not an effect of this pass; see "Findings that this pass did not change".

## Changes

1. **Class handler snapshots are cached** (`EventManager.GetClassHandlers`). Every raise took the registry lock, walked the base class chain
   with two dictionary lookups per level and allocated a list and an array per element on the route. The flattened snapshot of a concrete
   type and event is now cached in a lock free dictionary that a class handler registration replaces, so a registration after a raise is seen
   by the next raise.
2. **Instance handler snapshots are cached per element** (`UIElement.GetHandlerSnapshot`, new file `UIElement.HandlerSnapshots.cs`). Every
   raise copied the handler list of every element on the route. The copy is now made once and dropped by `AddHandler` and `RemoveHandler`
   of that event. The handler dictionary of an element is created when its first handler registers (`_typedHandlers` stays eager because
   tests read it).
3. **The route list is reused** (`RoutedEventRouteEntry.CaptureRoute` and `ReleaseRoute`): a cleared list per thread replaces a new list per
   raise. A nested raise inside a handler takes a new list.
4. **The cycle check of a route needs no hash set**: a visited set was created for every raise. A constant space detector
   (`CycleDetector`, Brent's method: one remembered element that moves at doubling intervals) throws the same exception for the same
   cycles. An earlier version of this change used a hash set from route length 32 on; it allocated 3.3 KB for a route of 50 elements, which
   the probe showed, and was replaced.
5. **Writing a dependency property no longer allocates two closures and two delegates** (`DependencyObject.PublishEffectiveValue` and
   `CommitEffectiveStorage`, `ReactivePropertyStore.SetValue<T, TState>`). The owner pair comparison after the store write and the
   change recording captured about ten locals each. The store now takes a state by reference and a static comparison
   (`OwnerComparison<TState>`), and the publication keeps its progress in a struct (`ChangeProgress`, `EffectiveCommit`). The behaviour,
   including what a throwing callback leaves behind, is unchanged: the progress is copied back in a `finally` block.
6. **The layout queue chooses the next element without scanning the whole queue every time** (`UIElement.LayoutState.TopMostSelector`).
   The drain looked for the highest ancestor with a scan over all queued requests, with a walk to the root for each of them, once per
   request: quadratic in the number of requests. One scan now collects the requests at the smallest depth, and later choices read that
   batch until a request is added to the queue or any visual changes its parent (a static counter of parent changes,
   `Visual.ParentChangeCount`), the only two events that can change the answer. The choice is identical to the full scan.

## Tests

`tests/RPF.Presentation.Tests/HotPathAllocationTests.cs`: reading a default and a local value allocates nothing; a write stays below 520
bytes (704 before); raising an event through ten ancestors with instance handlers, and with class handlers, allocates nothing; a handler
registered after a raise reaches the next raise (instance and class). The three allocation tests that cover changed behaviour failed on
the assemblies from before the pass (760, 2,400 and 3,760 bytes per operation) and pass now.

## Findings that this pass did not change

* A write still allocates about 390 bytes: one `ValuePublicationPhase` and one `EffectiveValueCandidate` per write. Both are large
  (about 35 and 20 fields) and a phase is compared by reference after it completed (`IsCurrent`), so pooling them is not safe; shrinking
  them means moving the rarely used fields behind one lazily created object, which touches most of the publication code.
* Applying an Aero2 button template costs about 180 microseconds and 90 KB per button, and a laid out button costs about 320
  microseconds and 99 KB in the first layout of a stack panel. A second measure of every templated button follows the first layout (the
  template application invalidates the control while it measures). The cost is in the template instantiation and its trigger set up, not in
  the layout passes: a measure and arrange of an unchanged tree costs 20 to 60 ns for the whole tree.
* `FrameworkElement` creates nine dictionaries and sets eagerly per element (`_bindings`, `_styleSetterValues` and others, see
  `FrameworkElement.cs`). About 21 KB are allocated by creating a `Button` before its template is applied; making those collections lazy
  removes a part of it but touches 110 uses.
* Resource lookups (`f.*`): `FindResource` through five levels costs 1.5 microseconds without allocation; `SetResourceReference` plus a
  read costs 5.9 microseconds and 1.3 KB. The resource change propagation code is being changed by someone else and was not touched.
* The ListBox virtualization scenario could not be measured, see above. 2,000 items took 2.5 seconds and 360 MB to lay out in the probe
  (1.3 milliseconds and 170 KB per item); whether a ListBox in a real window virtualizes was not checked.

Verified on Linux. Not verified on Windows or macOS.
