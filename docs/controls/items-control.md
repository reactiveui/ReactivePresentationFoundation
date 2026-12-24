# ItemsControl

[Docs](../README.md) > [Controls](README.md) > ItemsControl

**In one line:** an items control is a control that shows a collection of items, one after another.

`ItemsControl` is the base class of all items controls. `ListBox`, `ComboBox`, `TreeView`, `Menu` and `DataGrid` are all built on it. What you learn here works in all of them.

## Show a list

```xml
<ItemsControl ItemsSource="{Binding Planets}" />
```

```csharp
using System.Collections.ObjectModel;

public sealed class MainViewModel
{
    public ObservableCollection<string> Planets { get; } = ["Mercury", "Venus", "Earth"];
}
```

Set the window's `DataContext` to the view model:

```csharp
public MainWindow()
{
    InitializeComponent();
    DataContext = new MainViewModel();
}
```

`ItemsSource` is the collection the control shows. Use an `ObservableCollection<T>` when items are added or removed while the app runs. The screen then updates. See [data binding](../data/data-binding.md).

You can also set `ItemsSource` from C#. Binding it is the usual way in WPF, because the window code then does not need to know where the data comes from.

A plain `ItemsControl` has no selection and no scroll bar. Use [ListBox](list-box.md) when the user must pick an item.

## Add items in XAML

For a short fixed list, put the items inside the control:

```xml
<ItemsControl>
    <TextBlock Text="Open the file" />
    <TextBlock Text="Save the file" />
</ItemsControl>
```

> [!WARNING]
> **Watch out: two sources of items.** Use items inside the tags or `ItemsSource`, not both. Mixing them throws `InvalidOperationException`.

## Choose what each item shows

To show one property of each object, set `DisplayMemberPath`:

```xml
<ItemsControl ItemsSource="{Binding Pupils}"
              DisplayMemberPath="Name" />
```

To draw each item your own way, set `ItemTemplate` to a [data template](../data/data-templates.md).

```xml
<ItemsControl ItemsSource="{Binding Pupils}">
    <ItemsControl.ItemTemplate>
        <DataTemplate>
            <StackPanel Orientation="Horizontal">
                <TextBlock Text="{Binding Name}" FontWeight="Bold" />
                <TextBlock Text="{Binding Year, StringFormat=' (Year {0})'}" />
            </StackPanel>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>
```

> [!WARNING]
> **Watch out: two ways to draw.** Use `DisplayMemberPath` or `ItemTemplate`, not both. Setting both throws `InvalidOperationException`.

> [!WARNING]
> **Watch out: a changed item looks the same.** `ObservableCollection<T>` reports added and removed items only. A changed property needs [change notification](../data/collections.md) on the item class.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Data(["Data object"]):::vm --> Generator(["ItemContainerGenerator"]):::model
    Generator --> Container(["Item container"]):::view
    Template(["ItemTemplate"]):::view --> Container
    Container --> Visuals(["Elements on screen"]):::view
    Panel(["ItemsPanel arranges containers"]):::model --> Container
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Change how items are arranged

`ItemsPanel` picks the panel that arranges the items. Its value is an `ItemsPanelTemplate`, which is a template that names that panel. This code puts the items side by side and wraps them onto new lines.

> [!IMPORTANT]
> **Limit: set these in C#.** The portable XAML compiler does not accept `ItemsPanelTemplate` or the `ItemContainerStyle` property yet.

```csharp
using System.Windows;
using System.Windows.Controls;

TagList.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
```

`TagList` is an `ItemsControl` with `x:Name="TagList"`. The code uses a [`FrameworkElementFactory`](../fundamentals/templates.md). See [WrapPanel](wrap-panel.md) and [StackPanel](stack-panel.md).

## Style the wrapper around each item

An item container is the element that an items control creates to hold one item. A `ListBox` uses a `ListBoxItem` and a `ComboBox` uses a `ComboBoxItem`. A plain `ItemsControl` uses a `ContentPresenter`, a small element that draws the content.

A style in the list's resources, with no key, applies to every container of that type:

