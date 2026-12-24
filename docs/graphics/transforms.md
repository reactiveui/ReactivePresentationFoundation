# Transforms

[Docs](../README.md) > [Graphics](README.md) > Transforms

**In one line:** turn, move, resize or slant an element on screen.

A transform is an object that moves, resizes, rotates or slants something. You can apply one to any element without changing its size properties.

## Rotate a button

```csharp
using System.Windows;
using System.Windows.Media;

tiltedButton.RenderTransformOrigin = new Point(0.5, 0.5);
tiltedButton.RenderTransform = new RotateTransform(15);
```

`tiltedButton` is a `Button` that you named in XAML.

The angle is in degrees and turns clockwise. `RenderTransformOrigin` picks the point that stays still. `0,0` is the top left and `0.5,0.5` is the middle.

> [!IMPORTANT]
> **Limit: set transforms in C#.** The portable XAML compiler does not accept 2D transform elements, `RenderTransform`, `LayoutTransform` or `RenderTransformOrigin` yet.

## Pick a transform

| Transform | Does | Main properties |
| --- | --- | --- |
| `TranslateTransform` | Moves. | `X`, `Y` |
| `ScaleTransform` | Resizes. A negative scale flips. | `ScaleX`, `ScaleY`, `CenterX`, `CenterY` |
| `RotateTransform` | Turns. | `Angle`, `CenterX`, `CenterY` |
| `SkewTransform` | Slants. | `AngleX`, `AngleY`, `CenterX`, `CenterY` |
| `MatrixTransform` | Applies your own numbers. | `Matrix` |
| `TransformGroup` | Applies several in order. | `Children` |

![The same square moved by TranslateTransform, enlarged by ScaleTransform, turned clockwise by RotateTransform and slanted by SkewTransform. A dashed outline marks where it started.](../images/graphics/translate-scale-rotate-skew.jpg)

## Combine transforms

The order of the children matters. This scales first, then rotates, then moves.

```csharp
var group = new TransformGroup();
group.Children.Add(new ScaleTransform(2, 2));
group.Children.Add(new RotateTransform(45));
group.Children.Add(new TranslateTransform(100, 40));
badge.RenderTransform = group;
```

## Choose a render or layout transform

The two properties differ in when they apply.

| Property | When it applies | Neighbors move? | Cost |
| --- | --- | --- | --- |
| `RenderTransform` | After layout. | No. The element can overlap others. | Low. |
| `LayoutTransform` | During layout. | Yes. They make room. | Higher. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    LayoutProperty(["LayoutTransform"]):::vm --> Layout(["Layout"]):::model
    Layout --> Room(["Neighbors make room"]):::view
    Layout --> RenderProperty(["RenderTransform"]):::vm
    RenderProperty --> Stay(["Neighbors stay put"]):::view
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

Use `RenderTransform` for movement and animation. Use `LayoutTransform` when the space must change, such as a sideways label.

```csharp
sideLabel.LayoutTransform = new RotateTransform(-90);
```

`LayoutTransform` belongs to `FrameworkElement`, which is the base class of controls and panels.

> [!WARNING]
> **Watch out: `RenderTransformOrigin` does not affect `LayoutTransform`.** It only applies to `RenderTransform`.

## Change a transform in code

```csharp
var scale = new ScaleTransform(1, 1);
panel.RenderTransform = scale;
panel.RenderTransformOrigin = new Point(0.5, 0.5);

scale.ScaleX = 1.5;
scale.ScaleY = 1.5;
```

Keep a reference to the transform. Then you can change or animate it later. See [Animation](animation.md).

## Observe a transform reactively

This example writes each new angle to the console.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Media;

var turn = new RotateTransform(0);
IDisposable subscription = turn.ObserveAngle()
    .Subscribe(static angle => Console.WriteLine($"Angle: {angle}"));
turn.Angle = 90;
subscription.Dispose();
```

## Advanced: matrices

A matrix is a grid of numbers that stores a transform. WPF uses a 2D matrix with six values: `M11`, `M12`, `M21`, `M22`, `OffsetX` and `OffsetY`. Points are rows, so combined matrices apply from left to right.

```csharp
var matrix = Matrix.Identity;   // changes nothing
matrix.Scale(2, 2);
matrix.Rotate(30);
matrix.Translate(50, 0);

panel.RenderTransform = new MatrixTransform(matrix);
Point moved = matrix.Transform(new Point(1, 0));
```

`Matrix.Invert()` reverses a transform. It throws when the matrix cannot be reversed, such as a scale of zero.

To map a point from one element to another, use `TransformToAncestor`.

```csharp
Point inWindow = child.TransformToAncestor(window).Transform(new Point(0, 0));
```

## Go deeper

### How it works

A change to [`RenderTransform`](../reference/system-windows-core.md) rebuilds one matrix for the element. It combines these parts:

1. The layout transform and mirroring.
2. The render transform, around `RenderTransformOrigin` times the arranged size.
3. A scale from a parent such as a `Viewbox`.

The renderer applies the layout offset, then this matrix. Hit testing applies the inverse. An element whose matrix has no inverse cannot be hit.

`LayoutTransform` changes measure. RPF finds the largest untransformed rectangle that fits the space after the transform. It shifts the result so the transformed box starts at the layout slot. If the content does not fit, RPF clips it.

### Every option

| Property | Default |
| --- | --- |
| `UIElement.RenderTransform` | `Transform.Identity` |
| `UIElement.RenderTransformOrigin` | `0,0` |
| `FrameworkElement.LayoutTransform` | `Transform.Identity` |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Matrix.Invert` on a matrix with no inverse | `InvalidOperationException`. |
| The translation part of a `LayoutTransform` | Has no visible effect. |

### Performance

- `RenderTransform` does not run layout.
- An animated `LayoutTransform` runs measure and arrange for each change.
- A transform change on an element with a `BitmapCache` rebuilds the cache. See [Effects and caching](effects.md).

### Source

- `src/RPF.PresentationCore/UIElement.Appearance.cs`
- `src/RPF.PresentationFramework/FrameworkElement.LayoutTransform.cs`
- `src/RPF.PresentationFramework/LayoutTransformMath.cs`
- `src/RPF.WindowsBase/Media/Matrix.cs`

## See also

- [Animation](animation.md)
- [Shapes](shapes.md)
- [3D graphics](3d.md), which has its own 3D transforms
