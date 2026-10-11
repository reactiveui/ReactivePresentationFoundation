# Resource change propagation

How a change of a resource dictionary reaches the elements that exist already, and what a theme switch costs.

## What reaches an element

A dictionary change (an entry set, added or removed; a merged dictionary added, replaced, moved or removed; an application, window, element, style or template dictionary assigned) does two things:

1. It advances the process-wide dictionary version and tells every `ResourceReferenceExpression` which dictionary and which keys changed. An expression whose scopes contain the dictionary and whose key is among the changed keys marks itself invalid; the others stay valid.
2. It raises the internal `ResourceDictionary.Changed` event. Each `FrameworkElement` that has refreshed its resources once (it was measured, has a style, a template or a resource reference) listens through a weak handler and refreshes itself, on its own thread. A refresh finds the implicit style (and the theme style) again, collects the setters and triggers of the styles, resolves the dynamic resource references of the element, of its styles and of its templates, and then tells its logical children.

So dynamic values follow a replaced dictionary: `DynamicResource` in styles (setters and triggers), in templates, in values set by `SetResourceReference`, implicit styles found through `DefaultStyleKey`, and a `TemplateBinding` to a property whose value comes from a replaced style. A `StaticResource` or a value read with `FindResource` keeps what it was given, as in WPF.

An element that has never refreshed has nothing to refresh: its first read or measure resolves against the current dictionaries.

## Theme switches

`Application.ThemeMode` and `Window.ThemeMode` replace the Fluent dictionary of the application or window resources (or remove it for `None`). The theme manager suppresses the per-mutation publication of the merged-dictionary edit and publishes one change when the switch is complete, so a switch walks the elements once. Before, the insert, the removal and two explicit notifications were published one by one.

A change of the dictionaries of a window names that window as its scope (`ResourceMutationEventArgs.Scope`) and the dictionary of its resources as the sender of the notification. An element that resolved completely and whose resource lookup (the chain of `InheritanceBoundary.GetNextResourceScope`, the one `TryFindResource` walks) does not pass the window is current for the new generation without a refresh, and a resource expression that read no scope of the window stays valid. A change of the application dictionaries has no scope and reaches every window.

A control that lived under a Fluent dictionary gets its template from that dictionary's implicit style. When the mode becomes `None` the template comes from the theme default style of the control instead, which a control only used once it had crossed its initialization boundary or asked for it with `UpdateDefaultStyle`. A control that was initialized while the Fluent dictionary supplied the template (so its theme style had no template to activate then) is now treated as past that boundary, so the theme default template returns when the Fluent dictionary goes away. Without this, buttons, text boxes and list items stayed without a template after `ThemeMode = None`.

The Windows seams (backdrop, dark title bar, rounded corners) are unchanged; a switch calls the backdrop and dark mode handlers once per affected window.

## Cost

Probe (a throwaway console-style test, run under the build lock): a tree of N elements under a Light application, ten switches between Light and Dark, tree measured (the machine was shared with other builds, so times are indicative; allocation is exact). `plain` is N borders; `buttons` is a tree in which every fifth child is a `Button` with its template applied (N counts those template elements too).

| N | tree | before: ms per switch | before: MB per switch | after: ms per switch | after: MB per switch |
| --- | --- | --- | --- | --- | --- |
| 10 | plain | 221 | 34.3 | 204 | 32.8 |
| 10 | buttons | 176 | 35.3 | 165 | 33.7 |
| 1000 | plain | 355 | 39.0 | 243 | 36.1 |
| 1000 | buttons | 317 | 74.0 | 261 | 60.6 |
| 2000 | plain | 279 | 43.5 | 268 | 39.5 |
| 2000 | buttons | 436 | 114.4 | 334 | 89.2 |


A switch of a tree with no element of its own (N = 10) costs about 200 ms and 34 MB. That is building the Fluent dictionary (`FluentLightDictionary` and `FluentDarkDictionary` create their entries, styles and templates in code on every `Source` load), not the walk of the tree. The part that grows with the tree is linear in the number of templated controls: from N = 10 to N = 1000 the allocation of a buttons tree rises by 27 MB after the change and by 39 MB before. Plain elements add almost nothing.

### BenchmarkDotNet comparison

`benchmarks/RPF.ThemeSwitch.Benchmarks` (`ThemeSwitchBenchmarks.Switch`: one Light/Dark switch of a measured tree of 10, 1,000 or 5,000 elements, plain or with a button for every fifth element). Linux x64, Release, in-process, 5 warmup and 15 measured iterations, both lanes held exclusively, baseline built from `main` in a second worktree and run in the same hold, pinned with `taskset -c 0-1`. Mean with error bound (99.9% interval), 5,000 elements:

| runtime | tree | baseline | change |
| --- | --- | --- | --- |
| net10.0 | plain | 147.6 ± 6.3 ms, 18.57 MB | 146.4 ± 4.8 ms, 18.47 MB |
| net10.0 | buttons | 146.4 ± 6.5 ms, 18.57 MB | 145.2 ± 2.1 ms, 18.47 MB |
| net11.0 | plain | 135.3 ± 3.1 ms, 18.55 MB | 142.8 ± 0.7 ms, 18.45 MB |
| net11.0 | buttons | 133.5 ± 2.8 ms, 18.55 MB | 150.1 ± 10.0 ms, 18.42 MB |

On net10.0 the intervals overlap: unresolved. On net11.0 the change measured slower (about 7 to 12 percent) with non-overlapping bounds; the cause was not found and the comparison is to be repeated in reversed order (the change only suppresses publication during the switch and activates the theme template of initialized controls), and a run order effect (baseline always ran first) is not excluded, so no win and no regression is claimed. Allocation per switch is 0.1 MB lower in every case (BenchmarkDotNet allocation column, not a GcVerbose trace: the trace was not collected). Timings do not depend on the tree size here (10 to 5,000 elements): the benchmark has no window or shown dispatcher, so the elements of the tree did not take part in the refresh and the switch cost is the Fluent dictionary build. The stopwatch table above, taken on an older base with a measured tree, is the only data with elements taking part.

## Not done

- WPF's `TreeWalkHelper` flags (`HasResourceReference`, `ShouldLookupImplicitStyles`, `HasStyleEverBeenFetched`, `HasTemplateGeneratedSubTree`) are not ported as such, and elements are not found by walking the tree from the changed element: each element that resolved once listens and decides by itself (scope of the change, changed keys, own dependencies), so a switch costs a call for every listening element of the thread and a refresh only for those the change reaches. A theme switch publishes the set of changed keys (`ResourceMutationEventArgs.ChangedKeys`), and an element that resolved completely, has no style, resource reference, trigger or refresh observer and whose type chain has no changed implicit style key keeps what it resolved. Other changes still reach every element that refreshed once.
- The Fluent dictionary of a mode is kept by the application (`ThemeDictionaryCache`, keyed by mode, scheme and accent colour, at most eight, dropped when the dictionary was mutated) and merged again on a switch back; the instance is the same as before, which WPF would not give (it reloads), so code that holds the old merged dictionary sees the same object.

Verified on Linux. Not verified on Windows or macOS.
