# System.Windows.Media

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media

`System.Windows.Media` holds the types that paint and draw. It covers colors, brushes, pens, shapes' outlines, transforms, fonts, text, visuals and media playback.

This page lists the types. The [graphics guides](../graphics/README.md) teach how to use them. Animation types have their own namespace, `System.Windows.Media.Animation`. Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

Most types here are [freezable](../fundamentals/dependency-properties.md). Member tables sit in closed blocks under the type tables. Select a block to open it.

## Colors

A color holds red, green, blue and [alpha](../graphics/brushes.md) values. See [Brushes and pens](../graphics/brushes.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Color` | struct | Holds one color value. | `FromRgb`, `FromArgb`, `FromScRgb`, `A`, `R`, `G`, `B` |
| `Colors` | class | Gives you named colors. | `Red`, `White`, `Black`, `Transparent` and many more |
| `ColorContext` | class | Describes a color profile, which says what color numbers mean on a device. | `ProfileUri`, `OpenProfileStream` |
| `ColorInterpolationMode` | enum | Says how a gradient mixes colors. | Values: `ScRgbLinearInterpolation`, `SRgbLinearInterpolation` |

<details>
<summary><code>Color</code> members</summary>

A setter on `R`, `G`, `B` or an `Sc` color channel throws `InvalidOperationException` when the color comes from a color profile.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `A`, `R`, `G`, `B` | property | `byte` | The alpha, red, green and blue bytes, 0 to 255. Default 0. |
| `ScA`, `ScR`, `ScG`, `ScB` | property | `float` | The same channels on a linear light scale, where 1 is full. Default 0. Setting `ScR`, `ScG` or `ScB` on a profile color throws `InvalidOperationException`. |
| `ColorContext` | property | `ColorContext` (read-only) | The color profile the color was made with, or `null` (the default). |
| `FromRgb`, `FromArgb`, `FromScRgb` | method | `static Color FromRgb(byte r, byte g, byte b)`<br>`static Color FromArgb(byte a, byte r, byte g, byte b)`<br>`static Color FromScRgb(float a, float r, float g, float b)` | Make a color from bytes or linear numbers. `FromRgb` sets full alpha. |
| `FromValues`, `FromAValues` | method | `static Color FromValues(float[] values, Uri profileUri)`<br>`static Color FromAValues(float a, float[] values, Uri profileUri)` | Make a color from the channel numbers of a profile file. Throw `ArgumentException` unless `values` holds exactly 3 numbers. `FromValues` and `FromAValues` throw `NotSupportedException` for a profile kind RPF cannot use. |
| `GetNativeColorValues` | method | `float[] GetNativeColorValues()` | Returns a copy of the profile channel numbers. Throws `InvalidOperationException` when the color has no profile. |
| `Add`, `Subtract` | method | `static Color Add(Color color1, Color color2)`<br>`static Color Subtract(Color color1, Color color2)` | Add or subtract two colors, channel by channel, in linear light. |
| `Multiply` | method | `static Color Multiply(Color color, float coefficient)` | Multiplies every linear channel by `coefficient`. |
| `Clamp` | method | `void Clamp()` | Forces every linear channel into the range 0 to 1. |
| `AreClose` | method | `static bool AreClose(Color color1, Color color2)` | Says if two colors differ only by rounding amounts. |
| `Equals` | method | `bool Equals(Color color)`<br>`bool Equals(object o)`<br>`static bool Equals(Color color1, Color color2)` | Says if two colors are the same. Compares linear channels exactly. |
| `Deconstruct` | method | `void Deconstruct(out byte A, out byte R, out byte G, out byte B)` | Splits the color, so you can write `var (a, r, g, b) = color;`. |
| `Parse` | method | `static Color Parse(string value)` | Reads `#RRGGBB`, `#AARRGGBB` or a color name. Throws `ArgumentException` for blank text, `FormatException` for bad hex and `NotSupportedException` for an unknown name. |
| `ToString` | method | `string ToString()`<br>`string ToString(IFormatProvider provider)` | Writes the color as text. |

</details>

<details>
<summary>Named colors in <code>Colors</code> and <code>Brushes</code></summary>

`Colors` has one `static Color` property for each name below. `Brushes` has a `static SolidColorBrush` property with the same name. All are read-only.

| First letter | Names |
| --- | --- |
| A | `AliceBlue`, `AntiqueWhite`, `Aqua`, `Aquamarine`, `Azure` |
| B | `Beige`, `Bisque`, `Black`, `BlanchedAlmond`, `Blue`, `BlueViolet`, `Brown`, `BurlyWood` |
| C | `CadetBlue`, `Chartreuse`, `Chocolate`, `Coral`, `CornflowerBlue`, `Cornsilk`, `Crimson`, `Cyan` |
| D | `DarkBlue`, `DarkCyan`, `DarkGoldenrod`, `DarkGray`, `DarkGreen`, `DarkKhaki`, `DarkMagenta`, `DarkOliveGreen`, `DarkOrange`, `DarkOrchid`, `DarkRed`, `DarkSalmon`, `DarkSeaGreen`, `DarkSlateBlue`, `DarkSlateGray`, `DarkTurquoise`, `DarkViolet`, `DeepPink`, `DeepSkyBlue`, `DimGray`, `DodgerBlue` |
| F | `Firebrick`, `FloralWhite`, `ForestGreen`, `Fuchsia` |
| G | `Gainsboro`, `GhostWhite`, `Gold`, `Goldenrod`, `Gray`, `Green`, `GreenYellow` |
| H, I | `Honeydew`, `HotPink`, `IndianRed`, `Indigo`, `Ivory` |
| K | `Khaki` |
| L | `Lavender`, `LavenderBlush`, `LawnGreen`, `LemonChiffon`, `LightBlue`, `LightCoral`, `LightCyan`, `LightGoldenrodYellow`, `LightGray`, `LightGreen`, `LightPink`, `LightSalmon`, `LightSeaGreen`, `LightSkyBlue`, `LightSlateGray`, `LightSteelBlue`, `LightYellow`, `Lime`, `LimeGreen`, `Linen` |
| M | `Magenta`, `Maroon`, `MediumAquamarine`, `MediumBlue`, `MediumOrchid`, `MediumPurple`, `MediumSeaGreen`, `MediumSlateBlue`, `MediumSpringGreen`, `MediumTurquoise`, `MediumVioletRed`, `MidnightBlue`, `MintCream`, `MistyRose`, `Moccasin` |
| N, O | `NavajoWhite`, `Navy`, `OldLace`, `Olive`, `OliveDrab`, `Orange`, `OrangeRed`, `Orchid` |
| P | `PaleGoldenrod`, `PaleGreen`, `PaleTurquoise`, `PaleVioletRed`, `PapayaWhip`, `PeachPuff`, `Peru`, `Pink`, `Plum`, `PowderBlue`, `Purple` |
| R | `Red`, `RosyBrown`, `RoyalBlue` |
| S | `SaddleBrown`, `Salmon`, `SandyBrown`, `SeaGreen`, `SeaShell`, `Sienna`, `Silver`, `SkyBlue`, `SlateBlue`, `SlateGray`, `Snow`, `SpringGreen`, `SteelBlue` |
| T, V | `Tan`, `Teal`, `Thistle`, `Tomato`, `Transparent`, `Turquoise`, `Violet` |
| W, Y | `Wheat`, `White`, `WhiteSmoke`, `Yellow`, `YellowGreen` |

</details>

<details>
<summary><code>ColorContext</code> members</summary>

An address used while loading an XPS package must stay inside that package, or the constructor throws `FileFormatException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ColorContext` | constructor | `ColorContext(Uri profileUri)` | Loads a profile file. Throws `ArgumentException` for a relative address, `FileNotFoundException` when it cannot find the file, `COMException` for a bad profile and `NotSupportedException` for an address kind it cannot read. The `ColorContext` constructor throws `IOException` for a `pack` resource that does not exist. |
| `ColorContext` | constructor | `ColorContext(PixelFormat pixelFormat)` | Uses the standard profile for a pixel format. Throws `NotSupportedException` for scRGB, gray and `Cmyk32` formats. |

</details>

## Brushes

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Brush` | abstract class | Is the base for every brush. | `Opacity`, `Transform`, `RelativeTransform` |
| `Brushes` | class | Gives you a ready-made solid brush for each named color. | `Red`, `White`, `Transparent` |
| `SolidColorBrush` | class | Paints with one color. | `Color`, `DeserializeFrom` (reads a brush from compiled XAML data) |
| `GradientBrush` | abstract class | Is the base for brushes that blend colors. | `GradientStops`, `SpreadMethod`, `MappingMode`, `ColorInterpolationMode` |
| `LinearGradientBrush` | class | Blends colors along a straight line. | `StartPoint`, `EndPoint` |
| `RadialGradientBrush` | class | Blends colors outward from a center. | `Center`, `GradientOrigin`, `RadiusX`, `RadiusY` |
| `GradientStop` | class | Pins one color at a position in a gradient. | `Color`, `Offset` |
| `GradientStopCollection` | class | Holds the stops of a gradient. | `Add`, `Parse` |
| `GradientSpreadMethod` | enum | Says what a gradient does past its end. | Values: `Pad`, `Reflect`, `Repeat` |
| `BrushMappingMode` | enum | Says whether brush positions are units or fractions of the area. | Values: `Absolute`, `RelativeToBoundingBox` |
| `TileBrush` | abstract class | Is the base for brushes that paint a tile that can repeat. | `Stretch`, `TileMode`, `Viewport`, `Viewbox`, `AlignmentX`, `AlignmentY`, `ViewboxUnits` and `ViewportUnits` (say whether `Viewbox` and `Viewport` are units or fractions), `GetContentBounds` (a derived brush returns the size of its content) |
| `ImageBrush` | class | Paints with a picture. | `ImageSource` |
| `DrawingBrush` | class | Paints with a drawing. | `Drawing` |
| `VisualBrush` | class | Paints with a live copy of another element. | `Visual`, `AutoLayoutContent` |
| `BitmapCacheBrush` | class | Paints with a stored picture of an element. | `Target`, `BitmapCache`, `AutoLayoutContent` |
| `TileMode` | enum | Says how tiles repeat. | Values: `None`, `FlipX`, `FlipY`, `FlipXY`, `Tile` |
| `Stretch` | enum | Says how content fills its space. | Values: `None`, `Fill`, `Uniform`, `UniformToFill` |
| `AlignmentX` | enum | Places content left to right. | Values: `Left`, `Center`, `Right` |
| `AlignmentY` | enum | Places content top to bottom. | Values: `Top`, `Center`, `Bottom` |

> [!IMPORTANT]
> **Limit: tile brushes on the `Portable` backend.** `ImageBrush` accepts only bitmaps and `DrawingImage` sources. See [Brushes and pens](../graphics/brushes.md#limits).

<details>
<summary><code>Brush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Opacity` | property | `double` | How solid the paint is. Default 1. Throws `ArgumentOutOfRangeException` for a value outside 0 to 1, or one that is not finite. |
| `RelativeTransform` | property | `Transform` | A transform applied relative to the painted area. The default is `Transform.Identity` (no change). |

</details>

<details>
<summary><code>SolidColorBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DeserializeFrom` | method | `static object DeserializeFrom(BinaryReader reader)` | Reads a brush from compiled XAML data. Throws `Exception` for data that is not a brush. |

</details>

<details>
<summary><code>GradientBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ColorInterpolationMode` | property | `ColorInterpolationMode` | How colors mix. The default is `SRgbLinearInterpolation`. |
| `MappingMode` | property | `BrushMappingMode` | What the brush positions measure. The default is `RelativeToBoundingBox`. |
| `SpreadMethod` | property | `GradientSpreadMethod` | What happens past the ends. The default is `Pad`. |
| `GradientStop.Color` | property | `Color` | The color of one stop. The default is `Transparent`. |
| `GradientStop.Offset` | property | `double` | Where the stop sits. The default is `0`. |

</details>

<details>
<summary><code>LinearGradientBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartPoint` | property | `Point` | Where the gradient starts. The default is `0,0`. |
| `EndPoint` | property | `Point` | Where the gradient ends. The default is `1,1`. |

</details>

<details>
<summary><code>RadialGradientBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Center` | property | `Point` | The center of the outer circle. The default is `0.5,0.5`. |
| `GradientOrigin` | property | `Point` | The point where the colors start. The default is `0.5,0.5`. |
| `RadiusX` | property | `double` | The horizontal radius. The default is `0.5`. |
| `RadiusY` | property | `double` | The vertical radius. The default is `0.5`. |

</details>

<details>
<summary><code>TileBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Stretch` | property | `Stretch` | How the content fills a tile. The default is `Fill`. |
| `TileMode` | property | `TileMode` | How tiles repeat. The default is `None`. |
| `AlignmentX` | property | `AlignmentX` | Horizontal placement. The default is `Center`. |
| `AlignmentY` | property | `AlignmentY` | Vertical placement. The default is `Center`. |
| `Viewbox` | property | `Rect` | The part of the content to use. The default is `0,0,1,1`. |
| `Viewport` | property | `Rect` | Where one tile goes. The default is `0,0,1,1`. |
| `ViewboxUnits` | property | `BrushMappingMode` | What `Viewbox` measures. The default is `RelativeToBoundingBox`. |
| `ViewportUnits` | property | `BrushMappingMode` | What `Viewport` measures. The default is `RelativeToBoundingBox`. |

</details>

<details>
<summary><code>ImageBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ImageSource` | property | `ImageSource` | The picture to paint. The default is `null`. |

</details>

<details>
<summary><code>DrawingBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Drawing` | property | `Drawing` | The drawing to paint. The default is `null`. |

</details>

<details>
<summary><code>VisualBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AutoLayoutContent` | property | `bool` | Lays out an element that is not shown before painting it. The default is `true`. |

</details>

<details>
<summary><code>BitmapCacheBrush</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Target` | property | `Visual` | The element to paint. The default is `null`. |
| `BitmapCache` | property | `BitmapCache` | The cache settings. The default is `null`. |
| `AutoLayoutContent` | property | `bool` | Lays out an element that is not shown before painting it. The default is `true`. |

</details>

## Pens and dashes

A pen is an object that says how to draw a line. It joins a brush with a thickness, dashes and line ends.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Pen` | class | Describes an outline. | `Brush`, `Thickness`, `DashStyle`, `LineJoin`, `MiterLimit`, `StartLineCap`, `EndLineCap`, `DashCap` (the shape of each dash end) |
| `DashStyle` | class | Describes a dash pattern. | `Dashes`, `Offset` |
| `DashStyles` | class | Gives you ready-made patterns. | `Solid`, `Dash`, `Dot`, `DashDot`, `DashDotDot` |
| `PenLineCap` | enum | Shapes the two ends of a line. | Values: `Flat`, `Square`, `Round`, `Triangle` |
| `PenDashCap` | enum | Shapes the ends of each dash. | Values: `Flat`, `Round`, `Triangle` |
| `PenLineJoin` | enum | Shapes a corner where two segments meet. | Values: `Miter`, `Bevel`, `Round` |

<details>
<summary><code>Pen</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Thickness` | property | `double` | The line width. The default is `1`. |
| `DashStyle` | property | `DashStyle` | The dash pattern. The default is `DashStyles.Solid`. |
| `LineJoin` | property | `PenLineJoin` | The corner shape. The default is `Miter`. |
| `MiterLimit` | property | `double` | Limits how far a sharp corner sticks out. The default is `10`. |
| `StartLineCap` | property | `PenLineCap` | The shape of the start. The default is `Flat`. |
| `EndLineCap` | property | `PenLineCap` | The shape of the end. The default is `Flat`. |
| `DashCap` | property | `PenLineCap` | The shape of dash ends. The default is `Square`. |
| `DashStyle.Offset` | property | `double` | Where the dash pattern starts. The default is `0`. |

</details>

## Geometry

These types describe a [geometry](../graphics/geometry.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Geometry` | abstract class | Is the base for every outline. | `Bounds`, `Parse`, `Combine`, `FillContains`, `StrokeContains`, `GetArea`, `GetRenderBounds` (the area covered when stroked with a pen), `StrokeContainsWithDetail` (how a stroke overlaps another shape), `MayHaveCurves`, `StandardFlatteningTolerance` (the default curve accuracy) `Combine` throws `ArgumentOutOfRangeException` for an unknown `GeometryCombineMode`. |
| `LineGeometry` | class | Is one straight line. | `StartPoint`, `EndPoint` |
| `RectangleGeometry` | class | Is a rectangle with optional round corners. | `Rect`, `RadiusX`, `RadiusY` |
| `EllipseGeometry` | class | Is a circle or oval. | `Center`, `RadiusX`, `RadiusY` |
| `PathGeometry` | class | Is a set of figures made of lines and curves. | `Figures`, `FillRule`, `AddGeometry`, `GetPointAtFractionLength` |
| `StreamGeometry` | class | Is a compact outline that you write once in code. | `Open`, `Clear`, `FillRule` |
| `StreamGeometryContext` | abstract class | Writes the figures of a `StreamGeometry`. | `BeginFigure`, `LineTo`, `ArcTo`, `BezierTo`, `Close`, `PolyLineTo`, `PolyBezierTo`, `PolyQuadraticBezierTo` (add many segments in one call) |
| `GeometryGroup` | class | Draws several geometries together. | `Children`, `FillRule` |
| `CombinedGeometry` | class | Joins two geometries with a set operation. | `Geometry1`, `Geometry2`, `GeometryCombineMode` |
| `GeometryCombineMode` | enum | Chooses the set operation. | Values: `Union`, `Intersect`, `Xor`, `Exclude` |
| `GeometryCollection` | class | Holds geometries. | `Add` |
| `FillRule` | enum | Says which areas count as inside. | Values: `EvenOdd`, `Nonzero` |
| `ToleranceType` | enum | Says whether a curve tolerance is in units or a fraction of size. | Values: `Absolute`, `Relative` |
| `IntersectionDetail` | enum | Says how two geometries overlap. | Values: `NotCalculated`, `Empty`, `FullyInside`, `FullyContains`, `Intersects` |

<details>
<summary><code>LineGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartPoint` | property | `Point` | The first end. The default is `0,0`. |
| `EndPoint` | property | `Point` | The second end. The default is `0,0`. |

</details>

<details>
<summary><code>RectangleGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RadiusX` | property | `double` | Corner rounding across. The default is `0`. |
| `RadiusY` | property | `double` | Corner rounding down. The default is `0`. |

</details>

<details>
<summary><code>EllipseGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `EllipseGeometry` | constructor | `EllipseGeometry(Rect rect)` | Fits the ellipse in a rectangle. Throws `ArgumentException` for `Rect.Empty`. |
| `Center` | property | `Point` | The middle. The default is `0,0`. |
| `RadiusX` | property | `double` | The horizontal radius. The default is `0`. |
| `RadiusY` | property | `double` | The vertical radius. The default is `0`. |

</details>

<details>
<summary><code>PathGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FillRule` | property | `FillRule` | What counts as inside. The default is `EvenOdd`. |
| `GetPointAtFractionLength` | method | `void GetPointAtFractionLength(double progress, out Point point, out Point tangent)` | Finds the point and direction part way along the path. Throws `ArgumentOutOfRangeException` when `progress` is not finite. |

</details>

<details>
<summary><code>StreamGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FillRule` | property | `FillRule` | What counts as inside. The default is `EvenOdd`. |

</details>

<details>
<summary><code>GeometryGroup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FillRule` | property | `FillRule` | What counts as inside. The default is `EvenOdd`. |

</details>

<details>
<summary><code>CombinedGeometry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Geometry1` | property | `Geometry` | The first shape. The default is `Geometry.Empty`. |
| `Geometry2` | property | `Geometry` | The second shape. The default is `Geometry.Empty`. |
| `GeometryCombineMode` | property | `GeometryCombineMode` | The set operation. The default is `Union`. |

</details>

### Path pieces

A figure is one connected run of segments. A segment is one line or curve.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PathFigure` | class | Is one figure in a path. | `StartPoint`, `Segments`, `IsClosed`, `IsFilled`, `GetFlattenedPathFigure` (a copy made only of straight lines), `MayHaveCurves` |
| `PathFigureCollection` | class | Holds the figures of a path. | `Add`, `Parse` |
| `PathSegment` | abstract class | Is the base for segments. | `IsStroked`, `IsSmoothJoin` |
| `PathSegmentCollection` | class | Holds segments. | `Add` |
| `LineSegment` | class | Draws a straight line to a point. | `Point` |
| `PolyLineSegment` | class | Draws several straight lines. | `Points` |
| `ArcSegment` | class | Draws part of an ellipse. | `Point`, `Size`, `RotationAngle`, `IsLargeArc`, `SweepDirection` |
| `BezierSegment` | class | Draws a curve with two control points. | `Point1`, `Point2`, `Point3` |
| `PolyBezierSegment` | class | Draws several such curves. | `Points` |
| `QuadraticBezierSegment` | class | Draws a curve with one control point. | `Point1`, `Point2` |
| `PolyQuadraticBezierSegment` | class | Draws several one-control-point curves. | `Points` |
| `SweepDirection` | enum | Says which way an arc turns. | Values: `Counterclockwise`, `Clockwise` |

<details>
<summary><code>PathFigure</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartPoint` | property | `Point` | Where the figure starts. The default is `0,0`. |
| `IsClosed` | property | `bool` | Joins the end to the start. The default is `false`. |
| `IsFilled` | property | `bool` | Includes the figure in the fill. The default is `true`. |
| `GetFlattenedPathFigure` | method | `PathFigure GetFlattenedPathFigure()`<br>`PathFigure GetFlattenedPathFigure(double tolerance, ToleranceType type)` | Returns a copy made of straight lines. Throws `InvalidOperationException` if flattening gives more than one figure. |

</details>

<details>
<summary><code>PathSegment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsStroked` | property | `bool` | Draws the segment with the pen. The default is `true`. |
| `IsSmoothJoin` | property | `bool` | Treats the join as smooth. The default is `false`. |

</details>

<details>
<summary><code>LineSegment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Point` | property | `Point` | Where the line ends. The default is `0,0`. |

</details>

<details>
<summary><code>ArcSegment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Point` | property | `Point` | Where the arc ends. The default is `0,0`. |
| `Size` | property | `Size` | The two radii. The default is `0,0`. |
| `RotationAngle` | property | `double` | Turns the ellipse, in degrees. The default is `0`. |
| `IsLargeArc` | property | `bool` | Takes the longer way round. The default is `false`. |
| `SweepDirection` | property | `SweepDirection` | Which way the arc turns. The default is `Counterclockwise`. |

</details>

<details>
<summary><code>BezierSegment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Point1` | property | `Point` | The first control point. The default is `0,0`. |
| `Point2` | property | `Point` | The second control point. The default is `0,0`. |
| `Point3` | property | `Point` | Where the curve ends. The default is `0,0`. |

</details>

<details>
<summary><code>QuadraticBezierSegment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Point1` | property | `Point` | The control point. The default is `0,0`. |
| `Point2` | property | `Point` | Where the curve ends. The default is `0,0`. |

</details>

## Transforms

A transform moves, resizes, rotates or slants something. See [Transforms](../graphics/transforms.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `GeneralTransform` | abstract class | Maps points from one space to another. | `Transform`, `TransformBounds`, `TryTransform`, `Inverse` |
| `Transform` | abstract class | Is a transform that a matrix can express. | `Value`, `Identity`, `Parse` |
| `TranslateTransform` | class | Moves. | `X`, `Y` |
| `ScaleTransform` | class | Resizes. | `ScaleX`, `ScaleY`, `CenterX`, `CenterY` |
| `RotateTransform` | class | Turns. | `Angle`, `CenterX`, `CenterY` |
| `SkewTransform` | class | Slants. | `AngleX`, `AngleY`, `CenterX`, `CenterY` |
| `MatrixTransform` | class | Applies a matrix you supply. | `Matrix` |
| `TransformGroup` | class | Applies several transforms in order. | `Children` |
| `GeneralTransformGroup` | class | Applies several general transforms in order. | `Children` |
| `TransformCollection` | class | Holds transforms. | `Add` |
| `GeneralTransformCollection` | class | Holds general transforms. | `Add` |
| `Matrix` | struct | Holds the six numbers of a 2D transform. A matrix is a grid of numbers. | `Identity`, `Translate`, `Scale`, `Rotate`, `Invert`, `Transform` |

`GeneralTransform.Transform` throws `InvalidOperationException` when the point cannot be transformed. `TryTransform` returns `false` instead.

<details>
<summary><code>RotateTransform</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Angle` | property | `double` | The turn in degrees. The default is `0`. |
| `CenterX` | property | `double` | The center across. The default is `0`. |
| `CenterY` | property | `double` | The center down. The default is `0`. |

</details>

<details>
<summary><code>ScaleTransform</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ScaleX` | property | `double` | The width factor. The default is `1`. |
| `ScaleY` | property | `double` | The height factor. The default is `1`. |
| `CenterX` | property | `double` | The center across. The default is `0`. |
| `CenterY` | property | `double` | The center down. The default is `0`. |

</details>

<details>
<summary><code>SkewTransform</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AngleX` | property | `double` | The slant across, in degrees. The default is `0`. |
| `AngleY` | property | `double` | The slant down, in degrees. The default is `0`. |
| `CenterX` | property | `double` | The center across. The default is `0`. |
| `CenterY` | property | `double` | The center down. The default is `0`. |

</details>

<details>
<summary><code>MatrixTransform</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Matrix` | property | `Matrix` | The matrix to apply. The default is `Matrix.Identity` (no change). |

</details>

`Matrix` lives in the `RPF.WindowsBase` assembly.

<details>
<summary><code>Matrix</code> members</summary>

The `Prepend` forms apply the change before the transform already in the matrix. The other forms apply it after.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `M11`, `M12`, `M21`, `M22`, `OffsetX`, `OffsetY` | property | `double` | The six numbers. A new matrix is the identity. |
| `Identity`, `SetIdentity`, `IsIdentity` | property, method | `Identity`: `static Matrix` (read-only)<br>`void SetIdentity()`<br>`IsIdentity`: `bool` (read-only) | The matrix that changes nothing, a reset to it and a test for it. |
| `Determinant`, `HasInverse` | property | `Determinant`: `double` (read-only)<br>`HasInverse`: `bool` (read-only) | Test whether the transform can be undone. |
| `Invert` | method | `void Invert()` | Undoes the transform. Throws `InvalidOperationException` when the determinant is near 0. |
| `Append`, `Prepend`, `Multiply` | method | `void Append(Matrix matrix)`<br>`void Prepend(Matrix matrix)`<br>`static Matrix Multiply(Matrix trans1, Matrix trans2)` | Combine two matrices. |
| `Translate`, `TranslatePrepend` | method | `void Translate(double offsetX, double offsetY)`<br>`void TranslatePrepend(double offsetX, double offsetY)` | Add a move. |
| `Scale`, `ScalePrepend`, `ScaleAt`, `ScaleAtPrepend` | method | `void Scale(double scaleX, double scaleY)`<br>`void ScalePrepend(double scaleX, double scaleY)`<br>`void ScaleAt(double scaleX, double scaleY, double centerX, double centerY)`<br>`void ScaleAtPrepend(double scaleX, double scaleY, double centerX, double centerY)` | Add a resize, around the origin or a point. |
| `Rotate`, `RotatePrepend`, `RotateAt`, `RotateAtPrepend` | method | `void Rotate(double angle)`<br>`void RotatePrepend(double angle)`<br>`void RotateAt(double angle, double centerX, double centerY)`<br>`void RotateAtPrepend(double angle, double centerX, double centerY)` | Add a turn in degrees, around the origin or a point. |
| `Skew`, `SkewPrepend` | method | `void Skew(double skewX, double skewY)`<br>`void SkewPrepend(double skewX, double skewY)` | Add a slant in degrees. |
| `Transform` | method | `Point Transform(Point point)`<br>`void Transform(Point[] points)`<br>`Vector Transform(Vector vector)`<br>`void Transform(Vector[] vectors)` | Applies the matrix to points or vectors. |
| `Equals` | method | `bool Equals(Matrix value)`<br>`bool Equals(object o)`<br>`static bool Equals(Matrix matrix1, Matrix matrix2)` | Says if two matrices hold the same numbers. |
| `Parse` | method | `static Matrix Parse(string source)` | Reads a matrix from text. |
| `ToString` | method | `string ToString()`<br>`string ToString(IFormatProvider provider)` | Writes the matrix as text. |

</details>

## Pictures and pixel formats

An image source is anything that `Image` or `ImageBrush` can show. Bitmaps have their own [reference page](system-windows-media-imaging.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ImageSource` | abstract class | Is the base for every picture. | `Width`, `Height`, `Metadata`, `PixelsToDIPs` (protected, converts pixels to device-independent units) |
| `DrawingImage` | class | Shows a drawing as a picture. | `Drawing` |
| `ImageMetadata` | abstract class | Is the base for information stored beside a picture. | None of its own |
| `PixelFormat` | struct | Says how many bits a pixel uses and what they mean. | `BitsPerPixel`, `Masks` |
| `PixelFormats` | class | Gives you the known pixel formats. | `Default`, `Indexed1`, `Indexed2`, `Indexed4`, `Indexed8`, `BlackWhite`, `Gray2`, `Gray4`, `Gray8`, `Gray16`, `Gray32Float`, `Bgr555`, `Bgr565`, `Bgr24`, `Rgb24`, `Bgr101010`, `Bgr32`, `Bgra32`, `Pbgra32`, `Rgb48`, `Rgba64`, `Prgba64`, `Rgba128Float`, `Prgba128Float`, `Rgb128Float`, `Cmyk32` |
| `PixelFormatChannelMask` | struct | Says which bits of a pixel belong to one color channel. | `Mask` |

<details>
<summary><code>DrawingImage</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Drawing` | property | `Drawing` | The drawing to show. The default is `null`. |

</details>

## Drawings

A drawing records what to draw. It does not appear until you use it. See [Drawings and visuals](../graphics/drawings-and-visuals.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Drawing` | abstract class | Is the base for stored drawings. | `Bounds` |
| `GeometryDrawing` | class | Draws a geometry with a brush and pen. | `Geometry`, `Brush`, `Pen` |
| `ImageDrawing` | class | Draws a picture in a rectangle. | `ImageSource`, `Rect` |
| `GlyphRunDrawing` | class | Draws a row of letter shapes. | `GlyphRun`, `ForegroundBrush` |
| `VideoDrawing` | class | Draws video from a player. | `Player`, `Rect` |
| `DrawingGroup` | class | Groups drawings with a shared transform, clip and opacity. | `Children`, `Open`, `Append`, `Opacity`, `ClipGeometry` (hides everything outside this shape), `Transform`, `OpacityMask` |
| `DrawingCollection` | class | Holds drawings. | `Add` |
| `DrawingContext` | abstract class | Accepts drawing commands, for example in `OnRender`. | `DrawRectangle`, `DrawText`, `DrawImage`, `PushTransform`, `Pop`, `DrawGlyphRun`, `PushOpacityMask`, `PushGuidelineSet` (lines up edges with whole pixels until `Pop`), `VerifyApiNonstructuralChange` (protected, throws `InvalidOperationException` on the wrong thread) |

<details>
<summary><code>GeometryDrawing</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Pen` | property | `Pen` | The outline. The default is `null`. |

</details>

<details>
<summary><code>ImageDrawing</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ImageSource` | property | `ImageSource` | The picture. The default is `null`. |

</details>

<details>
<summary><code>GlyphRunDrawing</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GlyphRun` | property | `GlyphRun` | The glyphs. The default is `null`. |
| `ForegroundBrush` | property | `Brush` | The paint. The default is `null`. |

</details>

<details>
<summary><code>VideoDrawing</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Player` | property | `MediaPlayer` | The player that supplies the picture. The default is `null`. |

</details>

<details>
<summary><code>DrawingGroup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Append` | method | `DrawingContext Append()` | Adds drawing to the existing children. Throws `InvalidOperationException` if the group is already open, or on close if `Children` is `null` or frozen. On close, `Append` also throws `NotSupportedException` for a command with no `Drawing` form, such as `DrawVisual`. |
| `ClipGeometry` | property | `Geometry` | The clip shape. The default is `null`. |
| `GuidelineSet` | property | `GuidelineSet` | Pixel snapping lines. The default is `null`. |
| `BitmapEffect` | property | `BitmapEffect` | Obsolete effect that does nothing. The default is `null`. |
| `BitmapEffectInput` | property | `BitmapEffectInput` | Obsolete input for that effect. The default is `null`. |
| `OpacityMask` | property | `Brush` | Makes parts see-through. The default is `null`. |

</details>

> [!IMPORTANT]
> **Limit: `DrawingContext.PushEffect` does nothing.** It belongs to the obsolete bitmap effects. Set the `Effect` property instead. See [Effects](system-windows-media-effects.md).

## Visuals and hit testing

These types draw and find a [visual](../graphics/drawings-and-visuals.md). That page also explains hit testing.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Visual` | abstract class | Is the base for everything that draws. | `TransformToVisual`, `PointToScreen`, `IsAncestorOf`, `InvalidateVisual` |
| `ContainerVisual` | class | Is a visual that holds child visuals. | `Children`, `Transform`, `Clip`, `Opacity`, `Effect` |
| `DrawingVisual` | class | Is a light visual that you draw once, with no layout or input. | `RenderOpen`, `Drawing` |
| `VisualCollection` | class | Holds the child visuals of your own element. | `Add`, `Remove`, `Count`, `RemoveRange`, `Capacity` (space reserved for children), indexer (throws `ArgumentOutOfRangeException` for a bad index) |
| `VisualTreeHelper` | class | Walks and inspects the tree of visuals. | `GetParent`, `GetChild`, `GetChildrenCount`, `HitTest`, `GetDpi` |
| `HostVisual` | class | Is a placeholder for visuals owned by another thread. | None of its own |
| `VisualTarget` | class | Connects a visual tree to a `HostVisual`. | `RootVisual`, `Dispose` |
| `CompositionTarget` | abstract class | Represents the surface that visuals draw onto. | `Rendering` event, `RootVisual`, `TransformToDevice`, `TransformFromDevice` |
| `RenderingEventArgs` | class | Carries the time of the next frame. | `RenderingTime` |
| `HitTestParameters` | abstract class | Is the base for what you hit test with. | None of its own |
| `PointHitTestParameters` | class | Hit tests with a point. | `HitPoint` |
| `GeometryHitTestParameters` | class | Hit tests with an area. | `HitGeometry` |
| `HitTestResult` | abstract class | Is the base for what was found. | `VisualHit` |
| `PointHitTestResult` | class | Is the result for a point. | `PointHit` |
| `GeometryHitTestResult` | class | Is the result for an area. | `IntersectionDetail` |
| `AdornerHitTestResult` | class | Is the result when the point hits an adorner, which is a decoration drawn on top of an element. | `Adorner` |
| `HitTestFilterCallback` | delegate | Takes a candidate object and returns how to continue. | Returns `HitTestFilterBehavior` |
| `HitTestResultCallback` | delegate | Takes one hit result and says whether to go on. | Returns `HitTestResultBehavior` |
| `HitTestFilterBehavior` | enum | Skips parts of the tree. | Values: `ContinueSkipSelfAndChildren`, `ContinueSkipChildren`, `ContinueSkipSelf`, `Continue`, `Stop` |
| `HitTestResultBehavior` | enum | Stops or continues a search. | Values: `Stop`, `Continue` |

<details>
<summary><code>Visual</code> members</summary>

Members marked protected are for classes that derive from `Visual`. Changes must run on the UI thread, or they throw `InvalidOperationException`.

While RPF is computing bounds, changing a visual throws `InvalidOperationException`: this covers `VisualOffset`, `VisualOpacity`, `VisualOpacityMask`, `VisualClip`, `VisualScrollableAreaClip`, `VisualEffect`, `VisualCacheMode`, `VisualBitmapEffect`, `VisualBitmapEffectInput`, `VisualBitmapScalingMode`, `VisualEdgeMode`, `VisualClearTypeHint`, `VisualTextRenderingMode`, `VisualTextHintingMode`, `VisualXSnappingGuidelines` and `VisualYSnappingGuidelines`. Code of yours can run during that step, for example in a custom `Freezable`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TransformToAncestor`, `TransformToDescendant`, `TransformToVisual` | method | `GeneralTransform2DTo3D TransformToAncestor(Visual3D ancestor)`<br>`GeneralTransform TransformToAncestor(Visual ancestor)`<br>`GeneralTransform TransformToDescendant(Visual descendant)`<br>`GeneralTransform TransformToVisual(Visual visual)` | Return a transform that maps points to another visual. Throw `ArgumentNullException` for `null`, and `ArgumentException` or `InvalidOperationException` when the two are not related or the transform cannot be reversed. |
| `PointToScreen`, `PointFromScreen` | method | `Point PointToScreen(Point point)`<br>`Point PointFromScreen(Point point)` | Convert between this visual and the screen. `PointFromScreen` throws `InvalidOperationException` if the transform cannot be reversed. Limit: where the system hides window positions, such as Wayland, the result is relative to the window. |
| `IsAncestorOf`, `IsDescendantOf` | method | `bool IsAncestorOf(DependencyObject descendant)`<br>`bool IsDescendantOf(DependencyObject ancestor)` | Say if one object is above or below another. Throw `ArgumentNullException` for `null` and `ArgumentException` for an object that is not a visual. |
| `FindCommonVisualAncestor` | method | `DependencyObject FindCommonVisualAncestor(DependencyObject otherVisual)` | Returns the nearest parent that two objects share. Throws the same exceptions as `IsAncestorOf`. |
| `InvalidateVisual` | method | `void InvalidateVisual()` | Asks RPF to draw the visual again. |
| `Invalidated` | event | `EventHandler?` | RPF addition. Fires when the visual or a child needs to be drawn again. |
| `Bounds` | property | `Rect` (read-only) | RPF addition. The rectangle the visual was given. |
| `VisualChildren`, `DrawingChildren` | property | `IReadOnlyList<Visual>` (read-only) | RPF additions. The child visuals, and the children that are drawn. |
| `RenderDrawing` | method | `void RenderDrawing(DrawingContext context)` | RPF addition. Draws content into a context. The base version draws nothing. Throws `ArgumentNullException` for `null`. |
| `VisualChildrenCount`, `GetVisualChild` | protected property, protected method | `VisualChildrenCount`: `int` (read-only)<br>`Visual GetVisualChild(int index)` | Report how many visual children there are and return each one. Override both. |
| `AddVisualChild`, `RemoveVisualChild` | protected method | `void AddVisualChild(Visual? child)`<br>`void RemoveVisualChild(Visual? child)` | Link or unlink a child that you store yourself. `null` does nothing. `AddVisualChild` throws `InvalidOperationException` for a child that has a parent or would form a loop. |
| `AttachVisual`, `DetachVisual`, `MoveVisualChild` | protected method | `void AttachVisual(Visual child)`<br>`void AttachVisual(Visual child, int index)`<br>`void DetachVisual(Visual child)`<br>`void MoveVisualChild(Visual child, int index)` | RPF additions. Add, remove or reorder a child in the list `Visual` keeps. Throw `ArgumentNullException`, `ArgumentOutOfRangeException` for a bad index and `InvalidOperationException` for a child with another parent. |
| `VisualParent` | protected property | `DependencyObject?` (read-only) | The parent in the visual tree, or `null`. |
| `VisualTransform`, `VisualOffset` | protected property | `VisualTransform`: `Transform`<br>`VisualOffset`: `Vector` | Move, scale or turn the visual and its children. Default no change. |
| `VisualClip`, `VisualScrollableAreaClip` | protected property | `VisualClip`: `Geometry`<br>`VisualScrollableAreaClip`: `Rect?` | Hide what falls outside a shape or scroll area. Default `null`. `VisualClip` throws `ArgumentException` for an object owned by another thread. |
| `VisualOpacity`, `VisualOpacityMask` | protected property | `VisualOpacity`: `double`<br>`VisualOpacityMask`: `Brush` | Make the visual see-through. Opacity defaults to 1 and the mask to `null`. The mask throws `ArgumentException` for a brush owned by another thread. |
| `VisualEffect` | protected property | `Effect` | The effect, such as a blur. Default `null`. Setting `VisualEffect` after a bitmap effect throws `Exception`. |
| `VisualCacheMode` | protected property | `CacheMode` | Stores the drawn result for reuse. Default `null`. |
| `VisualXSnappingGuidelines`, `VisualYSnappingGuidelines` | protected property | `DoubleCollection` | Edge positions to line up with whole pixels. |
| `VisualBitmapScalingMode`, `VisualEdgeMode` | protected property | `VisualBitmapScalingMode`: `BitmapScalingMode`<br>`VisualEdgeMode`: `EdgeMode` | Quality of resized pictures and edge smoothing. Default `Unspecified`. |
| `VisualClearTypeHint`, `VisualTextRenderingMode`, `VisualTextHintingMode` | protected property | `VisualClearTypeHint`: `ClearTypeHint`<br>`VisualTextRenderingMode`: `TextRenderingMode`<br>`VisualTextHintingMode`: `TextHintingMode` | Quality settings for text. |
| `VisualBitmapEffect`, `VisualBitmapEffectInput` | protected property | `VisualBitmapEffect`: `BitmapEffect`<br>`VisualBitmapEffectInput`: `BitmapEffectInput` | Limit: obsolete bitmap effects. They change nothing on screen. Setting `VisualBitmapEffect` or `VisualBitmapEffectInput` on a visual with an `Effect` throws `Exception`. |
| `HitTestCore` | protected method | `GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)`<br>`HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)` | Override it to change what counts as a hit. Throws `ArgumentNullException` for `null`. The base `HitTestCore` throws `InvalidOperationException` while RPF is computing bounds. |

</details>

<details>
<summary><code>ContainerVisual</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Children` | property | `VisualCollection` (read-only) | The child visuals. |
| `Parent` | property | `DependencyObject` (read-only) | The object that holds this visual, or `null`. |
| `Transform`, `Offset` | property | `Transform`: `Transform`<br>`Offset`: `Vector` | Move, scale or turn the content. |
| `Clip`, `Opacity`, `OpacityMask` | property | `Clip`: `Geometry`<br>`Opacity`: `double`<br>`OpacityMask`: `Brush` | Hide parts or make the content see-through. Opacity defaults to 1. |
| `Effect`, `CacheMode` | property | `Effect`: `Effect`<br>`CacheMode`: `CacheMode` | Apply an effect or store the drawn result. Default `null`. |
| `BitmapEffect`, `BitmapEffectInput` | property | `BitmapEffect`: `BitmapEffect`<br>`BitmapEffectInput`: `BitmapEffectInput` | Limit: obsolete bitmap effects. They change nothing on screen. |
| `XSnappingGuidelines`, `YSnappingGuidelines` | property | `DoubleCollection` | Edge positions to line up with whole pixels. |
| `ContentBounds`, `DescendantBounds` | property | `Rect` (read-only) | The area covered by this visual's own drawing, or by its children. `ContentBounds` and `DescendantBounds` throw `InvalidOperationException` while RPF is computing bounds. |
| `VisualChildrenCount`, `GetVisualChild` | protected property, protected method | `VisualChildrenCount`: `int` (read-only)<br>`Visual GetVisualChild(int index)` | The number of children and each child. Sealed here. |
| `HitTest` | method | `HitTestResult HitTest(Point point)`<br>`void HitTest(HitTestFilterCallback filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters)` | Finds what is under a point or area. `HitTest` throws `ArgumentOutOfRangeException` when your filter callback returns an unknown value for a 3D item in a child `Viewport3DVisual`. |

