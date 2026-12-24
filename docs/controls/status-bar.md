# StatusBar

[Docs](../README.md) > [Controls](README.md) > StatusBar

**In one line:** A `StatusBar` is a strip that shows short facts, such as a line number or progress.

It usually sits at the bottom of a window.

## Add a status bar

Put a named layout panel in your window:

```xml
<DockPanel x:Name="Root">
    <TextBox />
</DockPanel>
```

Then create the status bar in C#.

> [!IMPORTANT]
> **Limit: create `StatusBar` in C#.** The portable XAML compiler does not accept `StatusBar` or `StatusBarItem` yet.

```csharp
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

var status = new TextBlock { Text = "Ready" };

var statusBar = new StatusBar();
statusBar.Items.Add(new StatusBarItem { Content = status });
DockPanel.SetDock(statusBar, Dock.Bottom);
Root.Children.Insert(0, statusBar);

status.Text = "Saved";
```

The status bar goes first, so the text box fills the space that is left. See [DockPanel](dock-panel.md).

`StatusBar` and `StatusBarItem` are in the `System.Windows.Controls.Primitives` namespace.

## Place items on both sides

A status bar lays out its items with a `DockPanel`. Set the dock side of an item. The last item fills the remaining space.

```csharp
var encoding = new StatusBarItem { Content = "UTF-8" };
DockPanel.SetDock(encoding, Dock.Right);

statusBar.Items.Add(encoding);
statusBar.Items.Add(new Separator());
statusBar.Items.Add(new StatusBarItem
{
    Content = new ProgressBar { Width = 120, Height = 12, IsIndeterminate = true },
});
```

A `StatusBarItem` is the wrapper around one piece of the bar. If you add some other element, the bar wraps it for you.

![A status bar along the bottom of a window. Its items are Ready, a separator and a progress bar on the left, and UTF-8 on the right.](../images/controls/status-bar-parts.jpg)

See [ProgressBar](progress-bar.md).

## Bind the contents

Bind an item's `Content` to keep its text up to date.

```csharp
using System.Windows.Data;

var message = new StatusBarItem();
message.SetBinding(ContentControl.ContentProperty, new Binding("Message"));
statusBar.Items.Add(message);
```

See [data binding](../data/data-binding.md). You can also set `ItemsSource` and an `ItemTemplate`, as with any [ItemsControl](items-control.md).

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Items`, `ItemsSource` | The pieces of the bar. |
| `ItemTemplate` | How data items look. |
| `ItemsPanel` | Replaces the default `DockPanel`. |
| `ItemContainerStyle` | A style for every `StatusBarItem`. |
| `StatusBar.SeparatorStyleKey` | The key of the style for a `Separator` in a status bar. |

## Watch values reactively

A status bar usually has nothing to watch itself. Observe the data it shows, or a control inside it. See [the reactive guide](../reactive/README.md).

## Go deeper

See the [reference row](../reference/system-windows-controls-primitives.md) for `StatusBar`.

### How it works

`StatusBar` is an `ItemsControl`. Its default `ItemsPanel` is a `DockPanel`, so the last item fills the room that is left.

| Item you add | Container |
| --- | --- |
| `StatusBarItem` or `Separator` | The item itself. |
| Anything else | A new `StatusBarItem`. |

A `Separator` takes the style under `StatusBar.SeparatorStyleKey`, unless it has its own style. `ItemContainerStyle` does not apply to separators.

### Keyboard and accessibility

The bar and its items are not tab stops. The automation peers report the `StatusBar` control type. An item's automation name comes from its content text.

### Differences from WPF

- `UsesItemContainerTemplate` and `ItemContainerTemplateSelector` exist, but `StatusBar` does not read them. A new container is always a `StatusBarItem`.
- `UsesItemContainerTemplate` reports `true` by default.

### Source

- `src/RPF.PresentationFramework/StatusBar.cs`
- `src/RPF.PresentationFramework/StatusBarItem.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/StatusBarStyles.cs`

## See also

- [ToolBar](tool-bar.md)
- [ItemsControl](items-control.md)
