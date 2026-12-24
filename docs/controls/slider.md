# Slider

[Docs](../README.md) > [Controls](README.md) > Slider

**In one line:** A `Slider` lets the user pick a number, such as a volume, by dragging a handle.

Use it for volume, zoom or brightness.

![A horizontal slider with labels for the track, thumb, minimum, maximum, value and tick marks.](../images/controls/slider-parts.jpg)

## Show a slider

```xml
<Slider x:Name="Volume" Minimum="0" Maximum="100" Value="40" />
```

```csharp
double volume = Volume.Value;
```

> [!WARNING]
> **Watch out: the default range is small.** A slider with no settings runs from 0 to 10.

## Show the value beside it

Here the text follows the slider.

```xml
<StackPanel>
    <Slider x:Name="Zoom" Minimum="50" Maximum="200" Value="100" />
    <TextBlock Text="{Binding Value, ElementName=Zoom, StringFormat=N0}" />
</StackPanel>
```

`StringFormat=N0` shows the number with no decimal places.

## Snap to whole steps

A tick is a mark along the slider.

> [!IMPORTANT]
> **Limit: set tick and tooltip properties in C#.** The portable XAML compiler does not accept these properties yet.

```xml
<Slider x:Name="Rating" Minimum="0" Maximum="10" />
```

```csharp
using System.Windows.Controls.Primitives;

Rating.TickFrequency = 1;
Rating.TickPlacement = TickPlacement.BottomRight;
Rating.IsSnapToTickEnabled = true;
```

## Jump to where the user clicks

A click on the line moves the handle by `LargeChange`. Set `IsMoveToPointEnabled` to jump to the click instead.

```xml
<Slider IsMoveToPointEnabled="True" />
```

Arrow keys move by `SmallChange`. Page Up and Page Down move by `LargeChange`.

## Show the value while dragging

A tooltip is a small box that appears beside the handle.

```csharp
using System.Windows.Controls.Primitives;

Rating.AutoToolTipPlacement = AutoToolTipPlacement.TopLeft;
Rating.AutoToolTipPrecision = 1;   // one decimal place
```

## Stand it upright or reverse it

```xml
<Slider Orientation="Vertical" Height="150" IsDirectionReversed="True" />
```

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Value` | The chosen number. Binds two ways by default. |
| `Minimum`, `Maximum` | The range. |
| `ValueChanged` | Raised when the value changes. |
| `SmallChange`, `LargeChange` | The step sizes. |
| `Ticks`, `TickFrequency` | Where the ticks go. `Ticks` lists exact places. |
| `IsSelectionRangeEnabled`, `SelectionStart`, `SelectionEnd` | Highlight part of the line. |

## Observe the value reactively

This example shows the volume in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IDisposable level = Volume.ObserveValue()
    .Subscribe(value => Title = $"Volume {value:0}");
Closed += (_, _) => level.Dispose();
```

`ObserveValueChanged()`, `ObserveMinimum()`, `ObserveMaximum()` and `ObserveOrientation()` work the same way.

## Restyle the slider

> [!NOTE]
> A custom slider template needs a `Track` named **`PART_Track`**, so that dragging works.

See [templates](../fundamentals/templates.md).

## Go deeper

`Slider` derives from `RangeBase`. See the [reference row](../reference/system-windows-controls.md).

### How it works

`OnApplyTemplate` finds the parts. The `Track` then binds its two repeat buttons to `Delay` and `Interval`. It also reads `Minimum`, `Maximum` and `Value` from the slider.

A drag runs in this order:

1. The thumb raises `DragStarted`. The slider shows the automatic tooltip if you asked for one.
2. Each `DragDelta` becomes a change of value through `Track.ValueFromDistance`.
3. The slider snaps the value to a tick, then limits it to the range.
4. It writes `Value` with `SetCurrentValue`, so your binding stays.
5. `DragCompleted` closes the tooltip and restores the thumb's own tooltip.

