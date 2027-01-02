# Geometry

[Docs](../README.md) > [Graphics](README.md) > Geometry

**In one line:** a geometry describes an outline that you can draw, clip with or test.

A geometry is a description of an outline, with no color. You use geometries to draw paths, clip elements and test which points lie inside an area.

> [!NOTE]
> **A geometry is not visible by itself.** Put it in a `Path` shape or draw it in code.

> [!IMPORTANT]
> **Limit: create geometries in C#.** The portable XAML compiler does not accept geometry elements, `Path.Data` or `Clip` yet.

```csharp
using System.Windows;
using System.Windows.Media;

var oval = new System.Windows.Shapes.Path
{
    Data = new EllipseGeometry(new Point(50, 50), 40, 25),
    Fill = Brushes.Gold,
    Stroke = Brushes.Black,
};
ShapeHost.Children.Add(oval);
```

`ShapeHost` is a named panel in your XAML. See [Shapes](shapes.md).

## Pick a geometry type

| Type | Describes |
| --- | --- |
| `LineGeometry` | One line. |
| `RectangleGeometry` | A rectangle, with optional round corners. |
| `EllipseGeometry` | A circle or oval. |
| `PathGeometry` | Figures made of lines, arcs and curves. |
| `StreamGeometry` | The same, built once in code and then kept small. |
| `GeometryGroup` | Several geometries drawn together. |
| `CombinedGeometry` | Two geometries joined by a set operation. |

## Write paths as text

Path markup syntax is a short text language for outlines. `Geometry.Parse` reads it.

```csharp
Geometry arrow = Geometry.Parse("M 0,10 L 30,10 L 30,0 L 50,20 L 30,40 L 30,30 L 0,30 Z");
arrow.Freeze();
```

Call `Freeze()` on a geometry that you share or never change. See [freezing](../fundamentals/dependency-properties.md).

A figure is one connected run of segments. Each command is a letter followed by numbers. Capital letters use positions from the top left. Small letters use distances from the last point.

| Command | Numbers | Does |
| --- | --- | --- |
| `M` | point | Starts a new figure. More points after it draw lines. |
| `L` | point | Draws a line. |
| `H` | x | Draws a horizontal line. |
| `V` | y | Draws a vertical line. |
| `C` | control, control, end | Draws a cubic Bezier curve. |
| `S` | control, end | Cubic curve that continues smoothly. |
| `Q` | control, end | Draws a quadratic Bezier curve. |
| `T` | end | Quadratic curve that continues smoothly. |
| `A` | size, rotation, large arc (0 or 1), clockwise (0 or 1), end | Draws part of an ellipse. |
| `Z` | none | Closes the figure. |
| `F` | 0 or 1 | Sets the fill rule. |

A Bezier curve is a smooth curve pulled toward one or two control points.

The fill rule decides what is inside when outlines cross. `F0` is `EvenOdd`: a point is inside if a line from it crosses an odd number of edges. `F1` is `Nonzero`: it also counts the direction of each edge. Put `F` at the start.

This draws a ring, because `EvenOdd` leaves the inner circle empty.

```csharp
Geometry ring = Geometry.Parse(
    "F0 M 50,0 A 50,50 0 1 1 49.9,0 Z M 50,25 A 25,25 0 1 1 49.9,25 Z");
```

## Build a geometry in code

`StreamGeometry` is the cheapest choice for an outline that you build once. Call `Open()`, add figures and dispose the context.

```csharp
var triangle = new StreamGeometry();
using (StreamGeometryContext context = triangle.Open())
{
    context.BeginFigure(new Point(50, 0), isFilled: true, isClosed: true);
    context.LineTo(new Point(100, 80), isStroked: true, isSmoothJoin: false);
    context.LineTo(new Point(0, 80), isStroked: true, isSmoothJoin: false);
}

triangle.Freeze();
```

The context also has `ArcTo`, `BezierTo`, `QuadraticBezierTo` and poly versions of each. Use `PathGeometry` when you need to change or animate the points later.

## Combine outlines

```csharp
var cutOut = new CombinedGeometry(
    GeometryCombineMode.Exclude,
    new RectangleGeometry(new Rect(0, 0, 100, 60)),
    new EllipseGeometry(new Point(100, 30), 25, 25));
```

