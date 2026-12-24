# Canvas

[Docs](../README.md) > [Controls](README.md) > Canvas

**In one line:** a `Canvas` places each child at an exact position, for drawings, diagrams and simple games.

> [!TIP]
> For forms and windows, use a [Grid](grid.md). It **adjusts to the window size**.

## Place two boxes

```xml
<Canvas x:Name="Board" Width="300" Height="200" Background="White">
    <Border Canvas.Left="20" Canvas.Top="30" Width="50" Height="50" Background="Orange" />
    <Border Canvas.Left="100" Canvas.Top="80" Width="80" Height="40" Background="SteelBlue" />
</Canvas>
```

`Canvas.Left` and `Canvas.Top` are attached properties.

![A rectangle inside a canvas, with arrows from the left and top edges labeled Canvas.Left and Canvas.Top.](../images/controls/canvas-left-and-top.jpg)

You can use `Canvas.Right` or `Canvas.Bottom` to measure from the far edge. If you set both `Left` and `Right`, `Left` wins. `Top` wins over `Bottom` in the same way.

## Add a shape

A shape is an element that draws a figure, such as an `Ellipse` or a `Rectangle`.

> [!IMPORTANT]
> **Limit: create shapes in C#.** The portable XAML compiler does not accept shape elements yet.

```csharp
using System.Windows.Shapes;

var ball = new Ellipse { Width = 20, Height = 20, Fill = Brushes.Red };
Board.Children.Add(ball);
```

## Move an element from code

```csharp
Canvas.SetLeft(ball, x);
Canvas.SetTop(ball, y);
```

To move things smoothly over time, use [animation](../graphics/animation.md).

## Choose what draws on top

```xml
<Border Panel.ZIndex="1" Width="40" Height="40" Background="Gold" />
```

Elements with a higher `Panel.ZIndex` draw above lower ones. Elements with the same number draw in the order you wrote them.

## Stop children drawing outside the canvas

A `Canvas` does not cut off children at its edges. Set `ClipToBounds="True"` to do that.

## Size a canvas

> [!WARNING]
> **Watch out: zero size.** A `Canvas` asks for no space of its own, so in an `Auto` grid row it has zero height. Set `Width` and `Height`, or put it where its parent stretches it.

## Most used members

| Member | What it does |
| --- | --- |
| `Canvas.Left`, `Canvas.Top` | Distance from the left and top edges. |
| `Canvas.Right`, `Canvas.Bottom` | Distance from the right and bottom edges. |
| `Panel.ZIndex` | The drawing order. |
| `ClipToBounds` | Cuts off drawing outside the canvas. |

## Observe it reactively

This example writes the left position of the ball each time it changes.

```csharp
using ReactiveUI.Primitives;

var subscription = Canvas.ObserveLeft(ball)
    .Subscribe(static left => Console.WriteLine(left));
```

The value is `double.NaN` while `Canvas.Left` is not set.

## Go deeper

`Canvas` derives from `Panel`. See the [`Canvas`](../reference/system-windows-controls.md#layout-panels-and-sizing) reference row. Its only members are the four attached properties.

### How it works

#### Measure and arrange

| Step | Rule |
| --- | --- |
| Measure | Each child gets infinite width and height. The canvas asks for `0` by `0`. |
| Horizontal place | `Left` if set. Else `Right`, measured from the far edge. Else `0`. |
| Vertical place | `Top` if set. Else `Bottom`, measured from the far edge. Else `0`. |
| Size | Each child gets its desired size. It is never stretched. |

A child's margin still counts, because it is part of its desired size. `HorizontalAlignment` has no room to act.

### Every option

| Attached property | Type | Default |
| --- | --- | --- |
| `Canvas.Left`, `Top`, `Right`, `Bottom` | `double` | `NaN` (not set) |

Each has a static `Get` and `Set` method. A change arranges the canvas again, without a new measure. It does so only when the element's direct visual parent is a `Canvas`.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| An offset of positive or negative infinity | `ArgumentException` |
| A `null` element in `GetLeft` or `SetLeft` | `ArgumentNullException` |
| A negative offset | The child is placed outside the canvas and still draws. |
| `ClipToBounds` is `true` | Drawing is cut to the canvas size. |

### Performance

Moving a child with `SetLeft` or `SetTop` costs an arrange of the canvas, not a measure of the children. A `Canvas` does not virtualize, so it lays out every child.

### Source

- `src/RPF.PresentationFramework/Canvas.cs`

## See also

- [Viewbox](viewbox.md), to scale a canvas to fit
- [Graphics](../graphics/README.md)
