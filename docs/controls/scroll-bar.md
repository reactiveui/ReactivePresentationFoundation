# ScrollBar

[Docs](../README.md) > [Controls](README.md) > ScrollBar

**In one line:** A `ScrollBar` is a bar with a draggable thumb that picks a number from a range.

Most of the time a [ScrollViewer](scroll-viewer.md) creates scroll bars for you. Use `ScrollBar` alone when you scroll something you draw yourself. That is rare.

## Put a bar on its own

```xml
<ScrollBar x:Name="Timeline"
           Orientation="Horizontal"
           Minimum="0"
           Maximum="500"
           SmallChange="10"
           LargeChange="100" />
```

The thumb is the part you drag. A line button is the button at each end that moves one small step.

`ViewportSize` is how much of the range is visible at once. It sets the size of the thumb.

> [!IMPORTANT]
> **Limit: set `ViewportSize` in C#.** The portable XAML compiler does not accept `ViewportSize` yet.

```csharp
Timeline.ViewportSize = 100;
```

![A horizontal scroll bar with a line button at each end. Between them is the track, with the thumb and a page area on each side of it.](../images/controls/scroll-bar-parts.jpg)

## React to scrolling

Handle `ValueChanged` to follow the position.

```csharp
Timeline.ValueChanged += (_, e) => chart.ShowFrom(e.NewValue);
```

The `Scroll` event also tells you what the user did, such as dragging the thumb or clicking a line button.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Orientation` | `Vertical` (default) or `Horizontal`. |
| `Minimum`, `Maximum`, `Value` | The range and the position. |
| `ViewportSize` | Size of the visible part. |
| `SmallChange` | Step for a line button. |
| `LargeChange` | Step for a click on the empty track. |

## Observe it reactively

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = Timeline.ObserveValue()
    .Subscribe(chart.ShowFrom);
```

`ObserveValue()` sends the current value first, then each change. Dispose the subscription when you finish. See [the reactive guide](../reactive/README.md).

## Change how it looks

> [!NOTE]
> A replacement [template](../fundamentals/templates.md) for `ScrollBar` must contain a `Track` named **`PART_Track`**.

The `Track` places the thumb, which is a [`Thumb`](thumb.md) control.

## Go deeper

See the [`ScrollBar` and `Track` reference rows](../reference/system-windows-controls-primitives.md).

### How it works

A scroll bar you create moves its own `Value`. A scroll bar inside a `ScrollViewer` template sends commands to the viewer, and the viewer's offset sets `Value`.

The `Track` sizes the thumb as `ViewportSize / (range + ViewportSize)` of its length. The range is `Maximum - Minimum`. The thumb is never shorter than half of a line button.

The default `ViewportSize` of 0 gives the shortest thumb. A `Track` with no range hides itself. A scroll bar with `Maximum` not above `Minimum` is disabled.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `Orientation` | `Orientation` | `Vertical` |
| `Minimum`, `Maximum`, `Value` | `double` | `0`, `1`, `0` |
| `SmallChange`, `LargeChange` | `double` | `0.1`, `1` |
| `ViewportSize` | `double` | `0` |

#### Events

`Scroll` carries a `ScrollEventType`.

| Action | Events |
| --- | --- |
| Drag the thumb | `ThumbTrack` for each move, then `EndScroll`. |
| Click a line button | `SmallDecrement` or `SmallIncrement`. |
| Click the track | `LargeDecrement` or `LargeIncrement`. |
| Jump to an end, from a command or the menu | `First` or `Last`. |
| "Scroll Here" | `ThumbPosition`. |

`ValueChanged` also fires whenever `Value` changes.

#### Mouse and menu

Shift+click on the track jumps to that point. During a drag, moving more than 150 units sideways snaps the value back. A right-click opens a menu with Scroll Here, ends, pages and steps.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | A negative or non-finite `ViewportSize`, or a non-finite range value. |

Values outside the range are held at the nearest bound.

### Extend or replace it

`PART_Track` is the one template part. The commands such as `LineUpCommand` and `PageDownCommand` are public. Setting your own `ContextMenu` replaces the built-in one.

`Focusable` is `false`. UI Automation gets a range value pattern.

### Differences from WPF

The built-in menu text is English only.

### Source

- `src/RPF.PresentationFramework/Controls/Primitives/ScrollBar.cs`
- `src/RPF.PresentationFramework/Controls/Primitives/ScrollBar.Commands.cs`
- `src/RPF.PresentationFramework/Track.cs`

## See also

- [ScrollViewer](scroll-viewer.md)
- [Slider](slider.md), for choosing a setting
