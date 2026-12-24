# Shapes

[Docs](../README.md) > [Graphics](README.md) > Shapes

**In one line:** a shape is an element that draws an outline and can fill it.

Use shapes for icons, diagrams, charts and decoration.

## Draw your first shapes

Add a named panel in XAML.

```xml
<StackPanel x:Name="ShapeHost" Orientation="Horizontal" />
```

Then create the shapes in C# and add them.

```csharp
using System.Windows.Media;
using System.Windows.Shapes;

ShapeHost.Children.Add(new Rectangle { Width = 80, Height = 50, Fill = Brushes.SteelBlue });
ShapeHost.Children.Add(new Ellipse
{
    Width = 50,
    Height = 50,
    Fill = Brushes.Gold,
    Stroke = Brushes.Black,
    StrokeThickness = 2,
});
ShapeHost.Children.Add(new Line { X1 = 0, Y1 = 0, X2 = 80, Y2 = 50, Stroke = Brushes.Red, StrokeThickness = 3 });
```

`Fill` paints the inside. `Stroke` paints the outline. `StrokeThickness` sets the width of the outline. Both `Fill` and `Stroke` take a brush. See [Brushes and pens](brushes.md).

> [!WARNING]
> **Watch out: a shape can be invisible.** A shape with no `Fill` and no `Stroke` draws nothing.

> [!IMPORTANT]
> **Limit: create shapes in C#.** The portable XAML compiler does not accept shape elements yet.

## Pick a shape

| Shape | Draws | Main properties |
| --- | --- | --- |
| `Rectangle` | A box, with optional round corners. | `RadiusX`, `RadiusY` |
| `Ellipse` | A circle or oval. | `Width`, `Height` |
| `Line` | One straight line. | `X1`, `Y1`, `X2`, `Y2` |
| `Polyline` | Joined straight lines. | `Points` |
| `Polygon` | Joined straight lines that close into a loop. | `Points` |
| `Path` | Any outline, including curves. | `Data` |

![Six shapes with their names: Rectangle, Ellipse, Line, Polyline left open, Polygon closed into a loop, and Path drawn as a curve.](../images/graphics/basic-shapes.jpg)

## Round the corners of a rectangle

```csharp
var card = new Rectangle { Width = 120, Height = 60, RadiusX = 12, RadiusY = 12, Fill = Brushes.Teal };
```

## Draw joined lines

`Points` is a list of x,y pairs. `Polygon` joins the last point back to the first. `Polyline` does not.

```csharp
using System.Windows;
using System.Windows.Controls;

var trend = new Polyline
{
    Points = [new Point(10, 90), new Point(50, 40), new Point(90, 70), new Point(130, 20)],
    Stroke = Brushes.SeaGreen,
    StrokeThickness = 3,
};
var warning = new Polygon
{
    Points = [new Point(30, 10), new Point(60, 90), new Point(0, 90)],
    Fill = Brushes.Orange,
};

Canvas.SetLeft(warning, 140);
Board.Children.Add(trend);
Board.Children.Add(warning);
```

`Board` is a `Canvas`, a panel that places each child at the position you give it. See [Canvas](../controls/canvas.md).

## Draw curves with a path

`Path` draws any outline. `Data` holds a [geometry](geometry.md). You can write it in a short text language.

```csharp
var curve = new System.Windows.Shapes.Path
{
    Data = Geometry.Parse("M 10,80 C 40,10 100,10 130,80"),
    Stroke = Brushes.Purple,
    StrokeThickness = 4,
};
```

The full name `System.Windows.Shapes.Path` avoids a clash with `System.IO.Path`. `M` moves to a start point. `C` draws a curve. [Geometry](geometry.md) lists every command.

## Make a shape fit its space

`Stretch` says how the outline fills the size of the element.

| `Stretch` value | Result |
| --- | --- |
| `None` | The outline keeps its own size. |
| `Fill` | The outline stretches to the full width and height. It can change shape. |
| `Uniform` | The outline grows as large as it can and keeps its proportions. |
| `UniformToFill` | The outline keeps its proportions and covers the whole space. Parts can be cut off. |

