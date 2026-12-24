# Thumb

[Docs](../README.md) > [Controls](README.md) > Thumb

**In one line:** A `Thumb` is a small control that the user drags, and it reports the distance moved.

It is the handle inside a scroll bar, a slider and a [GridSplitter](grid-splitter.md). Use it to build your own drag handles.

> [!TIP]
> **A lone `Thumb` is rarely needed.** To resize grid areas, use a [GridSplitter](grid-splitter.md). To pick a number, use a [Slider](slider.md).

## Drag a box on a canvas

This example moves a `Thumb` around a [Canvas](canvas.md).

```xml
<Canvas>
    <Thumb x:Name="Handle" Canvas.Left="20" Canvas.Top="20"
           Width="40" Height="40" DragDelta="OnDragDelta" />
</Canvas>
```

```csharp
private void OnDragDelta(object sender, DragDeltaEventArgs e)
{
    Canvas.SetLeft(Handle, Canvas.GetLeft(Handle) + e.HorizontalChange);
    Canvas.SetTop(Handle, Canvas.GetTop(Handle) + e.VerticalChange);
}
```

The event arguments are in `System.Windows.Controls.Primitives`.

## Follow the drag

A `Thumb` raises three events.

| Event | When |
| --- | --- |
| `DragStarted` | The user presses on the thumb. |
| `DragDelta` | The pointer moves while pressed. |
| `DragCompleted` | The drag ends. `Canceled` says whether the drag was stopped early. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    press(["1. The user presses the thumb"]):::neutral
    started["2. DragStarted"]:::view
    next{"What happens next?"}:::neutral
    delta["3. DragDelta"]:::view
    done(["4. DragCompleted, Canceled is false"]):::neutral
    canceled(["DragCompleted, Canceled is true"]):::neutral
    press --> started --> next
    next -->|"The pointer moves"| delta
    delta --> next
    next -->|"The user releases"| done
    next -->|"The drag is canceled"| canceled
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

`IsDragging` is `true` during a drag. `CancelDrag()` ends the drag early.

## Observe it reactively

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var moves = Handle.ObserveDragDelta()
    .Subscribe(e => Canvas.SetLeft(Handle, Canvas.GetLeft(Handle) + e.HorizontalChange));

var finishes = Handle.ObserveDragCompleted()
    .Subscribe(static e => Console.WriteLine(e.Canceled ? "Canceled" : "Done"));
```

This example moves the thumb and reports how each drag ended. See [the reactive guide](../reactive/README.md).

## Change how it looks

Give the thumb a [control template](../fundamentals/templates.md).

```xml
<Thumb>
    <Thumb.Template>
        <ControlTemplate TargetType="Thumb">
            <Border Background="SteelBlue" CornerRadius="20" />
        </ControlTemplate>
    </Thumb.Template>
</Thumb>
```

## Go deeper

See the [reference row](../reference/system-windows-controls-primitives.md) for `Thumb`.

### How it works

A left press starts a drag. The thumb sets `IsDragging`, then raises `DragStarted` with the press point inside the thumb.

Each pointer move raises `DragDelta` with the movement since the last one. A move of zero raises nothing. Release raises `DragCompleted` with the total movement from the start.

Disabling or hiding the thumb cancels the drag. So does moving it to a new parent, or losing the pointer. A canceled drag reports `Canceled` as `true`.

All three events bubble, so a parent can handle them for every thumb inside it. The thumb is not focusable and has no keyboard behavior. The automation peer reports the `Thumb` control type.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsDragging` | `bool`, read-only | `false` | `true` during a drag. |
| `CancelDrag()` | method | | Ends the drag as canceled. |
| `OnDraggingChanged` | protected method | | Called when `IsDragging` changes. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `CancelDrag` from another thread | `InvalidOperationException`. |
| `CancelDrag` with no drag | Nothing happens. |
| A drag event handler throws | The drag is canceled and the exception is thrown on. |

### Extend or replace it

A thumb has no template parts. Draw it with a control template. Triggers on `IsDragging` and `IsMouseOver` change its look.

### Differences from WPF

- `DragDelta` reports the movement since the last event. WPF reports the offset from the press point, which grows if the thumb does not move. Add up the values if you ported that code.
- The thumb does not call `CaptureMouse`. RPF still sends the moves to it until release.

### Source

- `src/RPF.PresentationFramework/Thumb.cs`

## See also

- [GridSplitter](grid-splitter.md)
- [ScrollBar](scroll-bar.md)
