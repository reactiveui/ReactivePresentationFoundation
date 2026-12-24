# DockPanel

[Docs](../README.md) > [Controls](README.md) > DockPanel

**In one line:** a `DockPanel` attaches each child to an edge, for menus, status bars and main content.

## Build a typical window layout

```xml
<DockPanel>
    <Menu DockPanel.Dock="Top">
        <MenuItem Header="_File" />
    </Menu>
    <Border DockPanel.Dock="Bottom" Padding="4">
        <TextBlock Text="Ready" />
    </Border>
    <ListBox DockPanel.Dock="Left" Width="160" />
    <TextBox />
</DockPanel>
```

`DockPanel.Dock` is an attached property.

The last child fills the space that is left. Here that is the `TextBox`.

## Write the children in the right order

> [!NOTE]
> The panel places children **in the order you write them**. Each child takes space from what is left.

A menu written first gets the full width. A list written before the menu would sit beside the menu instead.

![A DockPanel with five children numbered in the order they are written. The first docks to the top and the second to the bottom, both at full width. The third docks left and the fourth right, between them. The last child fills the middle.](../images/controls/dock-panel-edges.jpg)

## Stop the last child from filling

```xml
<DockPanel LastChildFill="False">
```

## Change the edge from code

```csharp
DockPanel.SetDock(toolbar, Dock.Bottom);
```

## Most used members

| Member | What it does |
| --- | --- |
| `DockPanel.Dock` | `Left` (the default), `Top`, `Right` or `Bottom`. |
| `LastChildFill` | Whether the last child fills the rest. The default is `True`. |

## Add a status bar

The example above uses a `Border` as a simple status line. WPF also has a [StatusBar](status-bar.md) control.

> [!IMPORTANT]
> **Limit: create `StatusBar` in C#.** The portable XAML compiler does not accept the element yet.

```csharp
var status = new StatusBar();
status.Items.Add("Ready");
DockPanel.SetDock(status, Dock.Bottom);
layout.Children.Insert(0, status);
```

Here `layout` is the `DockPanel`. The status bar goes first, so it gets the full width.

## Observe it reactively

This example writes the edge each time the toolbar moves.

```csharp
using ReactiveUI.Primitives;

var subscription = DockPanel.ObserveDock(toolbar)
    .Subscribe(static dock => Console.WriteLine($"Docked {dock}"));
```

## Go deeper

[`DockPanel`](../reference/system-windows-controls.md) derives from `Panel`.

### How it works

`MeasureOverride` measures the children in order. Each child gets the space that earlier children did not use, and never less than zero. A child docked left or right uses width. A child docked top or bottom uses height.

The desired size is large enough for the docked edges plus the largest child across them.

`ArrangeOverride` follows the same order. A docked child gets its desired size along the dock side and all the remaining space across it. With `LastChildFill`, the last child gets the remaining rectangle, and its `Dock` value is ignored.

The last child is the last one in `Children`, even when it is collapsed.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `SetDock` with a value outside the `Dock` enum | `ArgumentException`. |
| `GetDock` or `SetDock` with a `null` element | `ArgumentNullException`. |
| Children need more space than the panel has | Later children get a width or height of zero. |
| `Dock` changes on a child | The panel measures again. |
| `LastChildFill` changes | The panel only arranges again. |

### Source

- `src/RPF.PresentationFramework/DockPanel.cs`

## See also

- [Grid](grid.md)
- [StackPanel](stack-panel.md)