```xml
<ListBox ItemsSource="{Binding Pupils}" DisplayMemberPath="Name">
    <ListBox.Resources>
        <Style TargetType="ListBoxItem">
            <Setter Property="Padding" Value="8,4" />
        </Style>
    </ListBox.Resources>
</ListBox>
```

In C#, set `ItemContainerStyle` to apply a style to every container. See [styles and triggers](../fundamentals/styles-and-triggers.md).

## Group the items

Group a [collection view](../data/collection-views.md) of the data. Then give the control a `GroupStyle` that draws each group heading.

```csharp
using System.Windows.Data;

var view = CollectionViewSource.GetDefaultView(viewModel.Pupils);
view.GroupDescriptions.Add(new PropertyGroupDescription("Year"));
```

```xml
<ListBox ItemsSource="{Binding Pupils}" DisplayMemberPath="Name">
    <ListBox.GroupStyle>
        <GroupStyle>
            <GroupStyle.HeaderTemplate>
                <DataTemplate>
                    <TextBlock Text="{Binding Name, StringFormat='Year {0}'}" />
                </DataTemplate>
            </GroupStyle.HeaderTemplate>
        </GroupStyle>
    </ListBox.GroupStyle>
</ListBox>
```

Grouped lists handle large data differently. See [virtualization](virtualization.md).

## Most used members

| Member | What it does |
| --- | --- |
| `ItemsSource` | The collection to show. |
| `Items` | The items inside the control. |
| `DisplayMemberPath` | The property of each item to show. |
| `ItemTemplate` | Draws one item. |
| `ItemTemplateSelector` | Code that picks a template for each item. |
| `ItemStringFormat` | A format string for items shown as text. |
| `ItemsPanel` | The panel that arranges the items. |
| `ItemContainerStyle` | A style for every item container. |
| `AlternationCount` | Numbers rows in a repeating cycle, for striped rows. |
| `GroupStyle` | How group headings look. |
| `HasItems` | `true` when there is at least one item. |

## Observe it reactively

This example shows the empty message while the list has no items.

```csharp
using System.Windows;
using System.Windows.Controls;
using ReactiveUI.Primitives;

private readonly IDisposable _hasItems;

public MainWindow()
{
    InitializeComponent();
    _hasItems = PupilList.ObserveHasItems()
        .Subscribe(hasItems => EmptyMessage.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible);
}

protected override void OnClosed(EventArgs e)
{
    _hasItems.Dispose();
    base.OnClosed(e);
}
```

`ObserveItemsSource()` and `ObserveDisplayMemberPath()` work in the same way.

## Find the container for an item

`ItemContainerGenerator` is the part of the control that creates containers and links them to items:

```csharp
if (PupilList.ItemContainerGenerator.ContainerFromItem(pupil) is ListBoxItem container)
{
    container.Focus();
}
```

> [!WARNING]
> **Watch out: `null` container.** The method returns `null` when the container does not exist yet. That happens for items out of view in a [virtualized](virtualization.md) list, including before its first layout.

`ItemContainerGenerator.ObserveStatusChanged()` tells you when the generator's state changes.

> [!IMPORTANT]
> **Limit: typing does not jump.** Typing letters to jump to an item works only in `ComboBox`. `IsTextSearchEnabled` has no effect on other list controls.

## Go deeper

