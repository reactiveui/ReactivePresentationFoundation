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
- The focus visual of an element is shown when it receives focus, or Tab, an arrow key or Alt is pressed, while the keyboard is the device used last. It is hidden when focus leaves the element or the pointer is used.
- The focus visual is an adorner (`FocusVisualAdorner`) in the adorner layer above the focused element, with the control that `FocusVisualStyle` styles; for a content element the adorner is on the layer above its host and holds one control for each rectangle that the host gives the element (a link that wraps has several). Changing `FocusVisualStyle` of the element that shows it replaces the adorner. `FrameworkContentElement.FocusVisualStyle` resolves the theme style through the system resource key, as the element does.
- RPF keeps the renderer path for exactly one case: an element with no adorner layer above it (no `AdornerDecorator` in its visual tree, such as a bare root in the Skia tests) still gets its focus visual from the renderer, as the Skia `FocusVisualRenderingTests` rely on; WPF shows nothing there. With a layer, the renderer draws nothing for the element, so the cue is drawn once. A content element without a layer shows no focus visual.

## Keyboard input sinks

- When the next stop of a request is an `IKeyboardInputSink` (for example an element that hosts other input), `TabInto` is called with `First` for Tab and `Last` for Shift+Tab; a directional request passes the same direction with `Wrapped` set. When the sink takes no focus, the stop behind it is tried, and the round ends at the sink it started with.
- When no stop is left in the presentation source, and the source is an `IKeyboardInputSink` with a site, `OnNoMoreTabStops` of the site is called first, except for a directional request from inside a `Contained` or `Cycle` container. Only when it takes no focus does Tab wrap around.
- `HwndSource` moves focus into its root element (`TabInto`), reports focus in itself or a nested sink (`HasFocusWithin`), offers access keys and the accelerator to its nested sinks (`OnMnemonic`, `TranslateAccelerator`), and its site moves focus on from a nested sink element (`OnNoMoreTabStops`). There is no native message source, so the mnemonic and accelerator calls reach it only from a host.

## Content elements

- A content element is a stop of Tab, Shift+Tab, Ctrl+Tab and the arrow keys when it is a `FrameworkContentElement` that is focusable, enabled and a tab stop (`KeyboardNavigation.IsTabStop`). `Hyperlink` is focusable by default, as in WPF; other content elements take part when `Focusable` is true.
- The stops come from the content host of the element, as in WPF's `IContentHost.HostedElements`: `TextBlock`, and the view of a `RichTextBox` (`RichTextBoxView`), which covers read-only boxes that enable their document, `FlowDocumentScrollViewer`, `FlowDocumentPageViewer`, `FlowDocumentReader` and the page columns of the viewers. The hosted elements come in document order, and the elements embedded in the content (`InlineUIContainer.Child`) take their place among them. A `RichTextBox` that does not enable its document has a disabled document, so its links are no stops. The theme style of a text box sets `KeyboardNavigation.TabNavigation` to `None`, as WPF's does, so the links of a plain `RichTextBox` are no stops either until the box sets `TabNavigation` to `Continue` or `Local`; the host of `FlowDocumentScrollViewer` sets `Continue` and the page columns are walked as `Continue`.
- The order follows the document with `TabIndex`; the host that shows the content is itself a stop first when it is focusable. A `RichTextBox` that shows a page column of a flow document is no stop of its own, and the internal text host of `FlowDocumentScrollViewer` is not either: the viewer is the stop, and its links follow.
- For the directional search a content element has the first rectangle that its host gives it, in the coordinates of the root of the visual tree. `PredictFocus` and `MoveFocus` of a content element use the same search.
- Before focus moves to a content element, `FrameworkContentElement.BringIntoView` asks the host for its rectangle and brings it into view, so a link that is scrolled out of a `RichTextBox` or a viewer is scrolled into view. The page viewers show one page at a time, so only the links of the page that is shown are stops; Tab does not turn the page.

## Hyperlink

- Enter on the focused link raises `Click` and requests navigation; Space does not. A link whose command cannot execute is disabled (`IsEnabledCore`), so it takes no focus and is no stop.
- The pointer entering a link asks the host to show its destination, as WPF does for the status bar: an internal bubbling `Hyperlink.RequestSetStatusBar` event whose arguments carry the text. Leaving the link, and a navigation that a handler took, ask to clear the text. Nothing in RPF listens to the request yet (WPF's listener is the browser host); the WPF spoofing countermeasure stays off, as in WPF by default.
- The hand cursor, the mouse over styling and the click through the pointer were done before and are unchanged.

## Leaving the presentation source and the service events

- A Tab that the input manager processed and that finds no stop first asks the site of the presentation source (`OnNoMoreTabStops`); a site that implements the internal `IAvalonAdapter` can answer that focus must not wrap, and then the key stays unhandled. No RPF site implements it; the interface exists for hosts such as a Windows Forms bridge, as in WPF.
- `KeyboardNavigation.Current` raises `FocusChanged` when focus moves to an element or leaves every element, and `FocusEnterMainFocusScope` when focus enters an element that is in the focus scope of the root of its visual tree. Both hold their handlers weakly. `Selector` and `TreeView` listen to `FocusEnterMainFocusScope` and end their active selection when focus returns to the main scope and is not within them, which the focus-within change alone does not do after focus was in another scope such as a menu. `Button` keeps listening to `Keyboard.FocusChanged` for `IsDefaulted`.

## Page navigation

- `KeyboardNavigation.PredictFocusedElementAtViewportEdge` finds the element at the edge of a viewport in a direction, preferring elements that are completely in the viewport. A `ListBox` (which handles scrolling itself, `HandlesScrolling` is true as in WPF, so its scroll viewer leaves the keys to it) whose items host does not virtualize uses it for PageDown and PageUp: focus moves to the item at the bottom or top edge of the viewport, and when focus is on that item already, the viewport scrolls a page first. Virtualizing hosts keep their index based page step.
- `ScrollViewer` itself only scrolls for PageUp and PageDown, as WPF's does.

## Three-dimensional elements

`UIElement3D` is a stop of Tab, Shift+Tab and the arrow keys. The walks run over visuals and three-dimensional visuals alike: a `Visual3D` that is not a `UIElement3D` is passed through, a `Viewport2DVisual3D` continues into its hosted visual, and `TabIndex`, `IsTabStop`, `TabNavigation` (Once, Cycle, Contained, None) and the active element of a container work as they do for two-dimensional elements. An element that is not focusable, disabled or not visible is skipped. The arrow keys use the bounds that the model of an element projects to in the viewport. `Keyboard.Focus`, `Focus()`, `IsKeyboardFocused`, `IsKeyboardFocusWithin` and the keyboard focus events work for the elements, and a `ContainerUIElement3D` can be a focus scope. As in WPF, `MoveFocus` of a `UIElement3D` does nothing and `PredictFocus` returns null; the navigation starts from the viewport control.

## Not done

- Tab does not turn the page of a page viewer to reach a link on another page (WPF does not either).
- The page step of `TreeView`, and of `ListView` and `DataGrid` with their own hosts, keeps its own logic.
- `IAvalonAdapter` has no implementer in RPF, so its path is read but not run by a test.
- The directional search uses the first rectangle of a link that wraps; the focus visual uses all of them.

Verified on Linux. Not verified on Windows or macOS.