A click beside the thumb runs `DecreaseLarge` or `IncreaseLarge`. With `IsMoveToPointEnabled`, the slider handles the preview mouse press and jumps there instead. That press does not start a drag.

A change of `Value` raises `ValueChanged` and resizes the range elements.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `Minimum`, `Maximum` | `double` | 0, 10 | The range. |
| `Value` | `double` | 0 | Limited to the range. |
| `SmallChange`, `LargeChange` | `double` | 0.1, 1 | Keyboard and page steps. |
| `Orientation` | `Orientation` | `Horizontal` | Axis of the slider. |
| `IsDirectionReversed` | `bool` | `false` | Swaps the low and high ends. |
| `IsMoveToPointEnabled` | `bool` | `false` | A click jumps to the point. |
| `IsSnapToTickEnabled` | `bool` | `false` | Snaps user changes to ticks. |
| `TickFrequency` | `double` | 1 | Gap between ticks. |
| `Ticks` | `DoubleCollection` | empty | Exact tick places. Used instead of `TickFrequency`. |
| `TickPlacement` | `TickPlacement` | `None` | Which side shows ticks. |
| `AutoToolTipPlacement` | `AutoToolTipPlacement` | `None` | Where the drag tooltip sits. |
| `AutoToolTipPrecision` | `int` | 0 | Decimal places in the tooltip. |
| `Delay`, `Interval` | `int` | From keyboard settings | Repeat timing of the page buttons. |
| `IsSelectionRangeEnabled` | `bool` | `false` | Shows the selection range. |
| `SelectionStart`, `SelectionEnd` | `double` | 0, 0 | The range. Both bind two ways by default. |

The commands `IncreaseSmall`, `IncreaseLarge`, `DecreaseSmall`, `DecreaseLarge`, `MinimizeValue` and `MaximizeValue` work on any slider.

### Keyboard and accessibility

| Key | Effect |
| --- | --- |
| Right, Up | Small step up. |
| Left, Down | Small step down. |
| Page Up, Page Down | Large step up or down. |
| Home, End | Minimum or maximum. |

`IsDirectionReversed` flips the arrow and page keys. Right and Left also flip when `FlowDirection` is right to left. Home and End do not flip.

A left press gives the slider focus. The automation peer reports the `Slider` control type and the `RangeValue` pattern.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `NaN` or infinity for `Value`, `Minimum`, `Maximum` or a selection end | `ArgumentException`. |
| Negative `SmallChange`, `LargeChange` or `AutoToolTipPrecision` | `ArgumentException`. |
| `TickFrequency` of zero or less | `ArgumentException`. |
| `Value` outside the range | Limited to the nearest end. |
| `Value` set from code | Not snapped to a tick. |
| `SelectionEnd` below `SelectionStart` | Raised to `SelectionStart`. |
| `slider.Ticks.Add(...)` on the default collection | `InvalidOperationException`. The default is frozen. |
| Automation `SetValue` out of range | `ArgumentOutOfRangeException`. |

> [!TIP]
> Assign a new collection, such as `slider.Ticks = [0, 25, 100];`. **Do not add to the default one.**

### Extend or replace it

| Template part | Type | Job |
| --- | --- | --- |
| `PART_Track` | `Track` | Needed for dragging and clicking. |
| `PART_SelectionRange` | `FrameworkElement` | Sized to the selection range, on a `Canvas`. |
| `PART_SelectedRange` | `FrameworkElement` | Sized from the minimum to the value. RPF sizes it if present. |

You can override `OnThumbDragStarted`, `OnThumbDragDelta`, `OnThumbDragCompleted`, `OnIncreaseSmall` and the other command methods.

### Source

- `src/RPF.PresentationFramework/Slider.cs`
- `src/RPF.PresentationFramework/Slider.Parity.cs`
- `src/RPF.PresentationFramework/Track.cs`
- `src/RPF.PresentationFramework/TickBar.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/SliderStyles.cs`

## See also

- [ProgressBar](progress-bar.md) shows a value the user does not change.
- [RepeatButton](repeat-button.md)