</details>

<details>
<summary><code>DrawingVisual</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Drawing` | property | `DrawingGroup` (read-only) | What the visual drew, or `null` when nothing was drawn. `Drawing` throws `InvalidOperationException` on a thread that does not own the visual. |

</details>

<details>
<summary><code>VisualTreeHelper</code> members</summary>

Every method throws `ArgumentNullException` when the object you pass is `null`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetParent`, `GetChild`, `GetChildrenCount` | method | `static DependencyObject? GetParent(DependencyObject reference)`<br>`static DependencyObject GetChild(DependencyObject reference, int childIndex)`<br>`static int GetChildrenCount(DependencyObject reference)` | Walk the visual tree. `GetChild` throws `ArgumentOutOfRangeException` for a bad index. |
| `HitTest` | method | `static HitTestResult? HitTest(Visual reference, Point point)`<br>`static void HitTest(Visual3D reference, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters3D hitTestParameters)`<br>`static void HitTest(Visual reference, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters)` | Finds what is under a point or area. Throws `NotSupportedException` for hit test parameters of another kind. `HitTest` throws `InvalidOperationException` while RPF is computing bounds. The 3D form of `HitTest` throws `ArgumentOutOfRangeException` when your callback returns an unknown value. The 2D form throws it too, when your filter callback returns an unknown value for a 3D item in a child `Viewport3DVisual`. |
| `GetContentBounds`, `GetDescendantBounds` | method | `static Rect3D GetContentBounds(Visual3D reference)`<br>`static Rect GetContentBounds(Visual reference)`<br>`static Rect3D GetDescendantBounds(Visual3D reference)`<br>`static Rect GetDescendantBounds(Visual reference)` | The area covered by a visual's own drawing, or with its children. A 3D item with no model gives an empty box. `GetContentBounds` and `GetDescendantBounds` throw `InvalidOperationException` while RPF is computing bounds. `GetDescendantBounds` throws `NotSupportedException` for a tree more than 128 visuals deep. `GetContentBounds` throws `NotSupportedException` when drawing commands embed visuals that deeply. |
| `GetDrawing` | method | `static DrawingGroup GetDrawing(Visual reference)` | Returns what a `DrawingVisual` or element drew. Returns `null` for other visuals or when nothing was drawn. `GetDrawing` throws `NotSupportedException` for a command with no `Drawing` form, such as `DrawVisual` or the `DrawText` that takes a `string`. `GetDrawing` throws `InvalidOperationException` on a thread that does not own the visual. |
| `GetDpi`, `SetRootDpi` | method | `static DpiScale GetDpi(Visual visual)`<br>`static void SetRootDpi(Visual visual, DpiScale dpiInfo)` | Read the screen scale from the root visual, or set it there. |
| `GetTransform`, `GetOffset` | method | `static Transform GetTransform(Visual reference)`<br>`static Vector GetOffset(Visual reference)` | Read how the visual is moved, scaled or turned. |
| `GetClip`, `GetOpacity`, `GetOpacityMask` | method | `static Geometry GetClip(Visual reference)`<br>`static double GetOpacity(Visual reference)`<br>`static Brush GetOpacityMask(Visual reference)` | Read the clip and see-through settings. |
| `GetEffect`, `GetCacheMode` | method | `static Effect GetEffect(Visual reference)`<br>`static CacheMode GetCacheMode(Visual reference)` | Read the effect and caching settings. |
| `GetBitmapEffect`, `GetBitmapEffectInput` | method | `static BitmapEffect GetBitmapEffect(Visual reference)`<br>`static BitmapEffectInput GetBitmapEffectInput(Visual reference)` | Read the obsolete bitmap effect settings, which change nothing. |
| `GetXSnappingGuidelines`, `GetYSnappingGuidelines` | method | `static DoubleCollection GetXSnappingGuidelines(Visual reference)`<br>`static DoubleCollection GetYSnappingGuidelines(Visual reference)` | Read the pixel snapping lines. |
| `GetEdgeMode` | method | `static EdgeMode GetEdgeMode(Visual reference)` | Reads the edge smoothing setting. |

