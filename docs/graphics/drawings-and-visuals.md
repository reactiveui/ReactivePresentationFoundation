# Drawings and visuals

[Docs](../README.md) > [Graphics](README.md) > Drawings and visuals

**In one line:** draw your own graphics in code, for charts, gauges and other detailed pictures.

Drawing in code replaces building a picture from many elements. It is the usual WPF way to draw many items quickly. For a few shapes, use [shape elements](shapes.md).

## Draw inside your own element

A visual is an object that can draw itself. Every element is a visual, but a visual need not be an element.

A drawing context is the object you use to record drawing commands. Its type is `DrawingContext`. Override `OnRender` to get one.

```csharp
using System.Windows;
using System.Windows.Media;

public sealed class Meter : FrameworkElement
{
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level), typeof(double), typeof(Meter),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Level
    {
        get => (double)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var width = ActualWidth * Math.Clamp(Level, 0, 1);
        drawingContext.DrawRectangle(Brushes.LightGray, null, new Rect(0, 0, ActualWidth, ActualHeight));
        drawingContext.DrawRectangle(Brushes.SeaGreen, null, new Rect(0, 0, width, ActualHeight));
    }
}
```

Use it in XAML.

```xml
<Window x:Class="Demo.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:Demo">
  <local:Meter Width="200" Height="16" Level="0.6" />
</Window>
```

![An element tree of Border, StackPanel, TextBlock and Ellipse beside what each one draws. Border draws a box, StackPanel draws nothing, TextBlock draws the word Ready and Ellipse draws a green circle.](../images/graphics/what-each-visual-draws.jpg)

> [!WARNING]
> **Watch out: the picture does not update by itself.** WPF keeps your drawing commands and calls `OnRender` again only when the drawing is out of date. Mark properties with `AffectsRender`. For other state, call `InvalidateVisual()`.

## Use the drawing commands

| Command | Draws |
| --- | --- |
| `DrawLine`, `DrawRectangle`, `DrawRoundedRectangle`, `DrawEllipse` | Basic shapes. |
| `DrawGeometry` | Any [geometry](geometry.md). |
| `DrawImage` | A picture. See [Images and bitmaps](images-and-bitmaps.md). |
| `DrawText` | A `FormattedText`. See [Text and fonts](text-and-fonts.md). |
| `DrawDrawing` | A stored drawing. |
| `DrawVideo` | Video. See [Media playback](media-playback.md). |

Each shape command takes a brush to fill and a pen for the outline. Pass `null` to leave one out. See [Brushes and pens](brushes.md).

## Move, fade and clip while you draw

A `Push` method changes everything drawn until the matching `Pop()`.

```csharp
drawingContext.PushTransform(new RotateTransform(10));
drawingContext.PushOpacity(0.5);
drawingContext.PushClip(new EllipseGeometry(new Point(50, 50), 40, 40));
drawingContext.DrawRectangle(Brushes.Tomato, null, new Rect(0, 0, 100, 100));
drawingContext.Pop();   // clip
drawingContext.Pop();   // opacity
drawingContext.Pop();   // transform
```

## Draw many items with drawing visuals

A `DrawingVisual` is a visual that is not an element. It has no layout or input events, so it costs less than an element.

> [!NOTE]
> **An element must host each `DrawingVisual`.** It reports each one as a child. Override `VisualChildrenCount` and `GetVisualChild`.

```csharp
using System.Windows;
using System.Windows.Media;

public sealed class DotField : FrameworkElement
{
    private readonly VisualCollection _visuals;

    public DotField()
    {
        _visuals = new VisualCollection(this);
        for (var i = 0; i < 500; i++)
        {
            var dot = new DrawingVisual();
            using (DrawingContext context = dot.RenderOpen())
            {
                context.DrawEllipse(Brushes.SteelBlue, null, new Point((i % 25) * 8, (i / 25) * 8), 3, 3);
            }

            _visuals.Add(dot);
        }
    }

    protected override int VisualChildrenCount => _visuals.Count;

    protected override Visual GetVisualChild(int index) => _visuals[index];
}
```

## Find what is under the mouse

