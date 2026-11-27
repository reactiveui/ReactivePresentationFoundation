# Keyboard navigation

`KeyboardNavigation` moves focus with Tab, Ctrl+Tab and the arrow keys, as WPF does. The key driver, the keyboard cues, the memory of `Once` groups and the directional search are ported from WPF's `KeyboardNavigation.cs`. The tab order engine keeps its own implementation, which orders by `TabIndex` and visual order and honours the same modes.

## Key driver

- The navigation service of each UI thread observes `InputManager.PostProcessInput`. Keys that a test raises through `InputManager.ProcessInput`, and keys from every platform host, take this one path.
- An unhandled `KeyDown` of Tab, Shift+Tab, Ctrl+Tab or an arrow key navigates from the element that received it (`OriginalSource`) and marks the event handled when focus moved. When no element received the key, it starts at the root of the input source of the event.
- Controls that handle the key themselves (`TextBox`, `ListBox`, `Slider`, `Menu`, `TabControl`, `TreeView`, `ScrollViewer`, `DataGrid`) mark it handled while it is routed, so the key reaches the post-process stage only when they did not. `ScrollViewer` moves focus to the neighbour in its viewport and scrolls otherwise.
- Ctrl selects `ControlTabNavigation` in place of `TabNavigation`. The arrow keys follow `DirectionalNavigation`.
- `WindowInputDispatcher` no longer navigates for Tab when a framework element received the key. It still navigates when nothing has focus, and for a target that is not a framework element.

## Modes

| Mode | Tab order | Arrow keys |
|---|---|---|
| `Continue` | continues into the parent | continues outside the container |
| `Once` | one stop for the group: the remembered element, else the first or last | leaves the container |
| `Cycle` | wraps inside the container | wraps to the opposite edge |
| `Contained` | stops at the edge, the root wraps | stops at the edge |
| `None` | the container and its content are skipped | the container is not entered from outside; elements inside still move among themselves and out |
| `Local` | as `Continue` | as `Continue` |

## Once memory

A group that navigates `Once` remembers the element that had focus on every focus change, however focus got there (key, mouse or code), separately for `TabNavigation` and `ControlTabNavigation`. The memory is a weak reference and is dropped when the element is no longer in the visual tree of the group. Only the nearest group of the focused element records it, as in WPF.

## Directional navigation

`UIElement.PredictFocus`, `MoveFocus` with a directional `TraversalRequest` and the arrow keys use the same search:

- The bounds of an element are its `RenderSize` transformed to the root of its visual tree, so render transforms count. The internal `DirectionalNavigationMargin` deflates them.
- A candidate is in range when it overlaps the band that the source sweeps in the direction. In range it ranks by the perpendicular distance of its near edge, otherwise by the distance between corners. Equal scores prefer the nearer corner.
- A series of vertical or horizontal moves keeps the column or row of the first source (the baseline) until focus leaves the element reached, or its layout changes. `PredictFocus` starts without baselines.
- `Cycle` wraps, `Contained` stops, `Once` leaves the container, `None` excludes its own subtree.
- The tree view mode (`PredictFocusedElement` with `treeViewNavigation`) takes only `TreeViewItem`s as stops and ranks a tree view item by the part of its bounds that is not its children.
- RPF takes the root as the topmost visual of the tree when the tree has no presentation source.

## Keyboard cues and focus visual

- Alt (and the Alt of the system key) turns `KeyboardNavigation.ShowKeyboardCues` on for the root of the visual tree of the source, so `AccessText` underlines its access keys. Alt or F10 released alone does the same before the menu enters menu mode. A `MenuBase` turns the cues on when the keyboard moves focus into it and off when focus leaves.
- Pointer input turns the cues off and hides the focus visual of the focused element (the Windows UI state does the same for the mouse). Moving focus while the mouse was the last device turns the cues off.
- `SystemParameters.KeyboardCues` follows the metrics source when it has `SystemMetric.KeyboardCues` (Windows reads `SPI_GETKEYBOARDCUES`); other platforms report false. When true, the cues are always on and the focus visual is shown whichever device was used last (`AlwaysShowFocusVisual`).
- The focus visual of an element is shown when it receives focus, or Tab, an arrow key or Alt is pressed, while the keyboard is the device used last. It is hidden when focus leaves the element or the pointer is used. The renderer still draws it; an adorner is a later batch.

## Keyboard input sinks

- When the next stop of a request is an `IKeyboardInputSink` (for example an element that hosts other input), `TabInto` is called with `First` for Tab and `Last` for Shift+Tab; a directional request passes the same direction with `Wrapped` set. When the sink takes no focus, the stop behind it is tried, and the round ends at the sink it started with.
- When no stop is left in the presentation source, and the source is an `IKeyboardInputSink` with a site, `OnNoMoreTabStops` of the site is called first, except for a directional request from inside a `Contained` or `Cycle` container. Only when it takes no focus does Tab wrap around.
- `HwndSource` moves focus into its root element (`TabInto`), reports focus in itself or a nested sink (`HasFocusWithin`), offers access keys and the accelerator to its nested sinks (`OnMnemonic`, `TranslateAccelerator`), and its site moves focus on from a nested sink element (`OnNoMoreTabStops`). There is no native message source, so the mnemonic and accelerator calls reach it only from a host.

## Not done

- Content elements as stops, and `Hyperlink` focus.
- `IAvalonAdapter` and the `fromProcessInputTabKey` rule that leaves a Tab unhandled when focus leaves the source.
- `FocusEnterMainFocusScope` and the weak `FocusChanged` event of the navigation service.
- Page navigation (`PredictFocusedElementAtViewportEdge`).
- The focus visual as an adorner.

Verified on Linux. Not verified on Windows or macOS.
