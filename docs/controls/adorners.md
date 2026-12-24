# Adorners

[Docs](../README.md) > [Controls](README.md) > Adorners

**In one line:** an adorner draws on top of an element without changing it, for example a resize handle.

Use adorners for resize handles, selection outlines and warning marks. Three classes work together.

| Class | Role |
| --- | --- |
| `Adorner` | The drawing. You write a subclass. |
| `AdornerLayer` | The layer that holds adorners and draws them above elements. |
| `AdornerDecorator` | An element that creates an adorner layer for its child. |

## Draw a red dot on an element

```csharp
public sealed class DotAdorner(UIElement adorned) : Adorner(adorned)
{
    protected override void OnRender(DrawingContext drawing)
    {
        var corner = new Point(AdornedElement.RenderSize.Width, 0);
        drawing.DrawEllipse(Brushes.Red, null, corner, 5, 5);
    }
}
```

Add it to the layer above the element.

```csharp
var layer = AdornerLayer.GetAdornerLayer(inbox);
layer?.Add(new DotAdorner(inbox) { IsHitTestVisible = false });
```

> [!WARNING]
> **Watch out: no layer yet.** `GetAdornerLayer` returns `null` if no layer exists above the element yet. Call it after the element is loaded.

Setting `IsHitTestVisible` to `false` lets clicks pass through to the element.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    decorator(["AdornerDecorator"]):::neutral
    element(["Your element"]):::neutral
    layer(["AdornerLayer"]):::neutral
    adorner(["Your Adorner"]):::view
    decorator -->|"holds"| element
    decorator -->|"creates"| layer
    layer -->|"holds"| adorner
    adorner -->|"draws on top of"| element
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Remove or redraw adorners

```csharp
foreach (var adorner in layer.GetAdorners(inbox) ?? [])
{
    layer.Remove(adorner);
}

layer.Update(inbox);
```

`Update` places the adorners again. To redraw one after your data changes, call its `InvalidateVisual`.

## Choose where the layer comes from

A normal window has an adorner layer already. A control template can have its own.

Add an `AdornerDecorator` when you need a layer in a particular place, for example inside a popup.

> [!IMPORTANT]
> **Limit: create `AdornerDecorator` in C#.** The portable XAML compiler does not accept the element yet.

```csharp
var nameBox = new TextBox();
var decorator = new AdornerDecorator { Child = nameBox };
popup.Child = decorator;
```

## Most used members

| Member | What it does |
| --- | --- |
| `Adorner.AdornedElement` | The element being decorated. |
| `Adorner.IsClipEnabled` | Asks to cut the adorner to the element. RPF stores it but does not apply it yet. |
| `Adorner.GetDesiredTransform` | Moves or turns the adorner. |
| `AdornerLayer.Add`, `Remove` | Adds or removes an adorner. |
| `AdornerLayer.GetAdorners` | Lists adorners on an element. |

## Observe it reactively

Adorners have no generated members of their own. This example watches the size of the adorned element and calls `Update`.

```csharp
using ReactiveUI.Primitives;

var subscription = inbox.ObserveSizeChanged()
    .Subscribe(_ => AdornerLayer.GetAdornerLayer(inbox)?.Update(inbox));
```

## Go deeper

The three types are in `System.Windows.Documents`. See the [adorner reference rows](../reference/system-windows-documents.md#adorners).

### How it works

1. `GetAdornerLayer` walks up the visual parents. It returns the layer of the first `AdornerDecorator` or `ScrollContentPresenter`.
2. `Add` makes the adorner a visual child of the layer.
3. The layer measures each adorner. The default size is the render size of the adorned element.
4. It arranges the adorner at its desired size.
5. It passes the element-to-layer transform to `GetDesiredTransform` and applies the result.

The layer watches layout and redraws below its parent. It moves an adorner when the element moves, scales or turns. An element that changes size is measured again. When the element leaves the decorated tree, the layer removes its adorners.

### Every option

| Member | Notes |
| --- | --- |
| `AdornerLayer.Add` | A later adorner draws on top. |
| `AdornerLayer.Remove` | Does nothing if the adorner is not there. |
| `AdornerLayer.GetAdorners` | Returns `null`, not an empty array, when there are none. |
| `AdornerLayer.Update()` | Arranges all adorners again. |
| `AdornerLayer.Update(element)` | Arranges the layer again, the same as `Update()`. |
| `AdornerLayer.AdornerHitTest` | Returns the topmost adorner at a point, in layer coordinates. |

`Update` only asks the layer to arrange again. It does not ask an adorner to draw again.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `new` adorner with a `null` element | `ArgumentNullException` |
| Adding an adorner twice | `ArgumentException` |
| No decorator or scroll presenter above | `GetAdornerLayer` returns `null`. |
| `AdornerHitTest` on a hidden or disabled adorner | It is still returned. The test uses bounds only. |

### Performance

The layer asks for no space and returns an empty size from measure. Each move of an adorned element asks the adorner for a new transform. An unmoved element is skipped.

### Extend or replace it

Override `OnRender` to draw, or add visual children and override `MeasureOverride` and `ArrangeOverride`. Override `GetDesiredTransform` to offset or cancel a transform. `AdornerLayer` has no public constructor, so get one from a decorator or scroll presenter.

### Source

- `src/RPF.PresentationFramework/Adorner.cs`
- `src/RPF.PresentationFramework/AdornerLayer.cs`
- `src/RPF.PresentationFramework/AdornerDecorator.cs`

## See also

- [Custom controls](custom-controls.md)
- [Popup](popup.md), for content that can leave the window
