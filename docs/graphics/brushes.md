# Brushes and pens

[Docs](../README.md) > [Graphics](README.md) > Brushes and pens

**In one line:** brushes and pens set the fills, colors and outlines of everything you see.

A brush is an object that says how to paint an area, such as with one color or a gradient. Backgrounds, text, shape fills and outlines all use brushes. A pen is an object that says how to draw a line.

## Use a plain color

In XAML, you can write a color name or a hex value. WPF turns it into a `SolidColorBrush`, a brush with one color.

```xml
<Border Background="SteelBlue" BorderBrush="#FF203040" BorderThickness="2">
  <TextBlock Foreground="White" Text="Hello" />
</Border>
```

Hex values are `#RRGGBB` or `#AARRGGBB`. `AA` is the alpha. Alpha is the part of a color that says how solid it is. `FF` is fully solid and `00` is invisible.

In C#:

```csharp
using System.Windows.Media;

border.Background = Brushes.SteelBlue;                       // a ready-made brush
border.Background = new SolidColorBrush(Color.FromRgb(70, 130, 180));
```

`Colors` holds the named color values. `Brushes` holds a ready-made brush for each of them.

## Pick a brush

> [!IMPORTANT]
> **Limit: portable XAML accepts three brushes.** They are `SolidColorBrush`, `LinearGradientBrush` and `ImageBrush`. Create the other brushes and pens in C#.

| Brush | Paints with |
| --- | --- |
| `SolidColorBrush` | One color. |
| `LinearGradientBrush` | Colors that blend along a straight line. |
| `RadialGradientBrush` | Colors that blend outward from a center. |
| `ImageBrush` | A picture. |
| `DrawingBrush` | A drawing made from shapes. |
| `VisualBrush` | A live copy of another element. |
| `BitmapCacheBrush` | A stored picture of another element. |

Solid color and gradient brushes are cheap and are the usual choice.

> [!TIP]
> **`VisualBrush` costs more.** It draws another element again as that element changes. Use it for live previews and reflections. For a picture that does not change, use an `ImageBrush`.

This takes a snapshot of an element and paints with it:

```csharp
var snapshot = new RenderTargetBitmap(200, 100, 96, 96, PixelFormats.Pbgra32);
snapshot.Render(logo);
border.Background = new ImageBrush(snapshot);
```

`logo` is an element on screen. `RenderTargetBitmap` is in `System.Windows.Media.Imaging`.

## Blend colors

A gradient is a smooth change from one color to another. A `GradientStop` pins a color at a position from `0` to `1`.

Declare a linear gradient as a resource. Then use it by its key.

```xml
<Grid>
  <Grid.Resources>
    <LinearGradientBrush x:Key="Sky" StartPoint="0,0" EndPoint="1,1">
      <GradientStop Color="Navy" Offset="0" />
      <GradientStop Color="DeepSkyBlue" Offset="0.5" />
      <GradientStop Color="White" Offset="1" />
    </LinearGradientBrush>
  </Grid.Resources>
  <Border Background="{StaticResource Sky}" Width="200" Height="100" />
</Grid>
```

`StartPoint` and `EndPoint` are positions inside the area. `0,0` is the top left and `1,1` is the bottom right.

A radial gradient spreads from a point.

```csharp
using System.Windows;
using System.Windows.Media;

var glow = new RadialGradientBrush { GradientOrigin = new Point(0.3, 0.3) };
glow.GradientStops.Add(new GradientStop(Colors.White, 0));
glow.GradientStops.Add(new GradientStop(Colors.Crimson, 1));
border.Background = glow;
```

![A linear gradient runs from StartPoint 0,0 at the top left to EndPoint 1,1 at the bottom right, with stops at offsets 0, 0.5 and 1. A radial gradient spreads from its GradientOrigin at offset 0 out to a circle at offset 1.](../images/graphics/linear-and-radial-gradients.jpg)

`SpreadMethod` says what happens past the end of the gradient: `Pad`, `Reflect` or `Repeat`.

## Fill with a picture

```xml
<Border Width="160" Height="96">
  <Border.Background>
    <ImageBrush ImageSource="Assets/photo.png" Stretch="UniformToFill" />
  </Border.Background>
</Border>
```

`ImageBrush`, `DrawingBrush` and `VisualBrush` are tile brushes. A tile brush paints with a picture that can repeat.

| Property | What it sets |
| --- | --- |
| `Stretch` | How one tile fills its box. |
| `TileMode` | `None`, `Tile`, `FlipX`, `FlipY` or `FlipXY`. |
| `Viewport` | The size and place of one tile in the area. |
| `Viewbox` | The part of the source to use. |
| `AlignmentX`, `AlignmentY` | Where the picture sits when it does not fill its tile. |

This repeats a small dot across the area.

```csharp
var dot = new GeometryDrawing(Brushes.Gray, null, new EllipseGeometry(new Point(10, 10), 3, 3));
border.Background = new DrawingBrush(dot)
{
    TileMode = TileMode.Tile,
    Viewport = new Rect(0, 0, 20, 20),
    ViewportUnits = BrushMappingMode.Absolute,
};
```

`BrushMappingMode.Absolute` means the viewport uses device-independent units and not fractions of the area.

## Set how see-through something is

`Opacity` runs from `0` (invisible) to `1` (solid). You can set it in three places.

| Set on | Effect |
| --- | --- |
| A brush | Only that paint fades. |
| A color (the alpha) | Only that color fades. |
| An element | The element and everything inside it fades. |

```xml
<Border Background="Black" Opacity="0.5">
  <TextBlock Text="Half visible" Foreground="White" />
</Border>
```

