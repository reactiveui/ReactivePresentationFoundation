# Viewbox

[Docs](../README.md) > [Controls](README.md) > Viewbox

**In one line:** A `Viewbox` scales its child up or down to fill the space it has.

Use it for drawings and dashboards that must keep their shape when the window changes size.

## Scale a drawing with the window

This code goes in a window.

> [!IMPORTANT]
> **Limit: create `Viewbox` in C#.** The portable XAML compiler does not accept `Viewbox` yet.

```csharp
using System.Windows.Media;
using System.Windows.Shapes;

var drawing = new Canvas { Width = 100, Height = 100 };
drawing.Children.Add(new Ellipse { Width = 100, Height = 100, Fill = Brushes.MediumPurple });

var preview = new Viewbox { Child = drawing };
Content = preview;
```

The child is drawn at its own size and then scaled. Give the child a size, as the [Canvas](canvas.md) does here.

![The same circle in a small window and in a large window. The circle grows with the window and stays round.](../images/controls/viewbox-scaling.jpg)

> [!WARNING]
> **Watch out: everything scales.** Text and borders grow and shrink too. Do not use a `Viewbox` to make forms fit a window. Use a [Grid](grid.md) with `*` sizes for that.

## Choose how it fits

```csharp
preview.Stretch = Stretch.UniformToFill;
```

| `Stretch` value | Result |
| --- | --- |
| `Uniform` (default) | Fits inside and keeps its shape. |
| `UniformToFill` | Fills the space and keeps its shape. Some content can be cut off. |
| `Fill` | Fills the space and changes its shape. |
| `None` | No scaling. |

## Only shrink, or only grow

```csharp
preview.StretchDirection = StretchDirection.DownOnly;
```

`DownOnly` makes large content smaller and leaves small content alone. `UpOnly` does the reverse. `Both` is the default.

## Scale several elements together

A `Viewbox` holds one child. Put a panel inside it to scale several elements together.

## Observe it reactively

```csharp
using ReactiveUI.Primitives;

var subscription = preview.ObserveStretch()
    .Subscribe(static stretch => Console.WriteLine(stretch));
```

This example writes the `Stretch` value when it changes. See [the reactive guide](../reactive/README.md).

## Go deeper

The type is [`Viewbox`](../reference/system-windows-controls.md). It derives from `Decorator`, so it has one `Child`.

### How it works

1. Measure gives the child unlimited width and height.
2. The panel divides its available size by the child's desired size.
3. `Stretch` and `StretchDirection` adjust that scale.
4. Arrange gives the child its own desired size and then scales the drawing.

The child never learns the scale during layout. Text set to wrap does not wrap inside a `Viewbox`, unless you give the child a width.

| Property | Type | Default |
| --- | --- | --- |
| `Stretch` | `Stretch` | `Uniform` |
| `StretchDirection` | `StretchDirection` | `Both` |

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| No child | The `Viewbox` asks for no space. |
| One direction is unlimited | The other direction sets the scale for both, even with `Fill`. |
| Both directions are unlimited | The scale is `1`. |
| The child has zero width or height | The scale for that direction is `0`. |

### Differences from WPF

RPF scales only a child that is a `FrameworkElement`. A child derived directly from `UIElement` keeps its own size.

### Source

- `src/RPF.PresentationFramework/Viewbox.cs`
- `src/RPF.PresentationFramework/FrameworkElement.LayoutTransform.cs`

## See also

- [Canvas](canvas.md)
- [Graphics](../graphics/README.md)