</details>

<details>
<summary><code>VisualCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Insert` | method | `void Insert(int index, Visual visual)` | Adds a child at a position. Throws `ArgumentException` if the child already has a parent, and `ArgumentOutOfRangeException` for a bad index. |
| `RemoveAt` | method | `void RemoveAt(int index)` | Removes by position. Throws `ArgumentOutOfRangeException` for a bad index. |
| `CopyTo` | method | `void CopyTo(Visual[] array, int index)`<br>`void CopyTo(Array array, int index)` | Copies the children out. Throws `ArgumentException` for an array with more than one dimension, and `ArgumentOutOfRangeException` for a negative index or too little room. |

</details>

> [!IMPORTANT]
> **Limit: `HostVisual` and `VisualTarget` do not draw on the `Portable` backend.** The types exist, but RPF does not draw the `RootVisual` of a `VisualTarget`. Add the visuals to your own element instead.

See [Backends and platforms](../getting-started/backends-and-platforms.md).

## Caching, quality and frame timing

These settings trade speed for quality. See [How RPF draws](../graphics/rendering.md) and [Effects and caching](../graphics/effects.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CacheMode` | abstract class | Is the base for ways to store a drawn element. | None of its own |
| `BitmapCache` | class | Stores an element as a picture and reuses it. | `RenderAtScale`, `SnapsToDevicePixels`, `EnableClearType` |
| `GuidelineSet` | class | Marks edges to move onto whole pixels. | `GuidelinesX`, `GuidelinesY` |
| `RenderOptions` | class | Sets quality hints on elements. | `SetBitmapScalingMode`, `SetEdgeMode`, `ProcessRenderMode` |
| `BitmapScalingMode` | enum | Says how to resize pictures. | Values: `Unspecified`, `Linear`, `LowQuality`, `Fant`, `HighQuality`, `NearestNeighbor` |
| `EdgeMode` | enum | Turns edge smoothing off. | Values: `Unspecified`, `Aliased` |
| `ClearTypeHint` | enum | Asks to keep ClearType text sharpening. | Values: `Auto`, `Enabled` |
| `CachingHint` | enum | Asks WPF to cache brush content. | Values: `Unspecified`, `Cache` |
| `RenderCapability` | class | Reports what the graphics system can do. | `Tier`, `IsPixelShaderVersionSupported`, `MaxPixelShaderInstructionSlots`, `IsPixelShaderVersionSupportedInSoftware`, `IsShaderEffectSoftwareRenderingSupported` (always `true`), `TierChanged` (Limit: never fires) |

