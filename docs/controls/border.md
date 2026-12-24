# Border

[Docs](../README.md) > [Controls](README.md) > Border

**In one line:** a `Border` draws a line and a background around one element, for cards and boxes.

## Draw a rounded card

```xml
<Border BorderBrush="SteelBlue"
        BorderThickness="2"
        CornerRadius="8"
        Background="AliceBlue"
        Padding="12">
    <TextBlock Text="You have 3 new messages." />
</Border>
```

`Padding` is the space between the border line and the content.

> [!WARNING]
> **Watch out: no background, no clicks.** With no `Background`, the empty area inside the border ignores the mouse. Set `Background="Transparent"` to receive input there.

![A Border around one child. BorderThickness is the width of the line. CornerRadius rounds its corners. Padding is the space between the line and the child. Background fills the area inside the line.](../images/controls/border-thickness-and-padding.jpg)

## Hold more than one element

A `Border` holds one child. Put a panel inside it to hold several.

```xml
<Border Padding="8" BorderBrush="Gray" BorderThickness="1">
    <StackPanel>
        <TextBlock Text="Name" />
        <TextBox />
    </StackPanel>
</Border>
```

## Set different sides

Write four numbers in the order left, top, right, bottom.

```xml
<Border BorderBrush="Black" BorderThickness="0,0,0,2">
```

`CornerRadius` also takes four numbers: top left, top right, bottom right, bottom left.

## Round the corners of content

> [!WARNING]
> **Watch out: the child is not clipped.** `CornerRadius` rounds the border and its background, but not the child. Give an inner element its own rounded shape if it reaches the corners.

## Most used members

| Member | What it does |
| --- | --- |
| `BorderBrush` | Paints the line. |
| `BorderThickness` | Width of each side. |
| `CornerRadius` | Rounding of each corner. |
| `Background` | Paints the inside. |
| `Padding` | Space inside the line. |
| `Child` | The single element inside. |

## Observe it reactively

This example changes the card color while the pointer is over it.

```csharp
using ReactiveUI.Primitives;

var subscription = card.ObserveIsMouseOver()
    .Subscribe(isOver => card.Background = isOver ? Brushes.LightBlue : Brushes.AliceBlue);
```

For pure hover effects in XAML, a [style trigger](../fundamentals/styles-and-triggers.md) is simpler.

## Go deeper

`Border` derives from `Decorator`, which holds exactly one child. See the [`Border`](../reference/system-windows-controls.md#layout-panels-and-sizing) reference row. It is not a `Control`, so it has no template, visual states or automation peer of its own.

### How it works

#### Measure and arrange

1. Add `Padding` and `BorderThickness` on both sides of each axis.
2. Measure the child with the space that is left, never below zero.
3. Ask for the child's size plus those edges.
4. Arrange the child inside the edges.

With `UseLayoutRounding`, the border thickness is rounded to device pixels. `Padding` is not rounded.

#### How it draws

`OnRender` picks one of three ways.

| Case | Drawing |
| --- | --- |
| All sides and corners equal | One pen around a rectangle or rounded rectangle |
| Corners equal, sides differ | Four lines and a background rectangle |
| See the list below | A filled ring geometry and a background geometry |

The third way applies in these cases, and it wins over the first two:

- The corners differ.
- The border brush is not a solid color.
- The sides differ and the color is see-through or the corners are round.

Corner radii that would overlap are scaled down until they meet.

### Every option

| Property | Type | Default | Change causes |
| --- | --- | --- | --- |
| `Background` | `Brush?` | `null` | Redraw |
| `BorderBrush` | `Brush?` | `null` | Redraw |
| `BorderThickness` | `Thickness` | `0` | Measure and redraw |
| `Padding` | `Thickness` | `0` | Measure and redraw |
| `CornerRadius` | `CornerRadius` | `0` | Measure and redraw |
| `Child` | `UIElement` | `null` | Measure |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A negative, infinite or `NaN` thickness, padding or radius | `ArgumentException` |
| A second child added by XAML | `InvalidOperationException` |
| Text added by XAML | `ArgumentException` |
| The border is thicker than the element | The background is not drawn. |

### Performance

- A uniform border with a frozen solid brush reuses one pen. It also keeps the previous pen, so a hover that swaps two brushes needs no new pen.
- A brush that is not frozen makes a new pen at each redraw. Freeze brushes that do not change.
- The geometries are cached until the size or a property changes.
- Changing the color of the current `Background` brush repaints without recording the drawing again.

> [!TIP]
> Equal sides and corners with a frozen solid brush is the **cheapest border**.

### Extend or replace it

Derive from `Border` and override `MeasureOverride`, `ArrangeOverride` or `OnRender`.

### Source

- `src/RPF.PresentationFramework/Border.cs`
- `src/RPF.PresentationFramework/Border.Rendering.cs`
- `src/RPF.PresentationFramework/Border.Geometry.cs`
- `src/RPF.PresentationFramework/Decorator.cs`

## See also

- [GroupBox](group-box.md), for a border with a title
- [StackPanel](stack-panel.md)