Type rows: [`ItemsControl` and `ItemContainerGenerator`](../reference/system-windows-controls-data-grid-and-lists.md#items-controls).

### How it works

The default Aero2 template is a `Border` around an `ItemsPresenter`. The presenter holds the panel that `ItemsPanel` names, a `StackPanel` by default. An `ItemsControl` with no template arranges that panel itself. It has no visual states.

Containers are built when the control measures, or when you ask the generator for one:

1. A changed collection sets `HasItems` and releases the containers of removed items.
2. `OnItemsChanged` runs.
3. The next measure asks `IsItemItsOwnContainerOverride` for each new item. The base answer is `true` for a `UIElement`.
4. Otherwise `GetContainerForItemOverride` creates a `ContentPresenter`.
5. `PrepareContainerForItemOverride` sets the data context, alternation index, style, binding group and template.

Containers stay with their items when you add, remove or move items. A single replaced item reuses its container, if neither item is its own container. A reset keeps the containers of items that are the same object.

A `VirtualizingStackPanel` host builds containers only for the items it needs. See [virtualization](virtualization.md) for recycling.

The style choice is `ItemContainerStyle`, then `ItemContainerStyleSelector`. A container that sets its own `Style` keeps it.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `ItemsPanel` | `ItemsPanelTemplate` | A `StackPanel` | Panel that arranges containers. |
| `ItemContainerStyle` | `Style` | `null` | Style for each container. |
| `ItemContainerStyleSelector` | `StyleSelector` | `null` | Picks a style per item. |
| `ItemStringFormat` | `string` | `null` | Fills an unset `ContentStringFormat` on containers. |
| `ItemBindingGroup` | `BindingGroup` | `null` | Copied to each container that has none. |
| `AlternationCount` | `int` | `0` | Sets `ItemsControl.AlternationIndex` from 0 to count minus 1. |
| `GroupStyle` | Collection | Empty | Group heading styles. |
| `GroupStyleSelector` | `GroupStyleSelector` | `null` | Picks a group style. |
| `IsGrouping` | `bool` | `false` | Read-only. `true` when the view has groups. |
| `IsTextSearchEnabled` | `bool` | `false` | Only `ComboBox` uses it. |
| `IsTextSearchCaseSensitive` | `bool` | `false` | Used with text search. |
| `ContainerFromElement`, `ItemsControlFromItemContainer` | Static methods | | Walk from an element back to its container or owner. |

A nested `HeaderedItemsControl` container copies `ItemTemplate`, `ItemContainerStyle` and `AlternationCount` from its parent, where it has no value of its own.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Change `Items` while `ItemsSource` is set | `InvalidOperationException`. |
| `DisplayMemberPath` with `ItemTemplate` or `ItemTemplateSelector` | `InvalidOperationException`. |
| `AlternationCount` below zero | Rejected with `ArgumentException`. |
| `ContainerFromIndex` with a negative index | `ArgumentOutOfRangeException`. |
| `ItemsPanel` template whose root is not a `Panel` | `InvalidOperationException`. |
| The same element listed as two items | `InvalidOperationException`. |
| An item element that already has a visual parent | `InvalidOperationException`. |
| `ItemFromContainer` with a container it does not know | `DependencyProperty.UnsetValue`. |
| `IndexFromContainer` with a container it does not know | `-1`. |

`ContainerFromItem` and `ContainerFromIndex` first build any pending containers. With a panel that does not virtualize, this works even before layout.

### Performance

- A panel that does not virtualize creates a container for every item.
- Each change that rebuilds containers first copies the item list into a new array.
- `ContainerFromItem`, `ContainerFromIndex` and `IndexFromContainer` search the built containers one by one.

### Extend or replace it

Derive from `ItemsControl` and override `GetContainerForItemOverride`, `IsItemItsOwnContainerOverride`, `PrepareContainerForItemOverride` and `ClearContainerForItemOverride`. `ShouldApplyItemContainerStyle` can refuse the style for one container.

In your own template, use an `ItemsPresenter`, or a panel with `IsItemsHost` set to `true`.

### Differences from WPF

- `Status` changes to `GeneratingContainers` only during generation through `IItemContainerGenerator`. After the first build in a panel that does not virtualize, `StatusChanged` does not fire again.
- `TabControl` and `ComboBox` ignore `ItemsPanel`.
- Text search works only in `ComboBox`.

> [!WARNING]
> **Watch out: do not wait on `Status`.** A generator that you first read after layout can report `NotStarted`. Ask for the container after `Loaded` instead.

### Source

- `src/RPF.PresentationFramework/ItemsControl.cs`
- `src/RPF.PresentationFramework/ItemsControl.Parity.cs`
- `src/RPF.PresentationFramework/ItemContainerCoordinator.cs`
- `src/RPF.PresentationFramework/ItemContainerGenerator.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ItemsStyles.cs`

## See also

- [ListBox](list-box.md)
- [Selector: shared selection rules](selector.md)
- [Headered controls](headered-controls.md)
- [Data templates](../data/data-templates.md)