<details>
<summary><code>BitmapCache</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RenderAtScale` | property | `double` | The size of the stored picture. The default is `1`. |
| `SnapsToDevicePixels` | property | `bool` | Lines the picture up with pixels. The default is `false`. |
| `EnableClearType` | property | `bool` | Keeps ClearType text. The default is `false`. |

</details>

<details>
<summary><code>RenderOptions</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ProcessRenderMode` | property | `static RenderMode` | The render mode for the process. Throws `InvalidEnumArgumentException` for an unknown value. Limit: it changes nothing. |

</details>

The identifiers of the `RenderOptions` attached properties are `BitmapScalingModeProperty`, `EdgeModeProperty`, `ClearTypeHintProperty`, `CachingHintProperty`, `CacheInvalidationThresholdMinimumProperty` and `CacheInvalidationThresholdMaximumProperty`.

> [!WARNING]
> **Watch out: `RenderCapability` does not describe your graphics card.** In RPF, `Tier` is always `0` and `MaxHardwareTextureSize` is zero. Do not turn features off because of these values.

> [!IMPORTANT]
> **Limit: `ProcessRenderMode` does nothing.** Setting `RenderOptions.ProcessRenderMode` does not change how RPF draws. `CachingHint` and the cache invalidation thresholds work for tile brushes only, and a drawing or image brush must be frozen.