## Draw lines with a pen

`Pen` joins a brush with a thickness, dashes and line ends. You use pens when you draw in code or build drawings.

```csharp
var pen = new Pen(Brushes.Black, 3)
{
    DashStyle = DashStyles.Dash,
    StartLineCap = PenLineCap.Round,
    EndLineCap = PenLineCap.Round,
};
```

Shapes do not take a `Pen`. They have matching `Stroke` properties. See [Shapes](shapes.md).

## Observe a brush reactively

This example writes each new color of a brush to the console.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Media;

var accent = new SolidColorBrush(Colors.Teal);
IDisposable subscription = accent.ObserveColor()
    .Subscribe(static color => Console.WriteLine(color));
accent.Color = Colors.Orange;
subscription.Dispose();
```

## Advanced: freeze brushes you share

Call `Freeze()` on a brush or pen that you share and never change. See [freezing](../fundamentals/dependency-properties.md).

```csharp
var brush = new SolidColorBrush(Colors.Teal);
brush.Freeze();
```

> [!WARNING]
> **Watch out: changing a frozen brush throws.** Ready-made brushes such as `Brushes.Teal` are already frozen. Changing or animating a frozen brush throws `InvalidOperationException`. Call `Clone()` to get a copy you can change.

## Limits

These apply to the `Portable` backend.

- Write `LinearGradientBrush` as a resource. An inline `ImageBrush` works in a background, border or foreground property.
- A single tile is at most 2,048 pixels on each side. Larger tiles are drawn at a lower resolution.
- `ImageBrush` accepts bitmaps and `DrawingImage` sources only. A bitmap source can have at most 16,777,216 pixels, such as 4096 by 4096. A larger one throws `NotSupportedException`. Load a smaller copy with `DecodePixelWidth`.
- Tile brushes can be nested 64 deep. A brush that contains itself throws `InvalidOperationException`.

## Go deeper

### How it works

`SkiaBrushPaintFactory` turns each brush into a Skia paint when the renderer draws with it. What it keeps between frames depends on the brush.

| Brush | Kept between frames |
| --- | --- |
| [`SolidColorBrush`](../reference/system-windows-media.md) | Paint objects come from a pool. |
| Frozen gradient brush | The paint is kept. |
| Gradient brush that is not frozen | Nothing. A new shader is built for each draw. |
| Tile brush with `CachingHint.Cache` | The drawn tile. |
| Tile brush without it | Nothing. The tile is drawn again for each draw. |

A `DrawingBrush` tile is kept only when the brush and its drawing are frozen. An `ImageBrush` tile needs a frozen source. A `VisualBrush` tile needs only the hint.

A kept tile is reused while these stay the same:

- the viewbox, the content and the content's version,
- `Stretch` and both alignments,
- the viewport size, within the two cache thresholds (`0.707` to `1.414`).

```csharp
RenderOptions.SetCachingHint(brush, CachingHint.Cache);
brush.Freeze();
```

A gradient is clipped to offsets `0` to `1`, and stops at equal offsets keep their order. `ColorInterpolationMode.ScRgbLinearInterpolation` blends in linear light, with 256 steps between each pair of stops.

### Every option

| Property | Default |
| --- | --- |
| `GradientBrush.MappingMode` | `RelativeToBoundingBox` |
| `GradientBrush.SpreadMethod` | `Pad` |
| `GradientBrush.ColorInterpolationMode` | `SRgbLinearInterpolation` |
| `LinearGradientBrush.StartPoint`, `EndPoint` | `0,0` and `1,1` |
| `RadialGradientBrush.Center`, `GradientOrigin` | `0.5,0.5` |
| `RadialGradientBrush.RadiusX`, `RadiusY` | `0.5` |
| `TileBrush.Stretch` | `Fill` |
| `TileBrush.TileMode` | `None` |
| `TileBrush.AlignmentX`, `AlignmentY` | `Center` |
| `TileBrush.Viewport`, `Viewbox` | `0,0,1,1`, relative |
| `Pen.Thickness` | `1` |
| `Pen.StartLineCap`, `EndLineCap` | `Flat` |
| `Pen.DashCap` | `Square` |
| `Pen.LineJoin`, `MiterLimit` | `Miter`, `10` |
| `Pen.DashStyle` | `Solid` |

`Brush.Transform` and `Brush.RelativeTransform` also apply.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A gradient with no stops | Paints nothing. |
| A gradient with one stop | Paints that color. |
| Equal `StartPoint` and `EndPoint` | Paints the last stop color. |
| A `NaN` stop offset | Treated as `0`. |
| A brush type that the renderer does not know | `NotSupportedException`. |
| An `ImageBrush` source that is not a bitmap or `DrawingImage` | `NotSupportedException`. |
| Nested tile brushes above 16,777,216 live pixels | `NotSupportedException`. |

### Performance

- Freeze gradient brushes. An unfrozen one builds a new shader for every draw.
- Set `CachingHint.Cache` on a tile brush that repeats the same content.
- A pen with dashes, triangle caps or two different caps is widened into a geometry before drawing. That costs more than a plain pen.
- A `VisualBrush` prevents a `BitmapCache` above it from being reused.

### Source

- `src/RPF.Wpf.Skia/SkiaBrushPaintFactory.cs` and `SkiaBrushPaintFactory.*.cs`
- `src/RPF.Wpf.Skia/SkiaPenStyle.cs`
- `src/RPF.PresentationCore/Media/TileBrush.cs`

## See also

- [Shapes](shapes.md)
- [Drawings and visuals](drawings-and-visuals.md)
- [Images and bitmaps](images-and-bitmaps.md)
