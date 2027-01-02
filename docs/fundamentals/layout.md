# Layout

[Docs](../README.md) > [Fundamentals](README.md) > Layout

**In one line:** layout is the process that gives every element a size and a position.

You describe what you want with panels and a few properties. The system does the sums and repeats them when the window changes size.

## Arrange elements with a panel

A panel is an element that arranges its child elements, such as a `Grid` or a `StackPanel`.

```xml
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="Auto" />
        <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>
    <TextBlock Text="Name" Margin="4" />
    <TextBox Grid.Column="1" Margin="4" />
</Grid>
```

| Panel | How it arranges |
| --- | --- |
| [Grid](../controls/grid.md) | Rows and columns. |
| [StackPanel](../controls/stack-panel.md) | One after another, down or across. |
| [DockPanel](../controls/dock-panel.md) | Against the sides, with the last child filling the rest. |
| [WrapPanel](../controls/wrap-panel.md) | In a line that wraps when full. |
| [Canvas](../controls/canvas.md) | At points that you give. |
| [UniformGrid](../controls/uniform-grid.md) | Cells of equal size. |

## Share space in a Grid

A row or column can have three kinds of size.

| Size | Meaning |
| --- | --- |
| `100` | A fixed number of units. |
| `Auto` | Just big enough for its content. |
| `*` or `2*` | A share of the space left over. `2*` gets twice as much as `*`. |

Star sizing is sharing out the leftover space with `*`.

A device-independent unit is the unit of every size and position. One unit is 1/96 of an inch, so your layout looks the same size on every screen.

## Size and space one element

| Property | What it does |
| --- | --- |
| `Width`, `Height` | Ask for an exact size. |
| `MinWidth`, `MaxWidth` | Set limits. |
| `Margin` | Space outside the element. |
| `Padding` | Space inside a control, around its content. |
| `HorizontalAlignment` | `Left`, `Center`, `Right` or `Stretch`. |
| `VerticalAlignment` | `Top`, `Center`, `Bottom` or `Stretch`. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    subgraph Parent["Parent panel"]
        subgraph Margin["Margin: space outside the button"]
            subgraph Element["Button"]
                subgraph Padding["Padding: space inside the button"]
                    Content(["Content"]):::view
                end
            end
        end
    end
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
```

`Margin` takes one, two or four numbers:

```xml
<Button Margin="8" Content="All sides" />
<Button Margin="8,4" Content="Left and right 8, top and bottom 4" />
<Button Margin="8,4,0,2" Content="Left, top, right, bottom" />
```

> [!TIP]
> **Leave `Width` and `Height` unset.** Do this when you can. Then the layout adapts to text of any length and windows of any size.

## Hide an element

`Visibility` has three values.

| Value | Is it drawn? | Does it take space? |
| --- | --- | --- |
| `Visible` | Yes | Yes |
| `Hidden` | No | Yes |
| `Collapsed` | No | No |

## Scroll content that does not fit

Wrap content in a [ScrollViewer](../controls/scroll-viewer.md).

> [!WARNING]
> **Watch out: a `StackPanel` never scrolls by itself.** It gives its children unlimited room in the direction it stacks.

## Observe the size reactively

`Width` is what you ask for. `ActualWidth` is what you got after layout. This example hides a sidebar in a narrow panel.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = panel.ObserveActualWidth()
    .Subscribe(width => sidebar.Visibility = width < 500 ? Visibility.Collapsed : Visibility.Visible);

subscription.Dispose();
```

`ObserveSizeChanged` gives the `SizeChanged` event.

## Go deeper

### How it works

Measure and arrange are the two passes of the layout system.

1. Measure. Each parent offers every child some space. The child replies with the size it wants, in `DesiredSize`.
2. Arrange. Each parent gives every child a final rectangle. The child draws itself inside it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Offer(["Measure: parent offers space"]):::model --> Want(["Child sets DesiredSize"]):::view
    Want --> Place(["Arrange: parent gives a rectangle"]):::model
    Place --> Draw(["Child draws inside it"]):::view
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

Changing a layout property marks the element so that these passes run again. You can ask for this with `InvalidateMeasure` or `InvalidateArrange`.

Each dispatcher keeps one queue of elements to measure and one to arrange. A layout update runs at `Render` priority.

1. It measures queued elements, the ones nearest the root first.
2. It arranges queued elements when no measure is waiting.
3. It raises `SizeChanged` for elements whose `RenderSize` changed.
4. It raises `LayoutUpdated`.

`Measure` returns early when the element is valid and the offered size is the same. `Arrange` does the same for an equal rectangle. `FrameworkElement` handles `Margin`, size limits, alignment and rounding around your `MeasureOverride` and `ArrangeOverride`.

