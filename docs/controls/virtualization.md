# UI virtualization

[Docs](../README.md) > [Controls](README.md) > UI virtualization

**In one line:** UI virtualization means a list creates controls only for the items you can see.

A list with a hundred thousand items then stays quick and uses far less memory.

## Use a list that already virtualizes

`ListBox`, `ListView` and `DataGrid` virtualize by default. You usually do nothing.

```xml
<ListBox ItemsSource="{Binding Messages}" />
```

> [!NOTE]
> Virtualization **saves controls, not data**. Your whole collection is still in memory.

## Understand which part does the work

A list wraps each item in an [item container](items-control.md), such as a `ListBoxItem`. A [VirtualizingStackPanel](virtualizing-stack-panel.md) does the work. As you scroll, it creates containers for items that come into view. It removes the ones that leave.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    All(["All items in your collection"]):::vm --> Panel(["VirtualizingStackPanel"]):::model
    Panel -->|"in view or in the cache"| Container(["Item container"]):::view
    Container -->|"scrolls far away"| Mode(["VirtualizationMode"])
    Mode -->|"Recycling"| Reuse(["Reused for another item"]):::view
    Mode -->|"Standard"| Drop(["Discarded"]):::neutral
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Turn virtualization on or off

`VirtualizingPanel` has attached properties that control this. Set them on the list.

> [!IMPORTANT]
> **Limit: set these in C#.** The portable XAML compiler does not accept the `VirtualizingPanel` attached properties or [`ItemsPanelTemplate`](items-control.md) yet.

```csharp
using System.Windows.Controls;

VirtualizingPanel.SetIsVirtualizing(MessageList, false);
```

`MessageList` is a `ListBox` with `x:Name="MessageList"`. Set these properties before the list first shows.

`TreeView` starts with virtualization off. Turn it on for a large tree:

```csharp
VirtualizingPanel.SetIsVirtualizing(folderTree, true);
```

A `ComboBox` creates every item by default. Give it a virtualizing panel:

```csharp
using System.Windows;
using System.Windows.Controls;

StationBox.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
```

## Reuse containers

`VirtualizationMode` says what happens to a container that scrolls out of view.

| Mode | What happens |
| --- | --- |
| `Standard` | The panel discards it and creates a new one later. |
| `Recycling` | The panel reuses it for another item. |

```csharp
VirtualizingPanel.SetVirtualizationMode(MessageList, VirtualizationMode.Recycling);
```

`Recycling` creates fewer controls while you scroll. `DataGrid` uses it by default.

> [!WARNING]
> **Watch out: old state on new items.** A reused container can carry old state to a new item. Keep state, such as a check mark, in your data object and bind to it.

## Avoid turning it off by accident

Virtualization stops working in these cases:

| Cause | What to do |
| --- | --- |
| The list has unlimited height, for example inside a `StackPanel` or another `ScrollViewer`. | Put the list in a `Grid` row, or set its `Height`. |
| `ScrollViewer.CanContentScroll` is `False` on the list. | Leave it `True`. |
| The list uses a panel that does not virtualize, such as `WrapPanel` or `StackPanel`. | Use a `VirtualizingStackPanel`. |
| The list is grouped. | Set `IsVirtualizingWhenGrouping` to `true`. |
| `IsVirtualizing` is `false`. | Set it to `true`. |

```csharp
VirtualizingPanel.SetIsVirtualizingWhenGrouping(MessageList, true);
```

A grouped list shows its items under headings. See [ItemsControl](items-control.md).

## Change how scrolling works

`ScrollUnit` chooses whether the list scrolls by whole items or by pixels:

```csharp
VirtualizingPanel.SetScrollUnit(MessageList, ScrollUnit.Pixel);
```

A cache is an extra area before and after the view where containers stay ready. A list keeps one item each way by default. A `TreeView` keeps one page each way.

```csharp
VirtualizingPanel.SetCacheLengthUnit(MessageList, VirtualizationCacheLengthUnit.Item);
VirtualizingPanel.SetCacheLength(MessageList, new VirtualizationCacheLength(20));
```

A larger cache scrolls more smoothly but creates more controls.

## Reach an item that has no container

An item out of view has no container. Scroll to it first, then ask for the container:

```csharp
MessageList.ScrollIntoView(message);
MessageList.UpdateLayout();
var container = MessageList.ItemContainerGenerator.ContainerFromItem(message) as ListBoxItem;
```

`ItemContainerGenerator` is the part of a list that creates containers. It returns `null` for an item that has none.

## Look up the attached properties

