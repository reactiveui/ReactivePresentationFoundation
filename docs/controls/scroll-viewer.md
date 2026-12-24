# ScrollViewer

[Docs](../README.md) > [Controls](README.md) > ScrollViewer

**In one line:** A `ScrollViewer` lets the user scroll content that is larger than the space available.

## Scroll a long form

```xml
<ScrollViewer VerticalScrollBarVisibility="Auto">
    <StackPanel>
        <TextBox />
        <TextBox />
        <TextBox />
    </StackPanel>
</ScrollViewer>
```

A `ScrollViewer` holds one child. Put a panel inside it to hold several.

## Choose when scroll bars show

| Value | Result |
| --- | --- |
| `Auto` | Shows the bar only when needed. |
| `Visible` | Always shows the bar. |
| `Hidden` | No bar, but the content can still scroll. |
| `Disabled` | No scrolling in that direction. The content gets the viewer's width or height. |

The defaults are `Visible` for vertical and `Disabled` for horizontal.

To wrap text, keep horizontal scrolling `Disabled`.

## Scroll from code

```csharp
viewer.ScrollToTop();
viewer.ScrollToEnd();
viewer.ScrollToVerticalOffset(120);
viewer.PageDown();
```

An offset is how far the content has moved, in device-independent units.

![Tall content labeled Extent, with a smaller scrolling window over it labeled Viewport and the hidden distance above labeled VerticalOffset.](../images/controls/scroll-viewer-viewport-and-extent.jpg)

## Bring one element into view

```csharp
errorBox.BringIntoView();
```

## Keep a log at the bottom

The `ScrollChanged` event reports when content grows. Scroll to the end only if the user was already there.

```csharp
private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
{
    var wasAtEnd = e.VerticalOffset - e.VerticalChange >= viewer.ScrollableHeight - e.ExtentHeightChange - 1;
    if (e.ExtentHeightChange > 0 && wasAtEnd)
    {
        viewer.ScrollToEnd();
    }
}
```

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `VerticalScrollBarVisibility`, `HorizontalScrollBarVisibility` | When bars show. |
| `VerticalOffset`, `HorizontalOffset` | Current scroll position. |
| `ScrollableHeight`, `ScrollableWidth` | The largest offset. |
| `ViewportHeight`, `ViewportWidth` | Size of the visible area. |
| `ExtentHeight`, `ExtentWidth` | Size of the whole content. |
| `CanContentScroll` | Lets the content scroll itself, item by item. |
| `PanningMode` | Which way a finger can drag on a touch screen. |
| `IsDeferredScrollingEnabled` | Moves the content only when the user releases the scroll bar. |

## Observe it reactively

This example writes the offset after each scroll.

```csharp
using ReactiveUI.Primitives;

var subscription = viewer.ObserveScrollChanged()
    .Subscribe(static e => Console.WriteLine(e.VerticalOffset));
```

`ObserveVerticalOffset()` gives the offset alone. See [the reactive guide](../reactive/README.md).

## Scroll inside a control template

Many control templates contain a `ScrollViewer`. You change its settings on the control, with attached properties such as `ScrollViewer.HorizontalScrollBarVisibility`.

```xml
<ListBox ScrollViewer.HorizontalScrollBarVisibility="Disabled" />
```

## Keep long lists fast

> [!WARNING]
> **Watch out: a list inside a `ScrollViewer`.** A `ListBox` or `DataGrid` there gets unlimited height and creates every item. Do not nest them this way.

See [VirtualizingStackPanel](virtualizing-stack-panel.md).

## Go deeper

See the [`ScrollViewer` and `ScrollContentPresenter` reference rows](../reference/system-windows-controls.md).

### How it works

The viewer does not move content itself. It talks to an `IScrollInfo` object, which keeps the extent, viewport and offsets.

| `CanContentScroll` | Who scrolls |
| --- | --- |
| `false` (default) | The `ScrollContentPresenter`, in device-independent units. |
| `true` | The content or items panel, if it implements `IScrollInfo`. Otherwise the presenter. |

With `true`, a `VirtualizingStackPanel` counts items by default. Set `VirtualizingPanel.ScrollUnit` to `Pixel` to count units.

Scroll methods do not move at once. Each one joins a queue, which runs after layout. So `VerticalOffset` still has the old value right after `ScrollToEnd()`. `ScrollChanged` reports the new values.

For `Auto`, RPF measures, shows the bars that are needed, and measures again. A bar on one side can make the other one needed too.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `VerticalScrollBarVisibility` | `ScrollBarVisibility` | `Visible` |
| `HorizontalScrollBarVisibility` | `ScrollBarVisibility` | `Disabled` |
| `CanContentScroll` | `bool` | `false` |
| `IsDeferredScrollingEnabled` | `bool` | `false` |
| `PanningMode` | `PanningMode` | `None` |
| `PanningDeceleration` | `double` | `0.001` |
| `PanningRatio` | `double` | `1` |

A line step is 16 units. A mouse wheel step is the system's wheel line count times 16, usually 48. A page step is one viewport.

#### Keys

Arrow keys first try to move focus to a visible control, and then scroll. Page Up and Page Down page. Home and End go left and right. Ctrl+Home and Ctrl+End go to the top and bottom.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentOutOfRangeException` | `ScrollToVerticalOffset` or `ScrollToHorizontalOffset` gets `NaN`. |

Offsets below 0 become 0. Offsets past the end stop at the end.

A viewer that handles a wheel step marks it handled, even at the end. An outer viewer does not take over. The queue holds 32 commands and drops the oldest.

### Performance

A list in a viewer that scrolls by units creates all its items. See [virtualization](virtualization.md).

### Extend or replace it

A template needs these parts.

| Template part | Type |
| --- | --- |
| `PART_ScrollContentPresenter` | `ScrollContentPresenter` |
| `PART_VerticalScrollBar`, `PART_HorizontalScrollBar` | `ScrollBar` |

Implement `IScrollInfo` in your own panel, and set `CanContentScroll`, to scroll it your way. UI Automation gets a scroll pattern.

### Differences from WPF

- A horizontal wheel or tilt scrolls sideways.
- A `StackPanel` that scrolls itself counts in units, not items.

### Source

- `src/RPF.PresentationFramework/ScrollViewer.cs` and `ScrollViewer.Scroll.cs`
- `src/RPF.PresentationFramework/Controls/ScrollContentPresenter.cs`
- `src/RPF.PresentationFramework/StackPanel.Scroll.cs`

## See also

- [VirtualizingStackPanel](virtualizing-stack-panel.md)
- [ScrollBar](scroll-bar.md)
- [StackPanel](stack-panel.md)
