# StackPanel

[Docs](../README.md) > [Controls](README.md) > StackPanel

**In one line:** A `StackPanel` places its child elements one after another, in a column or a row.

## Stack buttons in a column

```xml
<StackPanel>
    <Button Content="New" />
    <Button Content="Open" />
    <Button Content="Save" />
</StackPanel>
```

## Put the items side by side

```xml
<StackPanel Orientation="Horizontal">
    <Button Content="OK" Margin="0,0,8,0" />
    <Button Content="Cancel" />
</StackPanel>
```

`Margin` is the empty space around an element.

## Control the size of the children

A `StackPanel` gives each child as much space as it wants in the stacking direction. In the other direction, the child stretches to the panel by default.

Set `HorizontalAlignment` or `VerticalAlignment` on a child to stop it stretching.

```xml
<Button Content="Help" HorizontalAlignment="Left" />
```

> [!WARNING]
> **Watch out: nothing fills the rest.** The stacking direction has no limit, so a child cannot fill the space that is left. Use a [Grid](grid.md) with a `*` row for that.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Need(["How should children sit?"]):::neutral
    Need -->|"One column or row"| Stack(["StackPanel"]):::view
    Need -->|"Rows that wrap"| Wrap(["WrapPanel"]):::view
    Need -->|"Against the edges"| Dock(["DockPanel"]):::view
    Need -->|"In rows and columns"| Cells(["Grid"]):::view
    Need -->|"At exact positions"| Free(["Canvas"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Scroll a long stack

Put the panel inside a [ScrollViewer](scroll-viewer.md).

```xml
<ScrollViewer>
    <StackPanel x:Name="Messages" />
</ScrollViewer>
```

> [!TIP]
> For hundreds or thousands of items, use a list control with a **[VirtualizingStackPanel](virtualizing-stack-panel.md)** instead.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Orientation` | `Vertical` (the default) or `Horizontal`. |
| `Children` | The elements in the panel. |
| `Background` | The brush painted behind the children. |

## Observe it reactively

```csharp
using ReactiveUI.Primitives;

var subscription = toolbar.ObserveOrientation()
    .Subscribe(static orientation => Console.WriteLine(orientation));
```

This example writes the orientation when it changes. See [the reactive guide](../reactive/README.md).

## Go deeper

See the [reference row](../reference/system-windows-controls.md) for `StackPanel`.

### How it works

Measure gives each child infinite room in the stacking direction. In the other direction it gives the panel's own room. The panel asks for the sum of the sizes along the stack and the largest size across it.

Arrange places the children one after another. Each child gets its desired size along the stack and the full panel size across. A collapsed child takes no room.

### Scrolling

`StackPanel` implements `IScrollInfo`. A `ScrollViewer` uses it when its `CanContentScroll` is `true`.

| Member | Step |
| --- | --- |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | 16 device-independent units. |
| `MouseWheelUp` and the other wheel methods | The system's wheel lines, 16 units each. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | One viewport. |

While it scrolls, the panel measures with infinite room in any direction that can scroll. `MakeVisible` moves the offsets until a child rectangle shows.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `SetHorizontalOffset` or `SetVerticalOffset` with `NaN` | `ArgumentOutOfRangeException`. |
| Offset below zero or past the end | Limited to the scroll range. |
| `MakeVisible` with an element that is not a child of the panel | Returns `Rect.Empty`. |
| `Orientation` set to a value that is not defined | Accepted. It lays out as `Horizontal`. |

### Performance

Every child is measured and arranged, visible or not. Use a [VirtualizingStackPanel](virtualizing-stack-panel.md) for long lists.

### Differences from WPF

- The panel scrolls by device-independent units, not by items, even when `CanContentScroll` is `true`.
- WPF rejects an invalid `Orientation` value. RPF does not.

### Source

- `src/RPF.PresentationFramework/StackPanel.cs`
- `src/RPF.PresentationFramework/StackPanel.Scroll.cs`

## See also

- [Grid](grid.md)
- [WrapPanel](wrap-panel.md)
- [DockPanel](dock-panel.md)