| Property | What it does | Default |
| --- | --- | --- |
| `IsVirtualizing` | Turns virtualization on or off. | `true`, but `false` on `TreeView` |
| `VirtualizationMode` | `Standard` or `Recycling`. | `Standard`, but `Recycling` on `DataGrid` |
| `IsVirtualizingWhenGrouping` | Virtualizes a grouped list. | `false` |
| `ScrollUnit` | Scroll by `Item` or `Pixel`. | `Item` |
| `CacheLength` | Size of the cache. | 1 |
| `CacheLengthUnit` | `Item`, `Page` or `Pixel`. | `Page`, but a list that does not set it counts in items |

All of them belong to `VirtualizingPanel`. `DataGrid` also has `EnableRowVirtualization` (default `true`) and `EnableColumnVirtualization` (default `false`). See [DataGrid](data-grid.md).

## Observe it reactively

This example writes the virtualization mode when it changes.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

var subscription = VirtualizingPanel.ObserveVirtualizationMode(MessageList)
    .Subscribe(static mode => Debug.WriteLine(mode));
```

`VirtualizingPanel.ObserveIsVirtualizing(element)` and `ObserveScrollUnit(element)` work the same way.

## Go deeper

The settings live on [`VirtualizingPanel`](../reference/system-windows-controls-data-grid-and-lists.md).

### How it works

A list keeps a container only for some items. The panel asks `ItemContainerGenerator` for them during layout:

1. The panel finds the first item in view from the scroll offset.
2. In `Recycling` mode, it releases the containers outside the view and cache.
3. It creates containers forward until the view and the cache after it are full.
4. It creates containers for the cache before the view.
5. In `Standard` mode, it schedules a clean-up at `Background` dispatcher priority.

A released container goes through `ClearContainerForItemOverride`. A reused one is prepared again through `PrepareContainerForItemOverride`. Reuse is first in, first out.

In `Standard` mode, old containers stay until there are many of them. The clean-up removes them once the extras exceed twice the view and cache.

The panel never releases these containers:

- A container that holds keyboard focus.
- An item that is its own container, such as a `ListBoxItem` in `Items`.
- A container that `ScrollIntoView` is bringing into view.
- A container with `VirtualizingPanel.IsContainerVirtualizable` set to `false`.
- A container whose `CleanUpVirtualizedItem` event was canceled.

Grouped lists and trees virtualize level by level. Each group or `TreeViewItem` passes its share of the view to the panel inside it. See [VirtualizingStackPanel](virtualizing-stack-panel.md) for measuring and scrolling.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsContainerVirtualizable` | `bool` | `true` | Set on one container. `false` stops the panel releasing it. |
| `CacheLength` | `VirtualizationCacheLength` | `1` before, `1` after | Takes one number, or one for each side. |
| `ScrollUnit` | `ScrollUnit` | `Item` | `Pixel` for a `TreeView`, and for a grouped list that does not set it. |

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| Change `VirtualizationMode` after the list was measured | `InvalidOperationException` |
| Set a negative `CacheLength` | `ArgumentException` |
| Create a `VirtualizationCacheLength` with `NaN` | `ArgumentException` |
| `IsVirtualizingWhenGrouping` while `IsVirtualizing` is `false` | The value reads as `false`. |
| `DataGrid.EnableRowVirtualization` is set | It overrides `IsVirtualizing` on the grid. |

### Performance

Creating and preparing a container is the main cost that virtualization avoids. `Recycling` also avoids creating new ones during scrolling.

The panel remembers the height of each container it has measured. It estimates the rest from the average. When all heights match, finding an item by offset is a single calculation. When they differ, it adds the heights one item at a time, so very long lists cost more.

### Extend or replace it

Only `VirtualizingStackPanel`, classes derived from it and the `DataGrid` cell panels create items on demand. Another subclass of `VirtualizingPanel` receives every container.

### Differences from WPF

- A panel you derive directly from `VirtualizingPanel` does not virtualize.
- RPF fills the cache in the same layout pass as the visible items. WPF fills it later, at low priority.
- A reset of the item list keeps containers for items that are still there. WPF clears them all.

### Source

- `src/RPF.PresentationFramework/Controls/VirtualizingPanel.cs`
- `src/RPF.PresentationFramework/Controls/VirtualizingStackPanel.Generation.cs`
- `src/RPF.PresentationFramework/ItemContainerCoordinator.OnDemand.cs`
- `src/RPF.PresentationFramework/Controls/ItemContainerLengths.cs`

## See also

- [VirtualizingStackPanel](virtualizing-stack-panel.md)
- [ListBox](list-box.md)
- [ScrollViewer](scroll-viewer.md)