| `GeometryCombineMode` | Keeps |
| --- | --- |
| `Union` | Everything in either outline. |
| `Intersect` | Only the overlap. |
| `Xor` | Everything except the overlap. |
| `Exclude` | The first outline minus the second. |

![Two overlapping circles shown four times with the kept area in blue. Union fills both circles, Intersect fills the overlap, Exclude fills the left circle outside the overlap, and Xor fills both circles except the overlap.](../images/graphics/geometry-combine-modes.jpg)

`GeometryGroup` draws its children together and applies one fill rule. It does not compute a new outline.

## Test what is inside

```csharp
Geometry circle = new EllipseGeometry(new Point(50, 50), 40, 40);

bool inside = circle.FillContains(new Point(60, 55));
bool onEdge = circle.StrokeContains(new Pen(Brushes.Black, 4), new Point(90, 50));
Rect box = circle.Bounds;
double area = circle.GetArea();
```

`StrokeContains` tests the line drawn by a pen, not the inside. `FillContainsWithDetail` also tells you how two geometries overlap.

## Hit test with a geometry

[Hit testing](drawings-and-visuals.md) also works with an area. `VisualTreeHelper.HitTest` can take a geometry, so you can find every [visual](drawings-and-visuals.md) that a selection box touches.

```csharp
var selection = new RectangleGeometry(new Rect(0, 0, 200, 100));
var found = new List<DependencyObject>();

VisualTreeHelper.HitTest(
    canvas,
    null,
    result =>
    {
        found.Add(result.VisualHit);
        return HitTestResultBehavior.Continue;
    },
    new GeometryHitTestParameters(selection));
```

## Advanced: clip with a geometry

`Clip` hides everything outside a geometry.

```csharp
photo.Clip = new EllipseGeometry(new Point(50, 50), 50, 50);
```

## Advanced: convert a geometry

| Method | Returns |
| --- | --- |
| `GetFlattenedPathGeometry()` | The outline as straight lines only. |
| `GetWidenedPathGeometry(pen)` | The area that the pen would paint. |
| `GetOutlinedPathGeometry()` | A simplified outline of the filled area. |
| `Geometry.Combine(...)` | A new `PathGeometry` from two geometries. |

## Go deeper

### How it works

`Geometry.Parse` returns a [`StreamGeometry`](../reference/system-windows-media.md). Area, containment and set operations first turn curves into straight lines. `Geometry.StandardFlatteningTolerance` is `0.25`. Most methods also take your own tolerance.

For two sharp rectangles, `FillContainsWithDetail` can report `Intersects` even when the shared area is zero. For example, place two unit squares side by side with their top edges aligned. They share a full edge. If you move the second square down by one unit, only the corners touch and the result is `Empty`.

The renderer draws an untransformed `RectangleGeometry` or `EllipseGeometry` as a Skia rounded rectangle or oval. All other geometries become Skia paths.

It keeps those paths between frames for:

- any frozen geometry,
- `PathGeometry`, `LineGeometry`, `RectangleGeometry` and `EllipseGeometry`.

A change to a mutable geometry drops its kept paths.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Bad path text | `FormatException` with the position. |
| A segment before `BeginFigure` | `InvalidOperationException`. |
| Using a `StreamGeometryContext` after you dispose it | `ObjectDisposedException`. |
| `StrokeContains` with a `null` pen | `false`. |
| A geometry with empty bounds | Nothing is drawn. |

### Performance

- Freeze a `GeometryGroup`, `CombinedGeometry` or `StreamGeometry`. Without it, the renderer builds the path for every draw.
- `StrokeContains` widens the outline into a geometry on every call. Keep the result of `GetWidenedPathGeometry` when you test many points.

### Source

- `src/RPF.PresentationCore/Geometry.cs`
- `src/RPF.PresentationCore/GeometryPathParser.cs`
- `src/RPF.PresentationCore/StreamGeometry.cs`
- `src/RPF.Wpf.Skia/SkiaVisualRenderer.GeometryPaths.cs`

## See also

- [Shapes](shapes.md)
- [Drawings and visuals](drawings-and-visuals.md)
- [Advanced animation](animation-advanced.md), which moves things along a path
