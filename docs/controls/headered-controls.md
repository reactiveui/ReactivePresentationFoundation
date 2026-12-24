# Headered controls

[Docs](../README.md) > [Controls](README.md) > Headered controls

**In one line:** a headered control shows a title together with its content or its list of items.

## Give content a title

```xml
<GroupBox Header="Contact details">
    <StackPanel>
        <TextBox />
        <TextBox />
    </StackPanel>
</GroupBox>
```

`Header` is the title. The element inside the tags is the content.

![A GroupBox, an Expander and a MenuItem, each with its header highlighted. The GroupBox and Expander show content under the header, and the MenuItem shows a list of items.](../images/controls/headered-controls-header-and-content.jpg)

> [!NOTE]
> A `GroupBox` has **one content element**, so use a panel such as [StackPanel](stack-panel.md) to hold several.

## Choose a headered control

`HeaderedContentControl` is a [content control](content-control.md) with a header. `HeaderedItemsControl` has a header and a list of items. You usually use a control built on them:

| Base class | Controls you use |
| --- | --- |
| `HeaderedContentControl` | `GroupBox`, `Expander`, `TabItem` |
| `HeaderedItemsControl` | `MenuItem`, `TreeViewItem`, `ToolBar` |

## Make the title more than text

`Header` accepts any object, including other controls:

```xml
<Expander>
    <Expander.Header>
        <StackPanel Orientation="Horizontal">
            <CheckBox IsChecked="True" />
            <TextBlock Text="Advanced" Margin="6,0" />
        </StackPanel>
    </Expander.Header>
    <TextBlock Text="Extra settings go here." />
</Expander>
```

## Draw the title from data

Set `HeaderTemplate` to draw the header object with your own data template. `HeaderStringFormat` formats a header shown as text.

```xml
<GroupBox Header="{Binding CurrentPupil}">
    <GroupBox.HeaderTemplate>
        <DataTemplate>
            <TextBlock Text="{Binding Name}" FontWeight="Bold" />
        </DataTemplate>
    </GroupBox.HeaderTemplate>
</GroupBox>
```

## Give a list of items a title

A `HeaderedItemsControl` adds `ItemsSource`, `ItemTemplate` and the rest of [ItemsControl](items-control.md). A menu item is one:

```xml
<Menu>
    <MenuItem Header="Fruit">
        <MenuItem Header="Apple" />
        <MenuItem Header="Banana" />
    </MenuItem>
</Menu>
```

For tree data with many levels, see [TreeView](tree-view.md).

## Most used members

| Member | What it does |
| --- | --- |
| `Header` | The title object. |
| `HasHeader` | `true` when a header is set. |
| `HeaderTemplate` | Draws the header. |
| `HeaderTemplateSelector` | Picks a template in code. |
| `HeaderStringFormat` | Formats a text header. |

## Observe it reactively

This example writes each new title of `DetailsBox`, a `GroupBox` with `x:Name="DetailsBox"`.

```csharp
using System.Diagnostics;
using System.Windows.Controls;
using ReactiveUI.Primitives;

private readonly IDisposable _header;

public MainWindow()
{
    InitializeComponent();
    _header = DetailsBox.ObserveHeader()
        .Subscribe(static header => Debug.WriteLine($"Title: {header}"));
}

protected override void OnClosed(EventArgs e)
{
    _header.Dispose();
    base.OnClosed(e);
}
```

`ObserveHasHeader()` and `ObserveHeaderTemplate()` work the same way, on both base classes.

## Make your own headered control

Derive from `HeaderedContentControl` to get `Header`, `HeaderTemplate` and `Content` with no extra code. Then give your class a control template. See [templates](../fundamentals/templates.md).

## Go deeper

The types are [`HeaderedContentControl`](../reference/system-windows-controls.md) and [`HeaderedItemsControl`](../reference/system-windows-controls-data-grid-and-lists.md).

### How it works

A header is a separate value from `Content` or `Items`. It has its own template, selector and string format.

| Step | What picks the look of the header |
| --- | --- |
| 1 | `HeaderTemplate`, if you set it. |
| 2 | Else `HeaderTemplateSelector`. |
| 3 | Else, for a header that is not a `UIElement`, `HeaderStringFormat` or a data template for its type. |

`HeaderStringFormat` uses the current culture. It applies only when no template was picked and the header is not an element.

A control template draws the header itself. With no control template, RPF puts the header above the content or items.

`HasHeader` is `true` when `Header` is not `null`. An empty string counts as a header.

### As item containers

When an items control creates a container, the item goes into `Header`.

| Base class | What it receives |
| --- | --- |
| `HeaderedContentControl` | The item becomes the content, and also the header unless it is a visual or you set a header. |
| `HeaderedItemsControl` | The item becomes the header. With `DisplayMemberPath`, the header is that member's value. |

The parent's `ItemTemplate` becomes the header template. A `HierarchicalDataTemplate` also supplies the child items, unless you set `ItemsSource` yourself. It can also pass on a template, container style and binding group for the children.

When the container is recycled, RPF clears only the values it assigned.

### Extend or replace it

Override these to react to a header change:

- `OnHeaderChanged`
- `OnHeaderTemplateChanged`
- `OnHeaderTemplateSelectorChanged`
- `OnHeaderStringFormatChanged`

### Source

- `src/RPF.PresentationFramework/HeaderedContentControl.cs`
- `src/RPF.PresentationFramework/HeaderedContentControl.Containers.cs`
- `src/RPF.PresentationFramework/HeaderedItemsControl.cs`
- `src/RPF.PresentationFramework/HeaderedItemsControl.Hierarchy.cs`

## See also

- [GroupBox](group-box.md)
- [Expander](expander.md)
- [TabControl](tab-control.md)
- [TreeView](tree-view.md)