## Fonts and typefaces

A typeface is one font family with one style, weight and stretch. A glyph is one drawn shape in a font. See [Text and fonts](../graphics/text-and-fonts.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FontFamily` | class | Names a set of related fonts. | `Source`, `LineSpacing`, `GetTypefaces`, `Baseline`, `BaseUri` (the address a relative font path starts from), `FamilyNames`, `FamilyTypefaces`, `FamilyMaps` (the last three describe a composite font) |
| `Typeface` | class | Picks one face of a family. | `FontFamily`, `Weight`, `Style`, `Stretch`, `TryGetGlyphTypeface` |
| `Fonts` | class | Lists the fonts on the machine or in a folder. | `SystemFontFamilies`, `SystemTypefaces`, `GetFontFamilies` |
| `FamilyTypeface` | class | Describes one face inside a composite font. A composite font maps character ranges to other fonts. | `Weight`, `Style`, `UnderlinePosition` |
| `FamilyTypefaceCollection` | class | Holds those faces. | `Add` |
| `FontFamilyMap` | class | Sends a range of characters to another family. | `Unicode`, `Language`, `Target`, `Scale` |
| `FontFamilyMapCollection` | class | Holds those maps. | `Add` |
| `LanguageSpecificStringDictionary` | class | Holds names by language, such as a family name. | `TryGetValue`, `Add`, `ContainsKey`, `Keys`, `Values`, indexer |
| `CharacterMetrics` | class | Holds the size numbers of one device font character. | `Metrics`, `BlackBoxWidth`, `Baseline`, `BlackBoxHeight`, `LeftSideBearing`, `RightSideBearing`, `TopSideBearing`, `BottomSideBearing` (the space around the drawn shape) |
| `CharacterMetricsDictionary` | class | Maps character numbers to their metrics. | `TryGetValue`, `Add`, `ContainsKey`, `Keys`, `Values`, indexer |
| `GlyphTypeface` | class | Reads one font file. | `CharacterToGlyphMap`, `AdvanceWidths`, `GetGlyphOutline`, `FontUri` |
| `GlyphRun` | class | Draws a row of glyphs at exact positions. | `GlyphIndices`, `AdvanceWidths`, `BaselineOrigin`, `BuildGeometry` |
| `StyleSimulations` | enum | Fakes bold or italic when a font has none. | Values: `None`, `BoldSimulation`, `ItalicSimulation`, `BoldItalicSimulation` |
| `FontEmbeddingRight` | enum | Says what the font license allows when you embed the font in a document. | See the value table below. |
| `FontEmbeddingManager` | class | Records which glyphs you used, for building a smaller font. | `RecordUsage`, `GetUsedGlyphs`, `GlyphTypefaceUris` |

<details>
<summary><code>FontFamily</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Baseline` | property | `double` | The baseline as a fraction of the font size. The setter throws `ArgumentException` for `NaN` or a negative value, and `NotSupportedException` on a named family. Reading `Baseline` throws `IOException` when the family's explicit font file cannot be read. `Baseline` throws `InvalidOperationException` when your `application:///` package in `PackageStore` lacks the font part. |
| `LineSpacing` | property | `double` | The line height as a fraction of the font size. The setter throws `ArgumentException` for `NaN` or a value of 0 or less, and `NotSupportedException` on a named family. Reading `LineSpacing` throws `IOException` when the family's explicit font file cannot be read. `LineSpacing` throws `InvalidOperationException` when your `application:///` package in `PackageStore` lacks the font part. |
| `FamilyNames`, `FamilyTypefaces`, `GetTypefaces` | property, method | `FamilyNames`: `LanguageSpecificStringDictionary` (read-only)<br>`FamilyTypefaces`: `FamilyTypefaceCollection` (read-only)<br>`ICollection<Typeface> GetTypefaces()` | The names and faces of the family. `FamilyNames`, `FamilyTypefaces` and `GetTypefaces` throw `InvalidOperationException` when your `application:///` package in `PackageStore` lacks the font part. |

</details>

<details>
<summary><code>Fonts</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetFontFamilies`, `GetTypefaces` | method | `static ICollection<FontFamily> GetFontFamilies(Uri baseUri, string location)`<br>`static ICollection<Typeface> GetTypefaces(Uri baseUri, string location)` | List the fonts at a location. `GetFontFamilies` and `GetTypefaces` throw `ArgumentException` for a relative base or a non-file address, `FileFormatException` for a font with no family name and `IOException` for a file they cannot use as one family. |

</details>

<details>
<summary><code>FontFamilyMap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Scale` | property | `double` | Resizes the target font. The setter throws `ArgumentException` for `NaN` or a value of 0 or less. |
| `Unicode` | property | `string` | The character ranges. The setter throws `FormatException` for bad range text. |

</details>

<details>
<summary><code>FontFamilyMapCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add`, `Insert` | method | `void Add(FontFamilyMap item)`<br>`void Insert(int index, FontFamilyMap item)` | `Add` and `Insert` throw `ArgumentException` for a map with no `Target`, and `NotSupportedException` on a read-only list. |
| `Insert` | method | `void Insert(int index, FontFamilyMap item)` | `Insert` throws `ArgumentOutOfRangeException` for a bad index and `InvalidOperationException` when the list is full (65,534 items). |
| `Remove`, `RemoveAt`, `Clear` | method | `bool Remove(FontFamilyMap item)`<br>`void RemoveAt(int index)`<br>`void Clear()` | `Remove`, `RemoveAt` and `Clear` throw `NotSupportedException` on a read-only list. `RemoveAt` throws `ArgumentOutOfRangeException` for a bad index. |
| `CopyTo` | method | `void CopyTo(FontFamilyMap[] array, int index)` | `CopyTo` throws `ArgumentException` when the array has no room. Through `ICollection`, it also throws it for a `FontFamilyMap[]`, so pass an `object[]`. |

</details>

<details>
<summary><code>FamilyTypefaceCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add`, `Insert` | method | `void Add(FamilyTypeface item)`<br>`void Insert(int index, FamilyTypeface item)` | `Add` and `Insert` throw `ArgumentException` for a duplicate face, and `NotSupportedException` on a read-only list. |
| `Insert`, `RemoveAt` | method | `void Insert(int index, FamilyTypeface item)`<br>`void RemoveAt(int index)` | `Insert` and `RemoveAt` throw `ArgumentOutOfRangeException` for a bad index. |
| `Remove`, `RemoveAt`, `Clear` | method | `bool Remove(FamilyTypeface item)`<br>`void RemoveAt(int index)`<br>`void Clear()` | `Remove`, `RemoveAt` and `Clear` throw `NotSupportedException` on a read-only list. |
| `CopyTo` | method | `void CopyTo(FamilyTypeface[] array, int index)` | `CopyTo` throws `ArgumentException` when the array has no room. |
| `Contains`, `IndexOf` | method | `bool Contains(FamilyTypeface item)`<br>`int IndexOf(FamilyTypeface item)` | Find the first face with the same style, weight and stretch. The list is not thread-safe. If another thread changes it during the call, `Contains` and `IndexOf` can throw `ArgumentOutOfRangeException`. |

</details>

<details>
<summary><code>CharacterMetrics</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Metrics` | property | `string` | The numbers as comma-separated text. The setter throws `ArgumentException` for text with too few or too many numbers, or a value out of range. |

</details>

<details>
<summary><code>CharacterMetricsDictionary</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add` | method | `void Add(int key, CharacterMetrics value)` | Throws `ArgumentException` for a key that is already there. Through `IDictionary`, `Add` also throws it for a bad key or value. |
| `CopyTo` | method | `void CopyTo(KeyValuePair<int, CharacterMetrics>[] array, int index)` | `CopyTo` throws `ArgumentOutOfRangeException` for a negative index and `ArgumentException` when the array has no room or the wrong shape. |

</details>

<details>
<summary><code>LanguageSpecificStringDictionary</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add` | method | `void Add(XmlLanguage key, string value)` | Through `IDictionary`, `Add` throws `ArgumentException` for a key or value of the wrong type. |
| `CopyTo` | method | `void CopyTo(KeyValuePair<XmlLanguage, string>[] array, int index)` | `CopyTo` throws `ArgumentOutOfRangeException` for a negative index and `ArgumentException` when the array has no room or the wrong shape. |

</details>

<details>
<summary><code>Typeface</code> members</summary>

The measures are fractions of the font size.

Some members throw `IOException` when an explicit font file cannot be read: `TryGetGlyphTypeface`, `FaceNames`, `IsBoldSimulated`, `IsObliqueSimulated`, `CapsHeight`, `XHeight`, `UnderlinePosition`, `UnderlineThickness`, `StrikethroughPosition` and `StrikethroughThickness`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FontFamily`, `Weight`, `Style`, `Stretch` | property | `FontFamily`: `FontFamily` (read-only)<br>`Weight`: `FontWeight` (read-only)<br>`Style`: `FontStyle` (read-only)<br>`Stretch`: `FontStretch` (read-only) | The family and variation you asked for. The constructor throws `ArgumentNullException` for a `null` family. |
| `TryGetGlyphTypeface` | method | `bool TryGetGlyphTypeface(out GlyphTypeface glyphTypeface)` | Gets the font file behind this face. Returns `false` for a composite font. `TryGetGlyphTypeface` throws `InvalidOperationException` when your `application:///` package in `PackageStore` lacks the font part. |
| `FaceNames` | property | `LanguageSpecificStringDictionary` (read-only) | The face name in each language. Throws `NotSupportedException` when the font has no face names. `FaceNames` throws `InvalidOperationException` when your `application:///` package lacks the font part. |
| `IsBoldSimulated`, `IsObliqueSimulated` | property | `bool` (read-only) | Say if bold or slant is faked because the font has no such face. `IsBoldSimulated` and `IsObliqueSimulated` throw `InvalidOperationException` when your `application:///` package lacks the font part. |
| `CapsHeight`, `XHeight` | property | `double` (read-only) | The height of a capital and of a lowercase x. Without a font file, 1 and 0.671875. `CapsHeight` and `XHeight` throw `InvalidOperationException` when your `application:///` package lacks the font part. |
| `UnderlinePosition`, `UnderlineThickness` | property | `double` (read-only) | Where and how thick an underline is. Without a font file, -0.15625 and 0.078125. `UnderlinePosition` and `UnderlineThickness` throw `InvalidOperationException` when your `application:///` package lacks the font part. |
| `StrikethroughPosition`, `StrikethroughThickness` | property | `double` (read-only) | Where and how thick a strikethrough is. Without a font file, 0.3125 and 0.078125. `StrikethroughPosition` and `StrikethroughThickness` throw `InvalidOperationException` when your `application:///` package lacks the font part. |

</details>

<details>
<summary><code>FamilyTypeface</code> members</summary>

Setters on a read-only entry throw `NotSupportedException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Weight`, `Style`, `Stretch` | property | `Weight`: `FontWeight`<br>`Style`: `FontStyle`<br>`Stretch`: `FontStretch` | The variation this entry describes. Setting `Weight`, `Style` or `Stretch` on a read-only entry throws `NotSupportedException`. |
| `CapsHeight`, `XHeight` | property | `double` | Capital and lowercase x height. Setters throw `ArgumentException` for `NaN` or a value of 0 or less. Setting `CapsHeight` or `XHeight` on a read-only entry throws `NotSupportedException`. |
| `UnderlinePosition`, `UnderlineThickness` | property | `double` | Where and how thick an underline is. Setters throw `ArgumentException` for `NaN`, and for a thickness of 0 or less. Setting `UnderlinePosition` or `UnderlineThickness` on a read-only entry throws `NotSupportedException`. |
| `StrikethroughPosition`, `StrikethroughThickness` | property | `double` | The same for a strikethrough line. Setting `StrikethroughPosition` or `StrikethroughThickness` on a read-only entry throws `NotSupportedException`. A `NaN` `StrikethroughPosition` or a `StrikethroughThickness` of `NaN`, 0 or less throws `ArgumentException`. |
| `AdjustedFaceNames` | property | `IDictionary<XmlLanguage, string>` (read-only) | Your own face name for each language. |
| `DeviceFontName` | property | `string` | A font built into an output device that stands in for this face. Setting `DeviceFontName` on a read-only entry throws `NotSupportedException`. |
| `DeviceFontCharacterMetrics` | property | `CharacterMetricsDictionary` (read-only) | The character sizes of that device font. |

</details>

<details>
<summary><code>GlyphTypeface</code> members</summary>

A glyph index is the number of one shape in the font file. Size tables are read-only and map a glyph index to a fraction of the font size. Changing one throws `NotSupportedException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GlyphTypeface` | constructor | `GlyphTypeface(Uri typefaceSource)`<br>`GlyphTypeface(Uri typefaceSource, StyleSimulations styleSimulations)` | Loads a font. The `GlyphTypeface` constructor throws `ArgumentException` for a relative address or bad face number, `FileFormatException` for a file it cannot read and `InvalidEnumArgumentException` for unknown simulations. |
| `FontUri`, `StyleSimulations` | property | `FontUri`: `Uri`<br>`StyleSimulations`: `StyleSimulations` | The font file and any faked bold or slant. Set them between `BeginInit` and `EndInit`, or you get `InvalidOperationException`. `FontUri` needs an absolute address. A relative `FontUri` throws `ArgumentException`. |
| `CharacterToGlyphMap` | property | `IDictionary<int, ushort>` (read-only) | Maps a character number to a glyph index. Reading it before initialization throws `InvalidOperationException`. |
| `GlyphCount` | property | `int` (read-only) | How many glyphs the font has. |
| `GetGlyphOutline` | method | `Geometry GetGlyphOutline(ushort glyphIndex, double renderingEmSize, double hintingEmSize)` | Returns the shape of one glyph. Throws `ArgumentException` unless the size is greater than 0. |
| `GetFontStream` | method | `Stream GetFontStream()` | Opens the font file for reading. `GetFontStream` throws `InvalidOperationException` before initialization. |
| `ComputeSubset` | method | `byte[] ComputeSubset(ICollection<ushort> glyphs)` | Builds smaller font data with only the listed glyphs. Throws `ArgumentNullException`, or `ArgumentException` for an empty list or more than 65,535 items. |
| `AdvanceWidths`, `AdvanceHeights` | property | `IDictionary<ushort, double>` (read-only) | How far the next glyph moves, across or down. |
| `LeftSideBearings`, `RightSideBearings` | property | `IDictionary<ushort, double>` (read-only) | The blank space left and right of each shape. |
| `TopSideBearings`, `BottomSideBearings` | property | `IDictionary<ushort, double>` (read-only) | The blank space above and below each shape. |
| `DistancesFromHorizontalBaselineToBlackBoxBottom` | property | `IDictionary<ushort, double>` (read-only) | How far each shape reaches below the baseline, the line letters sit on. |
| `Baseline`, `Height`, `CapsHeight`, `XHeight` | property | `double` (read-only) | Line measures of the font. |
| `UnderlinePosition`, `UnderlineThickness` | property | `double` (read-only) | Where and how thick to draw an underline. |
| `StrikethroughPosition`, `StrikethroughThickness` | property | `double` (read-only) | Where and how thick to draw a strikethrough. |
| `Weight`, `Style`, `Stretch`, `Symbol` | property | `Weight`: `FontWeight` (read-only)<br>`Style`: `FontStyle` (read-only)<br>`Stretch`: `FontStretch` (read-only)<br>`Symbol`: `bool` (read-only) | The variation of the face, and whether it is a symbol font. |
| `EmbeddingRights` | property | `FontEmbeddingRight` (read-only) | What the license allows when you embed the font. |
| `FamilyNames`, `FaceNames` | property | `IDictionary<CultureInfo, string>?` (read-only) | The preferred family and face names in each language. |
| `Win32FamilyNames`, `Win32FaceNames` | property | `IDictionary<CultureInfo, string>` (read-only) | The older names that Windows programs use. |
| `Copyrights`, `Trademarks`, `LicenseDescriptions` | property | `IDictionary<CultureInfo, string>` (read-only) | Legal text from the font, in each language. |
| `ManufacturerNames`, `VendorUrls`, `DesignerNames`, `DesignerUrls` | property | `IDictionary<CultureInfo, string>` (read-only) | Who made the font, and their web addresses. |
| `Descriptions`, `SampleTexts` | property | `IDictionary<CultureInfo, string>` (read-only) | A description and a sample sentence, in each language. |
| `Version`, `VersionStrings` | property | `Version`: `double` (read-only)<br>`VersionStrings`: `IDictionary<CultureInfo, string>` (read-only) | The font version as a number and as text. |

</details>

<details>
<summary><code>GlyphRun</code> members</summary>

Set properties only between `BeginInit` and `EndInit`, or use the long constructor. Reading before that, or writing after it, throws `InvalidOperationException`. A caret stop is a place where the typing cursor can rest.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GlyphRun` | constructor | `GlyphRun(GlyphTypeface glyphTypeface, int bidiLevel, ...)` | Builds a finished run. The `GlyphRun` constructor throws `ArgumentException` for lists that are empty, too long or do not match, or sideways right-to-left text. It throws `ArgumentOutOfRangeException` for a negative or `NaN` size. |
| `GlyphTypeface`, `FontRenderingEmSize` | property | `GlyphTypeface`: `GlyphTypeface`<br>`FontRenderingEmSize`: `double` | The font and the size. The constructor throws `ArgumentOutOfRangeException` for a negative or `NaN` size. Using `GlyphTypeface` and `FontRenderingEmSize` at the wrong stage throws `InvalidOperationException`. |
| `GlyphIndices` | property | `IList<ushort>` | Which glyphs to draw. It needs 1 to 65,535 items, or you get `ArgumentException`. Using `GlyphIndices` at the wrong stage throws `InvalidOperationException`. |
| `AdvanceWidths`, `GlyphOffsets` | property | `AdvanceWidths`: `IList<double>`<br>`GlyphOffsets`: `IList<Point>` | How far to move after each glyph, and how far to nudge it. The width count must match the glyph count. Using `AdvanceWidths` and `GlyphOffsets` at the wrong stage throws `InvalidOperationException`. An empty `AdvanceWidths` list throws `ArgumentException`. |
| `BaselineOrigin` | property | `Point` | Where the first glyph starts on the line. Using `BaselineOrigin` at the wrong stage throws `InvalidOperationException`. |
| `BidiLevel`, `IsSideways` | property | `BidiLevel`: `int`<br>`IsSideways`: `bool` | An odd level reads right to left. Sideways turns the glyphs. Using `BidiLevel` and `IsSideways` at the wrong stage throws `InvalidOperationException`. |
| `Characters`, `ClusterMap` | property | `Characters`: `IList<char>`<br>`ClusterMap`: `IList<ushort>` | The source text and the glyph for each character. Their counts must match. Using `Characters` and `ClusterMap` at the wrong stage throws `InvalidOperationException`. |
| `CaretStops`, `IsHitTestable` | property | `CaretStops`: `IList<bool>`<br>`IsHitTestable`: `bool` (read-only) | Where the cursor can rest, and whether there is any such place. Using `CaretStops` and `IsHitTestable` at the wrong stage throws `InvalidOperationException`. |
| `DeviceFontName`, `Language` | property | `DeviceFontName`: `string`<br>`Language`: `XmlLanguage` | A device font to use instead, and the language of the text. Using `DeviceFontName` and `Language` at the wrong stage throws `InvalidOperationException`. |
| `PixelsPerDip` | property | `float` | The screen scale the run is drawn for. Default 1. Using `PixelsPerDip` at the wrong stage throws `InvalidOperationException`. |
| `BuildGeometry` | method | `Geometry BuildGeometry()` | Returns the outline of all the glyphs. Using `BuildGeometry` at the wrong stage throws `InvalidOperationException`. |
| `ComputeAlignmentBox`, `ComputeInkBoundingBox` | method | `Rect ComputeAlignmentBox()`<br>`Rect ComputeInkBoundingBox()` | The layout rectangle, and the rectangle around the drawn shapes. Using `ComputeAlignmentBox` and `ComputeInkBoundingBox` at the wrong stage throws `InvalidOperationException`. |
| `GetDistanceFromCaretCharacterHit`, `GetCaretCharacterHitFromDistance` | method | `double GetDistanceFromCaretCharacterHit(CharacterHit characterHit)`<br>`CharacterHit GetCaretCharacterHitFromDistance(double distance, out bool isInside)` | Convert between a character position and a distance along the run. The first throws `ArgumentOutOfRangeException` for a position outside the text. Using `GetDistanceFromCaretCharacterHit` and `GetCaretCharacterHitFromDistance` at the wrong stage throws `InvalidOperationException`. |
| `GetNextCaretCharacterHit`, `GetPreviousCaretCharacterHit` | method | `CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)`<br>`CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)` | Move one caret stop. Throw `ArgumentOutOfRangeException` for a position outside the text. Using `GetNextCaretCharacterHit` and `GetPreviousCaretCharacterHit` at the wrong stage throws `InvalidOperationException`. |

</details>

<details>
<summary><code>FontEmbeddingRight</code> values</summary>

`NoSubsetting` means you must embed the whole font. `WithBitmapsOnly` means you may embed only its stored pixel versions.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Installable` | value | `0` | The font may be embedded and installed. |
| `InstallableButNoSubsetting` | value | `1` | Installable, whole font only. |
| `InstallableButWithBitmapsOnly` | value | `2` | Installable, bitmaps only. |
| `InstallableButNoSubsettingAndWithBitmapsOnly` | value | `3` | Installable, with both restrictions. |
| `RestrictedLicense` | value | `4` | The font must not be embedded. |
| `PreviewAndPrint` | value | `5` | The document may be viewed and printed, not edited. |
| `PreviewAndPrintButNoSubsetting` | value | `6` | View and print, whole font only. |
| `PreviewAndPrintButWithBitmapsOnly` | value | `7` | View and print, bitmaps only. |
| `PreviewAndPrintButNoSubsettingAndWithBitmapsOnly` | value | `8` | View and print, with both restrictions. |
| `Editable` | value | `9` | The document may also be edited. |
| `EditableButNoSubsetting` | value | `10` | Editable, whole font only. |
| `EditableButWithBitmapsOnly` | value | `11` | Editable, bitmaps only. |
| `EditableButNoSubsettingAndWithBitmapsOnly` | value | `12` | Editable, with both restrictions. |

