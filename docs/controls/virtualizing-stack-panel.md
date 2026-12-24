# VirtualizingStackPanel

[Docs](../README.md) > [Controls](README.md) > VirtualizingStackPanel

**In one line:** A `VirtualizingStackPanel` is a stack panel that keeps long lists fast.

It creates elements only for the items you can see. This is [virtualization](virtualization.md).

> [!IMPORTANT]
> **Limit: use C# for these.** The portable XAML compiler does not accept `ItemsPanelTemplate`, `VirtualizingStackPanel`, `TreeView` or the `VirtualizingPanel` attached properties yet.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Items(["All your items"]):::vm --> Panel(["VirtualizingStackPanel"]):::model
    Panel -->|"In view"| Shown(["Element created"]):::view
    Panel -->|"Just outside the view"| Cached(["Element kept ready"]):::view
    Panel -->|"Far from the view"| None(["No element needed"]):::neutral
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Use a list that already has it

These [items controls](items-control.md) virtualize their rows by default: `ListBox`, `ListView` and `DataGrid`. You usually do nothing.

```xml
<ListBox x:Name="Messages" ItemsSource="{Binding Messages}" />
```

## Keep virtualization working

> [!WARNING]
> **Watch out: unlimited height.** A list inside a `StackPanel` or a `ScrollViewer` creates every item. Give the list a limited height.

- Keep the list's own scroll viewer. It needs `ScrollViewer.CanContentScroll` set to `True`, which `ListBox` sets already.
- Keep `VirtualizingPanel.IsVirtualizing` set to `True`.

## Virtualize a ComboBox or TreeView

`ComboBox` does not virtualize by default. Give it a virtualizing panel in C#.

```csharp
using System.Windows;
using System.Windows.Controls;

cities.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
```

See [items controls](items-control.md) for `ItemsPanelTemplate` and [templates](../fundamentals/templates.md) for `FrameworkElementFactory`.

`TreeView` does not virtualize by default either. Turn it on with an attached property.

```csharp
using System.Windows.Controls;

VirtualizingPanel.SetIsVirtualizing(folderTree, true);
```

## Reuse item elements

In `Recycling` mode, the panel reuses the [item container](items-control.md) of an item that scrolled away.

```csharp
using System.Windows.Controls;

VirtualizingPanel.SetVirtualizationMode(Messages, VirtualizationMode.Recycling);
```

> [!WARNING]
> **Watch out: containers are reused.** Do not keep state in a container that you need later. Keep it in your data instead.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `VirtualizingPanel.IsVirtualizing` | Turns virtualization on or off. |
| `VirtualizingPanel.VirtualizationMode` | `Standard` or `Recycling`. |
| `VirtualizingPanel.ScrollUnit` | Scrolls by `Item` or by `Pixel`. |
| `VirtualizingPanel.CacheLength` | Extra area kept ready before and after the view. |
| `VirtualizingPanel.CacheLengthUnit` | Measures the cache in items, pages or pixels. |
| `VirtualizingPanel.IsVirtualizingWhenGrouping` | Virtualizes a grouped list. The default is `False`. |
| `VirtualizingStackPanel.CleanUpVirtualizedItem` | Raised before the panel removes a container. |

## Observe it reactively

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

var subscription = VirtualizingPanel.ObserveVirtualizationMode(Messages)
    .Subscribe(static mode => Debug.WriteLine(mode));
```

This example writes the virtualization mode when it changes. See [the reactive guide](../reactive/README.md).

## Find the element of an item

`ItemContainerGenerator` is the part of an items control that creates containers. It returns `null` for an item that has no container. That is true for items out of view, and before the list has been laid out.

```csharp
Messages.ScrollIntoView(message);
Messages.UpdateLayout();
var container = Messages.ItemContainerGenerator.ContainerFromItem(message);
```

## Go deeper

The types are [`VirtualizingStackPanel`](../reference/system-windows-controls-data-grid-and-lists.md) and its base, [`VirtualizingPanel`](../reference/system-windows-controls-data-grid-and-lists.md). [UI virtualization](virtualization.md) explains how containers are created and released.

### How it works

The panel measures each child with no limit along the stack. Across the stack it offers the available size, or no limit if that direction scrolls. It places children one after another, shifted by the scroll offset. Each child gets the larger of the panel size and the widest child across the stack.

It virtualizes only when all of these are true:

- It is the items panel of an items control.
- `IsVirtualizing` is `true` on that control.
- A `ScrollViewer` with `CanContentScroll` owns it.
- The available length along the stack is finite.

A panel you fill yourself lays out all its children. A panel that gets an unlimited length creates every container.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Vertical` | The stacking direction. A change asks for a new measure. |
| `CleanUpVirtualizedItem` | routed event, direct | none | Raised on the items control. Set `Cancel` to keep the container. |
| `BringIndexIntoViewPublic(index)` | method | none | Creates the container and scrolls to it. |
| `GetItemOffset(child)` | method | none | The index of a child, or its offset in pixels. |

The panel also implements `IScrollInfo`. The offsets count items with `ScrollUnit.Item`, and pixels with `ScrollUnit.Pixel`. Across the stack they are always pixels.

| Step | Item units | Pixel units |
| --- | --- | --- |
| Line | 1 item | 16 units |
| Wheel notch | The system wheel lines, as items | The system wheel lines times 16 |
| Page | The viewport | The viewport |

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| `SetVerticalOffset` or `SetHorizontalOffset` with `NaN` | `ArgumentOutOfRangeException` |
| A negative offset | It becomes `0`. |
| `double.PositiveInfinity` | It scrolls to the end. |
| A fraction in item units | It is rounded down to a whole item. |
| `BringIndexIntoViewPublic` with a bad index | `ArgumentOutOfRangeException` |
| `GetItemOffset` for an element that is not a child | `ArgumentOutOfRangeException` |
| `MakeVisible` for a visual outside the panel | It returns `Rect.Empty`. |

### Performance

The `Extent` of a long list is an estimate until the panel has measured its items. In pixel units, the scroll bar size can change as you scroll. Equal row heights make offset lookups cheaper.

### Extend or replace it

Derive from `VirtualizingStackPanel` to keep on-demand creation. You can override `OnCleanUpVirtualizedItem`, `OnViewportSizeChanged`, `OnViewportOffsetChanged` and the scroll methods, such as `LineDown`.

### Differences from WPF

- Only `VirtualizingStackPanel` and panels derived from it create items on demand. Another `VirtualizingPanel` subclass receives every container. `DataGrid` cell panels are the exception.
- RPF creates the cache in the same layout pass as the visible items. WPF creates the cache later, at low priority.
- A reset of the item list keeps containers for items that are still there. WPF clears them all.

### Source

- `src/RPF.PresentationFramework/Controls/VirtualizingStackPanel.cs`
- `src/RPF.PresentationFramework/Controls/VirtualizingStackPanel.Generation.cs`
- `src/RPF.PresentationFramework/Controls/VirtualizingStackPanel.Hierarchical.cs`

## See also

- [UI virtualization](virtualization.md)
- [ScrollViewer](scroll-viewer.md)
- [StackPanel](stack-panel.md)
