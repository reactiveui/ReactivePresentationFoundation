# Scroll viewers, scroll bars, tracks and thumbs

`ScrollViewer`, `ScrollContentPresenter`, `ScrollBar`, `Track`, `Thumb` and `RepeatButton` follow the control code of WPF 11
(`ScrollViewer.cs`, `ScrollContentPresenter.cs`, `ScrollBar.cs`, `Track.cs`, `Thumb.cs`, `RepeatButton.cs`). Their look comes from the
Aero2 theme dictionary (see [theme styles](theme-styles.md)).

## Scroll viewer

- The viewer has WPF's default template as the default value of its `Template` property: a grid with a corner rectangle, the
  `PART_ScrollContentPresenter`, `PART_VerticalScrollBar` and `PART_HorizontalScrollBar`. The scroll bars are bound to the offsets,
  scrollable lengths, viewports and computed visibilities of the viewer, and they send their scroll commands to it. The viewer no longer
  draws scroll bars of its own.
- The scroll content presenter of the template is the scrolling component (`ScrollInfo`) of the viewer. With `CanContentScroll` set, the
  content scrolls itself when it implements `IScrollInfo`, as does the panel that hosts the items of an `ItemsPresenter` that is the
  content or the `ItemsPresenter` part of the viewer's templated parent.
- Measure follows WPF: the template is measured with the scroll bars the visibility settings ask for, again when an automatic scroll bar
  has to appear, and once more when the scroll bar that appeared makes the other axis overflow. A scroll bar never disappears within one
  measure.
- `LineUp`, `PageDown`, `ScrollToVerticalOffset`, `ScrollToEnd` and the other scroll methods queue a command, as in WPF. The command runs
  on the scrolling component after the next layout; when no command is left, the viewer takes the offsets, the extent and the viewport
  from the scrolling component, publishes them and raises `ScrollChanged`. `VerticalOffset` and the other metrics therefore change after
  layout, for example after `UpdateLayout()`.
- `UpdateLayout` runs the layout that `LayoutUpdated` handlers request in the same call, as WPF's layout manager does.
- A measure that changes a property of a descendant and measures the descendant again (as `RibbonTwoLineText` spreads its text over its
  lines) stays valid, as in WPF, where a measuring element ignores invalidations. Before, every ancestor that was measuring was measured
  again, so such an element never settled: every `UpdateLayout` on its thread measured it until the drain limit of 153 layout calls
  and returned unfinished. An ancestor is still measured again when the descendant is left invalid, and for a change of the visual
  children, as RPF's item hosts expect.
- Deferred scrolling (`IsDeferredScrollingEnabled`) moves the `VerticalOffsetProperty` value, which the thumb follows, while the content
  and `ContentVerticalOffset` stay until the drag ends.
- Keyboard: the arrows scroll a line (the left and right arrows are swapped from right to left), page up and down a page, home and end to
  the left or right end, with Control to the top or bottom. An arrow key pressed in the content first moves the focus to the element in its
  direction when that element is in the viewport.
- The mouse wheel scrolls 48 pixels a notch through the scrolling component and is always handled. RPF additionally scrolls sideways for a
  horizontal wheel event (`MouseWheelEventArgs.IsHorizontal`), which WPF does not handle.
- `RequestBringIntoView` from a descendant queues a make-visible command: the scrolling component scrolls the rectangle into view with the
  least movement, and the viewer asks its own ancestors to show the visible part.
- The viewer binds its scroll bar visibilities, `CanContentScroll`, `IsDeferredScrollingEnabled` and `PanningMode` to its templated
  parent unless it has values of its own. `PanningMode` turns on `IsManipulationEnabled` as in WPF.

## Scroll bar, track, thumb and repeat button

- `ScrollBar` is vertical by default. On its own it answers the line, page and edge commands of its orientation; in the template of a
  scroll viewer those commands go to the viewer. Thumb drags move the value by `Track.ValueFromDistance`, deferred while the viewer defers
  scrolling, and a drag more than 150 pixels across the scroll bar returns the value to where it started. The scroll bar is disabled while
  its maximum is not above its minimum. While its context menu opens, a scroll bar without one of its own gets WPF's default menu.
- `Track` lays out its parts as WPF does: the thumb shows the share of `ViewportSize` in the extent and is never shorter than half a scroll
  bar button; a track with nothing to scroll hides itself. Without a viewport size (NaN) it lays out like a slider track. In a template it
  binds its range to its templated range control.
- The Aero2 template enables the track only while the mouse is over the scroll bar (`IsEnabled="{TemplateBinding IsMouseOver}"`), as
  in WPF. Pointer motion is therefore raised from the deepest enabled element under the pointer, which becomes `Mouse.DirectlyOver`,
  so every ancestor of it, the scroll bar included, reports `IsMouseOver`; a captured pointer stays on the captured element. A native
  wheel turn goes to the same element, so it skips the disabled track and bubbles to the viewer.
- `Thumb` and `RepeatButton` take their theme styles by their own types. The repeat delay and interval come from
  `SystemParameters.KeyboardDelay` and `KeyboardSpeed` as in WPF (500 and 33 milliseconds by default).

## Deviations from WPF

- `Thumb.DragDelta` reports the movement since the previous delta, measured in root coordinates, as RPF's thumb always did; WPF reports
  the position relative to the press point inside the thumb. The two agree while the thumb follows the pointer, as in a track.
- Touch panning (the manipulation handlers of `ScrollViewer`) is not ported; the panning properties are stored only.
- The scroll content presenter has no adorner layer of its own; `AdornerLayer` returns the layer of the enclosing adorner decorator.
- `ScrollViewer` raises no automation property events from its layout updates.
- A `RequestBringIntoView` from a content element (not a visual) is not handled.

Verified on Linux. Not verified on Windows or macOS.