One update, such as a call to `UpdateLayout`, runs until every element is laid out. Elements that keep asking for layout would hold it for ever. So an update stops after 153 rounds, or when one measure or arrange step has run for about 300 milliseconds. The rest then runs later at `Background` priority.

### What invalidates layout

| Cause | Effect |
| --- | --- |
| A property with `AffectsMeasure` or `AffectsArrange` changes | That pass is queued for the element. |
| A property with `AffectsParentMeasure` or `AffectsParentArrange` changes | That pass is queued for the visual parent. |
| A child's `DesiredSize` changes | The parent's `OnChildDesiredSizeChanged` measures the parent again. |
| `Visibility` changes to or from `Collapsed` | The parent measures again. |
| `Visibility` changes between `Visible` and `Hidden` | The element only draws again. |
| `InvalidateVisual` | Arrange is queued. |

[Dependency properties](dependency-properties.md#performance) explains when a property without layout flags still measures again.

### Every option

| Member | Default | Effect |
| --- | --- | --- |
| `UpdateLayout()` | | Runs the queued layout now. |
| `DesiredSize` | | The size the element asked for. A collapsed element reports zero. |
| `RenderSize`, `ActualWidth`, `ActualHeight` | | The size after arrange. |
| `UseLayoutRounding` | `false`, inherited | Rounds sizes to whole screen pixels. |
| `ClipToBounds` | `false` | Cuts drawing at the element's edges. |
| `LayoutTransform` | `Transform.Identity` | Transforms the element before measure. |
| `SizeChanged`, `LayoutUpdated` | | Report the end of layout. |

See `UIElement` in [the core types](../reference/system-windows-core.md) and `FrameworkElement` in [the framework core types](../reference/system-windows-framework.md).

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Width` or `Height` is negative or infinite | `ArgumentException`. `NaN` means automatic. |
| `MinWidth` or `MinHeight` is negative, `NaN` or infinite | `ArgumentException`. |
| `MaxWidth` or `MaxHeight` is negative or `NaN` | `ArgumentException`. |
| `new Size` with a negative side | `ArgumentException`. |
| `Measure` or `Arrange` before the element is in a window | It runs. |
| The element is `Collapsed` | `Measure` and `Arrange` skip your overrides. |
| Your override throws | The exception reaches the caller. A later update measures the whole tree again. |

> [!WARNING]
> **Watch out: return a finite size from `MeasureOverride`.** The offered size can be infinite. RPF does not check your result for infinity or `NaN`.

### Threading

Call `Measure`, `Arrange`, `UpdateLayout` and the `Invalidate` methods on the element's UI thread. Another thread gets `InvalidOperationException`.

### Performance

- Invalidating marks and queues an element. The work runs once, in the next update.
- `UpdateLayout` runs that work at once, so avoid it in a loop.
- `AffectsArrange` or `AffectsRender` costs less than `AffectsMeasure`, because it skips measure.

### Extend or replace it

Derive from `Panel` and override both passes. This panel places each child one step down and to the right.

```csharp
using System.Windows;
using System.Windows.Controls;

namespace HelloApp;

public class CascadePanel : Panel
{
    private const double Step = 24;

    protected override Size MeasureOverride(Size availableSize)
    {
        var total = new Size();
        for (var index = 0; index < InternalChildren.Count; index++)
        {
            var child = InternalChildren[index];
            child.Measure(availableSize);
            total.Width = Math.Max(total.Width, (index * Step) + child.DesiredSize.Width);
            total.Height = Math.Max(total.Height, (index * Step) + child.DesiredSize.Height);
        }

        return total;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        for (var index = 0; index < InternalChildren.Count; index++)
        {
            var child = InternalChildren[index];
            child.Arrange(new Rect(new Point(index * Step, index * Step), child.DesiredSize));
        }

        return finalSize;
    }
}
```

```xml
<local:CascadePanel xmlns:local="clr-namespace:HelloApp">
    <Button Content="One" />
    <Button Content="Two" />
</local:CascadePanel>
```

Set `UseLayoutRounding` to `True` on the window in C# if lines look blurry.

Override `OnChildDesiredSizeChanged` to control whether a child's new size measures your element again. Override `OnRenderSizeChanged` to react after arrange.

### Differences from WPF

- WPF throws when `MeasureOverride` returns an infinite or `NaN` size. RPF does not check this.

### Source

- `src/RPF.PresentationCore/UIElement.cs`
- `src/RPF.PresentationCore/UIElement.LayoutQueue.cs`
- `src/RPF.PresentationCore/UIElement.LayoutInvalidation.cs`
- `src/RPF.PresentationFramework/FrameworkElement.LayoutCore.cs`
- `src/RPF.PresentationFramework/FrameworkElement.LayoutOverrides.cs`

## See also

- [Grid](../controls/grid.md)
- [Attached properties](attached-properties.md)
- [Controls](../controls/README.md)
- [Transforms](../graphics/transforms.md)