`Rectangle` and `Ellipse` use `Fill` unless you change it. The other shapes use `None`.

This draws a 48 by 48 icon from a tiny outline.

```csharp
var arrow = new System.Windows.Shapes.Path
{
    Data = Geometry.Parse("M 0,0 L 10,0 L 5,8 Z"),
    Stretch = Stretch.Uniform,
    Width = 48,
    Height = 48,
    Fill = Brushes.Black,
};
```

## Style the outline

| Property | What it sets |
| --- | --- |
| `StrokeDashArray` | Dash and gap lengths, in multiples of the stroke thickness. |
| `StrokeDashOffset` | Where the dash pattern starts. |
| `StrokeDashCap` | The shape of each dash end. |
| `StrokeStartLineCap`, `StrokeEndLineCap` | The shape of the line ends. |
| `StrokeLineJoin` | How two segments meet: `Miter`, `Bevel` or `Round`. |
| `StrokeMiterLimit` | How long a sharp `Miter` corner can grow. |

```csharp
var divider = new Line
{
    X2 = 200,
    Stroke = Brushes.Black,
    StrokeThickness = 4,
    StrokeDashArray = [3, 1],
    StrokeStartLineCap = PenLineCap.Round,
    StrokeEndLineCap = PenLineCap.Round,
};
```

## Observe a shape reactively

This example writes each new fill of the `card` rectangle to the console.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Shapes;

IDisposable subscription = card.ObserveFill()
    .Subscribe(static brush => Console.WriteLine($"New fill: {brush}"));

// Later, when the view closes:
subscription.Dispose();
```

## Advanced: read the outline of a shape

Each shape builds a geometry and paints it. To read the outline a shape draws, use `RenderedGeometry`.

```csharp
Geometry outline = card.RenderedGeometry;
Rect box = outline.Bounds;
```

[Hit testing](drawings-and-visuals.md) of a shape follows the line caps, joins and dashes of its outline.

For many shapes that never respond to input, a [drawing visual](drawings-and-visuals.md) costs less than one element per shape.

## Go deeper

### How it works

`Shape` is a `FrameworkElement`. It measures and arranges its `DefiningGeometry`, then draws it in `OnRender`.

1. Measure takes the stroke into account.
2. Arrange works out a stretch matrix for the chosen `Stretch`.
3. `OnRender` clones the geometry, applies the matrix, freezes it and records one draw command.

`Rectangle` and `Ellipse` build their geometry from the arranged size, inset by half the stroke. The other shapes scale the bounds of their geometry.

A color change inside a `Fill` or `Stroke` brush redraws the window. It does not run `OnRender` again.

### Every option

| Property | Default |
| --- | --- |
| `Fill`, `Stroke` | `null` |
| `StrokeThickness` | `1` |
| `Stretch` | `None`. `Fill` for `Rectangle` and `Ellipse`. |
| `StrokeDashArray` | Empty |
| `StrokeDashOffset` | `0` |
| `StrokeDashCap` | `Flat` |
| `StrokeStartLineCap`, `StrokeEndLineCap` | `Flat` |
| `StrokeLineJoin` | `Miter` |
| `StrokeMiterLimit` | `10` |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `StrokeThickness` is `0` or `NaN`, or `Stroke` is `null` | No outline. |
| A negative `StrokeThickness` | Its absolute value is used. |
| A `Line` coordinate that is not finite | Rejected by the property. |
| An invalid `Stretch`, cap or join value | Rejected by the property. |

### Performance

- `RenderedGeometry` returns a new copy on each call. Do not read it in a loop.
- Dashes and uneven caps widen the outline before drawing. See [Brushes and pens](brushes.md).

### Extend or replace it

Derive from `Shape` and override `DefiningGeometry`. Set your property metadata to `AffectsMeasure` and `AffectsRender`.

### Source

- `src/RPF.PresentationFramework/Shapes/Shape.cs`
- `src/RPF.PresentationFramework/Shapes/Shape.Layout.cs`
- `src/RPF.PresentationFramework/Shapes/Shape.Pen.cs`

## See also

- [Geometry](geometry.md)
- [Brushes and pens](brushes.md)
- [Transforms](transforms.md)
