# Performance pass 2: items virtualization

This page records the part of the second optimisation pass that was handed in. Only the items virtualization correctness fix is included.
The template application, element creation and property write changes were not measured with BenchmarkDotNet on net10.0 and net11.0 before the
pass was stopped, so they are not part of this change; they are saved separately for the later optimisation pass (see the end of this page).

## Items virtualization in a shown window

Every list control was shown in a window of 400 by 300 device-independent pixels, with the Aero2 theme and 100,000 items, and scrolled by a
page, to the middle and to the end through the scroll viewer. Realized containers are the containers in the visual tree; "idle" is the count
after the dispatcher ran its work at the application idle priority. The numbers are from Linux, Release, .NET 11.

| Control and configuration | First layout | After a page | In the middle | At the end |
| --- | --- | --- | --- | --- |
| `ListBox`, standard mode, item scroll unit | 20 | 38 | 59 | 78, 19 after idle |
| `ListBox`, recycling mode | 20 | 21 | 21 | 19 |
| `ListBox`, standard mode, pixel scroll unit | 20 | 38 | 59 | 79, 20 after idle |
| `ListBox`, recycling, pixel, cache of 5 items | 24 | 29 | 29 | 24 |
| `ListBox`, cache of one page | 20 | 38 | 59 | 78, 19 after idle |
| `ListView` | 20 | 38 | 59 | 78, 19 after idle |
| `TreeView` with `IsVirtualizing` (cache of a page) | 37 | 56 | 112 | 150, 38 after idle |
| `DataGrid` | 21 | 22 | 22 | 20 |
| `ComboBox` drop-down with a `VirtualizingStackPanel` | 14 | 26 | 41 | 54, 14 after idle |

Every control virtualizes in a shown window; the counts are bounded by the viewport and the cache. The standard mode keeps the containers of
the earlier pages until a larger jump; whether the WPF clean-up of that mode keeps fewer was not compared.

* **Scrolling to the end failed (fixed).** `ScrollViewer.ScrollToEnd` sends the offset positive infinity to the scrolling panel. A
  `VirtualizingStackPanel` stored it unchanged and published it to the scroll viewer and its scroll bar, whose value rejects an infinite value:
  with a layout pass still pending the call threw `ArgumentException: The value fails dependency-property validation.`, and the panel offset
  was infinite until the next measure. `VirtualizingStackPanel.SetHorizontalOffset` and `SetVerticalOffset` now replace positive infinity by
  the last offset the extent and the viewport allow, or by the largest finite value before the first measure, as the stack panel and the scroll
  content presenter already clamp. Tests: `VirtualizationShownWindowTests.ScrollToEndReachesTheLastItem` and `AnInfiniteOffsetScrollsToTheEnd`
  fail on the unchanged code and pass now.
* **A `ComboBox` realizes every container unless its `ItemsPanel` is a `VirtualizingStackPanel`.** The default panel of a combo box is a stack
  panel in WPF too, and existing tests pin it. Left as it is.
* **A `ListBox` measured with a finite size outside a window and an application realizes every container**, because the theme template and
  with it the `ScrollViewer` is missing there: the Aero2 assembly registers its dictionary in its module initializer, and a default style lookup
  without `Application` does not load it. A virtualizing panel without a scroll owner realizes every item in WPF as well. This is theme and
  resource code that this pass did not change.
* The `DataGrid` virtualizes (rows are hosted in a `DataGridRowsPresenter`); its files were only read.

## Not included

The saved patch `perf2-unmeasured.patch` holds, unmeasured: applying a control template once per measure (a thread-bound adoption scope that
suppresses the structural invalidations of the template build, 2 measures per `Button` become 1 in a counter test; eight existing tests that
pinned the second measure were updated), lazily created binding, resource-reference and template-resource dictionaries in `FrameworkElement`
(240 bytes less per element), `Control.ReleaseUnattachedTemplateNodes` without a template walk in the common case, a `HeaderedItemsControl`
invalidation that the single measure exposed, and the benchmark `TemplateApplicationBenchmarks` (filter `*TemplateApplicationBenchmarks*` in
`benchmarks/RPF.TextLayout.Benchmarks`). Property write allocations were not started.

Verified on Linux. Not verified on Windows or macOS.