Hit testing is the work of finding what is under a point or area. To find the dot under the mouse, call `VisualTreeHelper.HitTest(field, point)`. To test an area, pass a [geometry](geometry.md#hit-test-with-a-geometry).

> [!WARNING]
> **Watch out: the empty part of a panel can be missed.** `VisualTreeHelper.HitTest` skips a panel's own area when it has no `Background`. Set the background to `Brushes.Transparent` to include it.

## Store a drawing and reuse it

A drawing is an object that records what to draw. It does not appear until you use it.

| Type | Holds |
| --- | --- |
| `GeometryDrawing` | A geometry with a brush and a pen. |
| `ImageDrawing` | A picture in a rectangle. |
| `GlyphRunDrawing` | Text as glyphs. |
| `VideoDrawing` | Video from a `MediaPlayer`. |
| `DrawingGroup` | Several drawings, with a shared transform, clip and opacity. |

A `DrawingImage` turns a drawing into a picture source. This makes a sharp icon at any size.

```csharp
var icon = new DrawingImage(new GeometryDrawing(
    Brushes.DarkOrange,
    null,
    Geometry.Parse("M 8,0 L 16,16 L 0,16 Z")));
icon.Freeze();

statusIcon.Source = icon;   // statusIcon is an Image
```

The icon never changes, so the code [freezes](../fundamentals/dependency-properties.md) it.

## Turn an element into a bitmap

A `RenderTargetBitmap` is a [bitmap](images-and-bitmaps.md) that you render visuals into. Use it for exports, thumbnails and printing a chart to a file.

> [!NOTE]
> **Render only after layout.** The window must lay the element out first.

> [!TIP]
> **Do not render every frame.** To show a live copy, Use a [`VisualBrush`](brushes.md) instead.

```csharp
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

var bitmap = new RenderTargetBitmap(400, 200, 96, 96, PixelFormats.Pbgra32);
bitmap.Render(chart);

var encoder = new PngBitmapEncoder();
encoder.Frames.Add(BitmapFrame.Create(bitmap));
await using var output = File.Create("chart.png");
encoder.Save(output);
```

The size is in pixels. The two `96` values are the dots per inch. Use `192` and double the pixel size for a picture that is twice as sharp.

## Clip an element

`Clip` hides everything outside a geometry. `ClipToBounds` hides what a panel's children draw outside the panel.

```csharp
photo.Clip = new EllipseGeometry(new Point(50, 50), 50, 50);
```

```xml
<Canvas Width="100" Height="100" ClipToBounds="True" />
```

## Fade parts with an opacity mask

An opacity mask is a brush whose [alpha](brushes.md) sets how solid each part of an element is. The color itself is ignored.

```csharp
photo.OpacityMask = new LinearGradientBrush(Colors.Black, Colors.Transparent, angle: 90);
```

This fades the picture out toward the bottom.

## Limits

The portable XAML compiler does not accept these in XAML, so create them in C#:

- drawing types, `DrawingImage` and `DrawingVisual`
- the `Clip` and `OpacityMask` properties

> [!WARNING]
> **Watch out: `DrawingContext.PushEffect` does nothing.** It belongs to the obsolete `BitmapEffect` types. Set the `Effect` property instead. See [Effects](effects.md).

## Go deeper

### How it works

A [`DrawingContext`](../reference/system-windows-media.md) does not paint. It records a list of draw commands.

| Owner | When the list is made |
| --- | --- |
| `UIElement` | `OnRender` runs when the drawing is out of date. |
| `DrawingVisual` | `Close` or `Dispose` on the context from `RenderOpen` replaces the whole list. |

The renderer replays the lists each time it draws the window. A command holds your brush, pen and geometry objects. A later change to one of them shows up without a new recording.

Children of a visual are drawn after its commands, in order. A child that the commands already draw is not drawn twice.

For point and area hit tests, a drawing's bounds include its children. Each child contributes its clipped bounds after its transform and offset. Changing a clip or transform updates the bounds for the next query.

`VisualTreeHelper.HitTest` skips empty and disjoint rectangle subtrees before calling the filter or a custom `DrawingVisual.HitTestCore`. An area query uses its bounding box for this step. Reaching the filter does not guarantee a hit.

RPF can reuse the last point result and the last geometry result for a drawing. It checks the current ink on every visit. Use the result's properties to compare hits. Two calls can return the same object.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Pop` without a matching `Push` | `InvalidOperationException`. |
| Drawing after `Close` | `ObjectDisposedException`. |
| `null` for a required argument, such as the text of `DrawText` | `ArgumentNullException`. |
| Adding a visual that already has a parent | `ArgumentException`. |
| Changing a `VisualCollection` while you loop over it | `InvalidOperationException`. |

### Threading

Record and render on the thread that owns the visual and the objects you pass in.

### Performance

- A `DrawingVisual` has no layout pass, so it is cheaper than an element.
- Every visual is drawn in each frame, also when it lies off screen. Remove visuals that you do not need.
- Freeze brushes and geometries that do not change.
- `RenderTargetBitmap` draws the whole tree of the visual on the processor.

### Source

- `src/RPF.PresentationCore/DrawingContext.cs`
- `src/RPF.PresentationCore/DrawingRecorder.cs`
- `src/RPF.PresentationCore/DrawingVisual.cs`
- `src/RPF.PresentationCore/UIElement.cs`
- `src/RPF.Wpf.Skia/VisualHitTester.cs`

## See also

- [Geometry](geometry.md)
- [Brushes and pens](brushes.md)
- [How RPF draws](rendering.md)