</details>

> [!IMPORTANT]
> **Limit: font file locations.** A `GlyphTypeface` loads only from a file address or a `pack` part that `PackageStore` holds. A `pack` address names a file packed inside an application or package.

## Formatted text and text settings

`FormattedText` is a measured block of text that you draw yourself. For lower-level layout, see [text formatting](system-windows-media-text-formatting.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FormattedText` | class | Measures and draws a block of text. | `MaxTextWidth`, `Trimming`, `Width`, `Height`, `SetFontWeight`, `BuildGeometry` |
| `NumberSubstitution` | class | Chooses the digit shapes to draw, such as Arabic digits. | `Substitution`, `CultureSource`, `CultureOverride` |
| `NumberSubstitutionMethod` | enum | Chooses the substitution rule. | Values: `AsCulture`, `Context`, `European`, `NativeNational`, `Traditional` |
| `NumberCultureSource` | enum | Says which culture decides the digits. | Values: `Text`, `User`, `Override` |
| `TextEffect` | class | Restyles a range of characters. | `PositionStart`, `PositionCount`, `Foreground`, `Transform`, `Clip` |
| `TextEffectCollection` | class | Holds text effects. | `Add` |
| `TextOptions` | class | Sets how text is drawn on an element and its children. | `SetTextRenderingMode`, `SetTextFormattingMode`, `SetTextHintingMode` (identifiers `TextRenderingModeProperty`, `TextFormattingModeProperty`, `TextHintingModeProperty`) |
| `TextFormattingMode` | enum | Chooses smooth or whole-pixel letter spacing. | Values: `Ideal`, `Display` |
| `TextRenderingMode` | enum | Chooses how edges are smoothed. | Values: `Auto`, `Aliased`, `Grayscale`, `ClearType` |
| `TextHintingMode` | enum | Tunes text for still or moving display. | Values: `Auto`, `Fixed`, `Animated` |

<details>
<summary><code>FormattedText</code> members</summary>

The constructors throw `ArgumentNullException` for a `null` argument and `ArgumentOutOfRangeException` for a bad size. Each `Set` method changes the whole text or a `startIndex` and `count` range. A range outside the text throws `ArgumentOutOfRangeException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FormattedText` | constructor | `FormattedText(string textToFormat, CultureInfo culture, FlowDirection flowDirection, Typeface typeface, double emSize, Brush foreground, double pixelsPerDip)` and shorter forms | The `FormattedText` constructor throws `ArgumentOutOfRangeException` for a bad size or scale, and `InvalidEnumArgumentException` for an unknown `flowDirection`. |
| `Text`, `Culture`, `Typeface`, `FontSize`, `Foreground` | property | `Text`: `string` (read-only)<br>`Culture`: `CultureInfo` (read-only)<br>`Typeface`: `Typeface` (read-only)<br>`FontSize`: `double` (read-only)<br>`Foreground`: `Brush` (read-only) | The values you gave the constructor. |
| `FlowDirection`, `TextAlignment` | property | `FlowDirection`: `FlowDirection`<br>`TextAlignment`: `TextAlignment` | The reading direction and the side lines line up on. A bad `FlowDirection` value throws `InvalidEnumArgumentException`. |
| `LineHeight` | property | `double` | The height of each line. 0 means the font decides. A negative value throws `ArgumentOutOfRangeException`. |
| `Trimming` | property | `TextTrimming` | How to cut text that does not fit. Default `WordEllipsis`. A bad value throws `InvalidEnumArgumentException`. |
| `MaxTextWidth` | property | `double` | The wrapping width. 0 (the default) means no limit. A negative value throws `ArgumentOutOfRangeException`. |
| `MaxTextHeight` | property | `double` | Default `double.MaxValue`. 0, less or `NaN` throws `ArgumentOutOfRangeException`. |
| `MaxLineCount` | property | `int` | Default `int.MaxValue`. 0 or less throws `ArgumentOutOfRangeException`. |
| `GetMaxTextWidths`, `SetMaxTextWidths` | method | `double[] GetMaxTextWidths()`<br>`void SetMaxTextWidths(double[] maxTextWidths)` | A width limit for each line. An empty or `null` array throws `ArgumentNullException`. |
| `PixelsPerDip` | property | `double` | The screen scale the text is drawn for. Default 1. |
| `Width`, `WidthIncludingTrailingWhitespace` | property | `double` (read-only) | The measured width, without or with spaces at line ends. |
| `MinWidth` | property | `double` (read-only) | The smallest width that does not split a word. `MinWidth` throws `InvalidEnumArgumentException` for an unknown `TextFormattingMode`. It throws `InvalidOperationException` when your own `TextServices.Measurer` returns a bad baseline. |
| `Height`, `Baseline`, `Extent` | property | `double` (read-only) | The total line height, the first baseline and the height of the drawn shapes. |
| `OverhangAfter`, `OverhangLeading`, `OverhangTrailing` | property | `double` (read-only) | How the drawn shapes sit against the bottom, start and end of the measured box. |
| `SetCulture`, `SetNumberSubstitution` | method | `void SetCulture(CultureInfo culture)`<br>`void SetCulture(CultureInfo culture, int startIndex, int count)`<br>`void SetNumberSubstitution(NumberSubstitution numberSubstitution)`<br>`void SetNumberSubstitution(NumberSubstitution numberSubstitution, int startIndex, int count)` | Change the language and the digit shapes. Throw `ArgumentNullException` for `null`. `SetCulture` and `SetNumberSubstitution` throw `ArgumentOutOfRangeException` for a range outside the text. |
| `SetFontFamily`, `SetFontTypeface`, `SetFontSize` | method | `void SetFontFamily(FontFamily fontFamily)`<br>`void SetFontFamily(string fontFamily)`<br>`void SetFontFamily(FontFamily fontFamily, int startIndex, int count)`<br>`void SetFontFamily(string fontFamily, int startIndex, int count)`<br>`void SetFontTypeface(Typeface typeface)`<br>`void SetFontTypeface(Typeface typeface, int startIndex, int count)`<br>`void SetFontSize(double emSize)`<br>`void SetFontSize(double emSize, int startIndex, int count)` | Change the font and size. Throw `ArgumentNullException` for a `null` family or typeface, and `ArgumentOutOfRangeException` for a bad size. |
| `SetFontWeight`, `SetFontStyle`, `SetFontStretch` | method | `void SetFontWeight(FontWeight weight)`<br>`void SetFontWeight(FontWeight weight, int startIndex, int count)`<br>`void SetFontStyle(FontStyle style)`<br>`void SetFontStyle(FontStyle style, int startIndex, int count)`<br>`void SetFontStretch(FontStretch stretch)`<br>`void SetFontStretch(FontStretch stretch, int startIndex, int count)` | Make text bold, slanted, narrow or wide. `SetFontWeight`, `SetFontStyle` and `SetFontStretch` throw `ArgumentOutOfRangeException` for a range outside the text. |
| `SetForegroundBrush`, `SetTextDecorations` | method | `void SetForegroundBrush(Brush foregroundBrush)`<br>`void SetForegroundBrush(Brush foregroundBrush, int startIndex, int count)`<br>`void SetTextDecorations(TextDecorationCollection textDecorations)`<br>`void SetTextDecorations(TextDecorationCollection textDecorations, int startIndex, int count)` | Change the paint, or add lines such as underline. `SetTextDecorations` throws `ArgumentNullException` for `null`. `SetForegroundBrush` and `SetTextDecorations` throw `ArgumentOutOfRangeException` for a range outside the text. |
| `BuildGeometry` | method | `Geometry BuildGeometry(Point origin)` | Returns the letter shapes as a geometry. `BuildGeometry` throws `ArgumentOutOfRangeException` for a font size over 35791, a `LineHeight` over 3579139, or a negative or `NaN` width from `SetMaxTextWidths`. |
| `BuildHighlightGeometry` | method | `Geometry BuildHighlightGeometry(Point origin)`<br>`Geometry BuildHighlightGeometry(Point origin, int startIndex, int count)` | Returns the rectangles behind a range, for a selection. `BuildHighlightGeometry` throws `ArgumentOutOfRangeException` for a range outside the text. `BuildHighlightGeometry` throws `InvalidEnumArgumentException` for an unknown `TextFormattingMode`. It throws `InvalidOperationException` when your own `TextServices.Measurer` returns a bad baseline. |

</details>

<details>
<summary><code>NumberSubstitution</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `NumberSubstitution` | constructor | `NumberSubstitution(NumberCultureSource source, CultureInfo cultureOverride, NumberSubstitutionMethod substitution)` | The `NumberSubstitution` constructor throws `ArgumentException` for a neutral or invariant culture. |
| `CultureOverride` | property | `CultureInfo` | The culture to use. The setter throws `ArgumentException` for a neutral or invariant culture. |
| `CultureSource` | property | `NumberCultureSource` | Which culture decides. The setter throws `InvalidEnumArgumentException` for an unknown value. |
| `Substitution` | property | `NumberSubstitutionMethod` | The rule. The setter throws `InvalidEnumArgumentException` for an unknown value. |

</details>

<details>
<summary><code>TextEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PositionStart` | property | `int` | The first character. The default is `0`. |
| `PositionCount` | property | `int` | How many characters. The default is `0`. |
| `Clip` | property | `Geometry` | The clip shape of the effect. The default is `null`. |

</details>

## Media playback

These classes play video and sound. See [Media playback](../graphics/media-playback.md) and [MediaElement](../controls/media-element.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MediaPlayer` | class | Plays a file from code. | `Open`, `Play`, `Pause`, `Stop`, `Position`, `Volume`, `Close`, `MediaOpened`, `MediaFailed` |
| `MediaTimeline` | class | Describes when and how often media plays. | `Source`, `CreateClock` |
| `MediaClock` | class | Is the running copy of a `MediaTimeline`. | `Timeline` |
| `ExceptionEventArgs` | class | Carries the error of a failed media or picture load. | `ErrorException` |
| `MediaScriptCommandEventArgs` | class | Carries a command embedded in a media file. | `ParameterType`, `ParameterValue` |
| `InvalidWmpVersionException` | class | Is a WPF error type about old Windows Media Player versions. | Kept so old code builds |

<details>
<summary><code>MediaPlayer</code> members</summary>

`Open`, `Play`, `Pause`, `Stop` and the `Position` and `SpeedRatio` setters throw `InvalidOperationException` while a `Clock` drives the player. A player with open media cannot be cloned or frozen. Cloning it throws `NotSupportedException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Open` | method | `void Open(Uri source)` | Starts loading. Throws `ArgumentNullException` for `null`. Load errors arrive in `MediaFailed`. |
| `Close` | method | `void Close()` | Releases the media and detaches the clock. |
| `Play`, `Pause`, `Stop` | method | `void Play()`<br>`void Pause()`<br>`void Stop()` | Control playback. |
| `Source` | property | `Uri?` (read-only) | The open address, or `null`. |
| `Position` | property | `TimeSpan` | Where playback is. A negative value throws `ArgumentOutOfRangeException`. |
| `NaturalDuration` | property | `Duration` (read-only) | How long the media lasts. `Automatic` until it opens. |
| `SpeedRatio` | property | `double` | Playback speed. Default 1. A negative or non-finite value throws `ArgumentOutOfRangeException`. |
| `Volume`, `Balance`, `IsMuted` | property | `Volume`: `double`<br>`Balance`: `double`<br>`IsMuted`: `bool` | The sound level (default 0.5), the left and right mix (default 0) and silence (default `false`). |
| `HasAudio`, `HasVideo` | property | `bool` (read-only) | Say what the media contains. `false` until it opens. |
| `NaturalVideoWidth`, `NaturalVideoHeight` | property | `int` (read-only) | The video size in pixels. 0 until it opens. |
| `CanPause` | property | `bool` (read-only) | Says if the media can pause. `false` until it opens. |
| `ScrubbingEnabled` | property | `bool` | Updates the picture while you seek a paused video. Default `false`. |
| `IsBuffering` | property | `bool` (read-only) | Says if playback waits for more data. |
| `BufferingProgress` | property | `double` (read-only) | Buffer fill from 0 to 1. Limit: it stays 0 with RPF's media package. |
| `DownloadProgress` | property | `double` (read-only) | Downloaded part from 0 to 1. It is 0 when unknown. |
| `Clock` | property | `MediaClock?` | A `MediaClock` that drives the player. Default `null`. |
| `MediaOpened`, `MediaEnded`, `MediaFailed` | event | `MediaOpened`: `EventHandler`<br>`MediaEnded`: `EventHandler`<br>`MediaFailed`: `EventHandler<ExceptionEventArgs>` | Fire when loading succeeds, playback ends or something goes wrong. |
| `BufferingStarted`, `BufferingEnded` | event | `BufferingStarted`: `EventHandler`<br>`BufferingEnded`: `EventHandler` | Fire when playback starts and stops waiting for data. |
| `ScriptCommand` | event | `EventHandler<MediaScriptCommandEventArgs>` | Fires for a command stored in the file. Limit: only Windows Media (ASF) files carry them. |
| `ReadPreamble`, `WritePreamble` | protected method | `void ReadPreamble()`<br>`void WritePreamble()` | Run the `Freezable` access checks in a derived class. |

</details>

> [!WARNING]
> **Watch out: cloning an open player.** Cloning a `MediaPlayer` that has a source open throws `NotSupportedException`. Call `Close` first.

## RPF drawing commands and host services

RPF adds these types. WPF has none of them. RPF's renderer and its platform packages use them. Most applications never touch them.

### Drawing commands

A drawing command is a record that stores one step of a drawing. `RPF.Presentation.DrawingRecorder` produces a list of them, and a renderer replays the list.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DrawCommand` | abstract record | Is the base for every command. | None |
| `RectangleDrawCommand` | record | Draws a rectangle. | `Brush`, `Pen`, `Rect`, `RadiusX`, `RadiusY` |
| `GeometryDrawCommand` | record | Draws a geometry. | `Brush`, `Pen`, `Geometry`, `GlyphRun` |
| `ImageDrawCommand` | record | Draws a picture. | `ImageSource`, `Rect` |
| `TextDrawCommand` | record | Draws plain text. | `Text`, `Foreground`, `FontSize`, `Origin` |
| `FormattedTextDrawCommand` | record | Draws a `FormattedText`. | `Text`, `Origin`, `DrawnText`, `ShapedText` (the text after digit shapes change), `Shaping` (the shaping options) |
| `VideoDrawCommand` | record | Draws the current video frame. | `Player`, `Rect`, `AcquireFrame`, `RectangleClock`, `GetRectangle` (the current rectangle when animated) |
| `ViewportDrawCommand` | record | Draws a 3D scene. | `Source`, `Rect`, `Opacity` |
| `VisualDrawCommand` | record | Draws a child visual. | `Visual` |
| `ClipDrawCommand` | record | Starts a clip. A clip hides everything outside a shape. | `Rect`, `Geometry`, `IsEllipse`, `CurrentRect`, `CurrentRadiusX`, `CurrentRadiusY` (the values from the geometry, if there is one) |
| `PopDrawCommand` | record | Ends the last clip, transform or opacity. | None |

### Host services

A host service is code that the platform plugs in so that RPF can do work such as decoding. The `ReactiveUI.RPF.Sdk` package plugs them in for you when your application starts.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextServices` | static class | Holds the registered text measurer. | `Measurer`, `Measure`, `MeasureFormatted`, `ShapeFormatted` |
| `ImageServices` | static class | Holds the registered picture services. | `Decoder`, `PngEncoder`, `VisualRasterizer`, `VisualDocumentWriterFactory` |
| `ITextMeasurer` | interface | Measures plain text. | `Measure` |
| `IFormattedTextMeasurer` | interface | Measures text in a given typeface. | `Measure` |
| `ITextInkMeasurer` | interface | Measures the visible ink of text. | `MeasureInk` |
| `ITextShaper` | interface | Turns text into positioned clusters. | `Shape` |
| `TextCluster` | record struct | Is one run of characters that must stay together, with its place. | `Start`, `Length`, `X`, `Width`, `IsRightToLeft` |
| `IImageDecoder` | interface | Decodes the first frame of a picture. | `Decode` |
| `IImageDecoderWithOptions` | interface | Also honors creation options. | `Decode` |
| `IImageFrameDecoder` | interface | Decodes every frame. | `DecodeFrames` |
| `IImageFrameHeaderDecoder` | interface | Reads a picture size without decoding pixels. | `TryReadFirstFrameSize` |
| `IImageFrameThumbnailDecoder` | interface | Decodes a small preview. | `DecodeFrameThumbnail` |
| `IUnmanagedColorImageDecoder` | interface | Decodes pixels without applying a color profile. | `DecodeBgra32` |
| `IPngImageEncoder` | interface | Turns picture data into PNG data. | `EncodePng` |
| `IVisualRasterizer` | interface | Draws a visual into a pixel buffer. | `Rasterize` |
| `IVisualDocumentWriter` | interface | Writes visuals as the pages of a document. | `AddPage`, `Close` |
| `IVisualDocumentWriterFactory` | interface | Creates document writers. | `CreatePdf`, `CreateXps` |

<details>
<summary><code>TextServices</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Measure`, `MeasureFormatted`, `ShapeFormatted` | method | `static Size Measure(string text, double fontSize)`<br>`static Size MeasureFormatted(string text, double fontSize, Typeface typeface)`<br>`static IReadOnlyList<TextCluster> ShapeFormatted(string text, double fontSize, Typeface typeface)` | Measure or shape text. `Measure`, `MeasureFormatted` and `ShapeFormatted` throw `InvalidOperationException` when no measurer is registered. |

</details>

<details>
<summary><code>ImageServices</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Decoder` | property | `static IImageDecoder` | The picture decoder. Reading it before one is registered throws `InvalidOperationException`. |

</details>

> [!IMPORTANT]
> **Limit: XPS output works only on Windows.** `CreateXps` returns `null` on other systems. Use `CreatePdf` there.

> [!NOTE]
> **Unregistered services throw on use.** Measuring and decoding throw `InvalidOperationException`. This happens in code that runs without the SDK startup, such as some tests.

## Type converters and value serializers

A [type converter](../fundamentals/xaml.md) reads text and a value serializer writes it. You rarely call either one.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BrushConverter` | class | Reads a brush from text. | `ConvertFromString` |
| `ColorConverter` | class | Reads a color from text. | `ConvertFromString` `ConvertFromString` throws `FormatException` for bad text. |
| `GeometryConverter` | class | Reads a path from text. | `ConvertFrom` |
| `TransformConverter` | class | Reads a transform from text. | `ConvertFrom` |
| `MatrixConverter` | class | Reads a matrix from text. | `ConvertFrom` |
| `CacheModeConverter` | class | Reads a cache mode from text. | `ConvertFrom` |
| `FontFamilyConverter` | class | Reads a font family from text. | `ConvertFrom` |
| `ImageSourceConverter` | class | Reads a picture address from text. | `ConvertFrom` |
| `PixelFormatConverter` | class | Reads a pixel format name. | `ConvertFromString` |
| `RequestCachePolicyConverter` | class | Reads a web caching policy. | `ConvertFrom` |
| `DoubleCollectionConverter` | class | Reads a list of numbers. | `ConvertFrom` |
| `Int32CollectionConverter` | class | Reads a list of whole numbers. | `ConvertFrom` |
| `PointCollectionConverter` | class | Reads a list of points. | `ConvertFrom` |
| `VectorCollectionConverter` | class | Reads a list of vectors. | `ConvertFrom` |
| `PathFigureCollectionConverter` | class | Reads path figures. | `ConvertFrom` |
| `FontFamilyValueSerializer` | class | Writes a font family as text. | `ConvertToString` |
| `ImageSourceValueSerializer` | class | Writes a picture address as text. | `ConvertToString` |

> [!WARNING]
> **Watch out: not every object has a text form.** Converting some brushes, transforms or cache modes to text throws `NotSupportedException`.

### System.Windows.Media.Converters

These serializers write values as text. The list converters read text such as `"1,2,3"` into a list.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BaseIListConverter` | abstract class | Is the base for the list converters. | `ConvertFrom` |
| `BoolIListConverter` | class | Reads a list of true and false values. | `ConvertFrom` |
| `CharIListConverter` | class | Reads a list of characters. | `ConvertFrom` |
| `DoubleIListConverter` | class | Reads a list of numbers. | `ConvertFrom` |
| `PointIListConverter` | class | Reads a list of points. | `ConvertFrom` |
| `UShortIListConverter` | class | Reads a list of small whole numbers, such as glyph numbers. | `ConvertFrom` |
| `BrushValueSerializer` | class | Writes a brush. | `ConvertToString` |
| `CacheModeValueSerializer` | class | Writes a cache mode. | `ConvertToString` |
| `GeometryValueSerializer` | class | Writes a geometry. | `ConvertToString` |
| `TransformValueSerializer` | class | Writes a transform. | `ConvertToString` |
| `MatrixValueSerializer` | class | Writes a matrix. | `ConvertToString` |
| `DoubleCollectionValueSerializer` | class | Writes a number list. | `ConvertToString` |
| `Int32CollectionValueSerializer` | class | Writes a whole number list. | `ConvertToString` |
| `PointCollectionValueSerializer` | class | Writes a point list. | `ConvertToString` |
| `VectorCollectionValueSerializer` | class | Writes a vector list. | `ConvertToString` |
| `PathFigureCollectionValueSerializer` | class | Writes path figures. | `ConvertToString` |

## Number and point lists

These are lists that XAML and graphics properties use. Each one has `Add`, `Insert`, `Remove`, `Clear`, `Count`, an indexer and `Parse`. Each has a nested `Enumerator` that `foreach` uses.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DoubleCollection` | class | Holds numbers, such as a dash pattern. | `Parse` |
| `Int32Collection` | class | Holds whole numbers, such as triangle corners. | `Parse` |
| `PointCollection` | class | Holds points. | `Parse` |
| `VectorCollection` | class | Holds vectors. A vector is a direction and a length. | `Parse` |

## Errors from lists and collections

These rules cover the collection classes on this page. `IList` means the untyped list interface.

| Members | Collections | What they throw |
| --- | --- | --- |
| `Add`, `Insert` | `DrawingCollection`, `GeneralTransformCollection`, `GradientStopCollection`, `PathFigureCollection`, `PathSegmentCollection`, `TransformCollection`, `TextEffectCollection` | `Add` and `Insert` throw `ArgumentException` for a `null` item, or a wrong type through `IList`. |
| Constructor that takes a list | `DrawingCollection`, `GeneralTransformCollection`, `GradientStopCollection`, `PathFigureCollection`, `PathSegmentCollection`, `TransformCollection`, `TextEffectCollection` | The `DrawingCollection`, `GeneralTransformCollection`, `GradientStopCollection`, `PathFigureCollection`, `PathSegmentCollection`, `TransformCollection` and `TextEffectCollection` constructors throw `ArgumentException` for a `null` item. |
| `Add`, `Insert` | `DoubleCollection`, `GeometryCollection`, `Int32Collection`, `PointCollection`, `VectorCollection` | Through `IList`, `Add` and `Insert` on `DoubleCollection`, `GeometryCollection`, `Int32Collection`, `PointCollection` and `VectorCollection` throw `ArgumentException` for a wrong type. |
| `Insert` | `DoubleCollection`, `GeneralTransformCollection`, `GeometryCollection`, `Int32Collection`, `PointCollection`, `VectorCollection` | `Insert` throws `ArgumentOutOfRangeException` for a bad index. |
| `CopyTo` | `DoubleCollection`, `DrawingCollection`, `GeneralTransformCollection`, `GradientStopCollection`, `PathFigureCollection`, `PathSegmentCollection`, `TextEffectCollection`, `TransformCollection`, `VectorCollection` | `CopyTo` throws `ArgumentException` for an array of the wrong shape or type, and `ArgumentOutOfRangeException` for a negative index or too little room. |
| `Add`, `Insert`, `Remove`, `RemoveAt`, `Clear` | `PathSegmentCollection` | `Add`, `Insert`, `Remove`, `RemoveAt` and `Clear` throw `InvalidOperationException` when called from the list's own change notification. |
| `Parse` | `DoubleCollection`, `VectorCollection` | `Parse` throws `InvalidOperationException` for two commas in a row or a missing number. |

## Other

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DisableDpiAwarenessAttribute` | class | Is a WPF assembly attribute that turns off DPI scaling. DPI means dots per inch. | Constructor only |

> [!IMPORTANT]
> **Limit: RPF does not read `DisableDpiAwarenessAttribute`.** It exists so old code builds. Adding it changes nothing.

## See also

- [Graphics, animation and media](../graphics/README.md)
- [System.Windows.Media.Imaging](system-windows-media-imaging.md)
- [System.Windows.Media.Effects](system-windows-media-effects.md)
- [System.Windows.Media.TextFormatting](system-windows-media-text-formatting.md)
- [System.Windows.Media.Media3D](system-windows-media-media3d.md)
- [RPF.Media and RPF.Text](rpf-media.md)
