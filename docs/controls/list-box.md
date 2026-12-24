# ListBox

[Docs](../README.md) > [Controls](README.md) > ListBox

**In one line:** a `ListBox` shows a scrolling list and lets the user pick one item or several.

## Show a list and pick from it

```xml
<ListBox x:Name="FruitList"
         ItemsSource="{Binding Fruit}" />
```

```csharp
using System.Collections.ObjectModel;

public sealed class MainViewModel
{
    public ObservableCollection<string> Fruit { get; } = ["Apple", "Banana", "Cherry", "Mango", "Orange"];
}
```

Set the window's `DataContext` to a `MainViewModel`. See [ItemsControl](items-control.md) for how `ItemsSource` works.

![A list box with five fruit names, from Apple to Orange, and Banana selected. A bracket marks all five items, and a vertical scroll bar runs down the right side.](../images/controls/list-box-selection-and-scroll-bar.jpg)

> [!IMPORTANT]
> **Limit: typing does not jump.** A `ListBox` does not jump to an item when the user types its first letters. [ComboBox](combo-box.md) does.

## Choose what each item shows

Use `DisplayMemberPath` to show one property:

```xml
<ListBox ItemsSource="{Binding Pupils}" DisplayMemberPath="Name" />
```

Use a data template to draw each item your own way.

```xml
<ListBox ItemsSource="{Binding Pupils}">
    <ListBox.ItemTemplate>
        <DataTemplate>
            <CheckBox Content="{Binding Name}" IsChecked="{Binding IsPresent}" />
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

## Read the selected item

```xml
<ListBox ItemsSource="{Binding Pupils}"
         DisplayMemberPath="Name"
         SelectedItem="{Binding CurrentPupil}" />
```

`SelectedItem`, `SelectedIndex`, `SelectedValue` and `SelectionChanged` work as they do on every [selector](selector.md).

## Pick several items

Set `SelectionMode`:

| Value | How the user picks |
| --- | --- |
| `Single` (default) | One item at a time. |
| `Multiple` | Each click adds or removes an item. |
| `Extended` | A click picks one. Ctrl and Shift add more. |

```xml
<ListBox x:Name="PupilList"
         ItemsSource="{Binding Pupils}"
         DisplayMemberPath="Name"
         SelectionMode="Extended"
         SelectionChanged="OnSelectionChanged" />
```

```csharp
private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) =>
    CountText.Text = $"{PupilList.SelectedItems.Count} chosen";
```

> [!WARNING]
> **Watch out: you cannot bind `SelectedItems`.** It is read-only. Read it when the selection changes.

In `Multiple` and `Extended` modes, `SelectAll()` and `UnselectAll()` change the whole selection.

## Scroll an item into view

```csharp
PupilList.ScrollIntoView(pupil);
```

## Most used members

| Member | What it does |
| --- | --- |
| `SelectionMode` | Single, multiple or extended picking. |
| `SelectedItem`, `SelectedIndex` | The picked item. |
| `SelectedItems` | All picked items. |
| `ScrollIntoView(item)` | Scrolls until the item is visible. |
| `SelectionChanged` | Raised when the selection changes. |

The [item container](items-control.md) is a `ListBoxItem`. It has `IsSelected`, and `Selected` and `Unselected` events.

## Observe it reactively

This example shows how many pupils are chosen after each selection change.

```csharp
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ReactiveUI.Primitives;

private readonly IDisposable _picked;

public MainWindow()
{
    InitializeComponent();
    _picked = PupilList.ObserveSelectionChanged()
        .Subscribe(_ => CountText.Text = $"{PupilList.SelectedItems.Count} chosen");
}

protected override void OnClosed(EventArgs e)
{
    _picked.Dispose();
    base.OnClosed(e);
}
```

> [!WARNING]
> **Watch out: `ObserveSelectedItems()` stays quiet.** It gives the list object and sends no new value when the contents change. Use `ObserveSelectionChanged()` to follow several items.

`ObserveSelectionMode()` reports the mode.

## Keep long lists quick

A `ListBox` uses [virtualization](virtualization.md), so it creates controls only for the items you can see. A list of many thousands of items stays quick. Some settings turn this off.

## Go deeper

Type rows: [`ListBox` and `ListBoxItem`](../reference/system-windows-controls-data-grid-and-lists.md#lists-drop-downs-tabs-and-trees).

### How it works

The default panel is a `VirtualizingStackPanel`. The Aero2 templates are:

- `ListBox`: a `Border` named `Bd`, a `ScrollViewer`, then an `ItemsPresenter`.
- `ListBoxItem`: a `Border` named `Bd`, then a `ContentPresenter`.

Triggers on the item style the pointer-over, selected, selected without focus, and disabled looks. These templates use no visual states, and no part name is required.

The list stores selection itself, for each position in the list. Two entries with the same value are selected separately. An item keeps its selection when its container leaves the screen.

A selection change runs in this order:

1. `SelectedIndex` changes.
2. The built containers update `IsSelected`.
3. `SelectionChanged` fires.
4. Each changed `ListBoxItem` raises `Selected` or `Unselected`.

A press of the left mouse button on an item selects it.

The list handles these keys:

| Key | Action |
| --- | --- |
| Up, Down, Home, End | Move to another item. |
| Page Up, Page Down | Move by about one screen of items. |
| Space | Select or toggle the current item. |
| Ctrl+A | Select all, outside `Single` mode. |

Keyboard moves skip disabled and hidden items. In `Multiple` mode, moving does not select. In `Extended` mode, Ctrl with a move does not select.

The automation peer reports a `List` of `ListItem` elements, and items support the scroll item pattern.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `SelectionMode` | `SelectionMode` | `Single` | How many items can be selected. |
| `SelectedItems` | `IList` | Empty | The selected items. The property is read-only, but the list accepts changes. |
| `AnchorItem` | `object` | `null` | Protected. Start of a Shift range. |
| `SetSelectedItems(items)` | Protected method | | Replaces the selection. Returns `false` if an item is missing. |
| `ScrollIntoView(item)` | Method | | Builds the container and scrolls to it. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `SelectAll()` in `Single` mode | `InvalidOperationException`. |
| Change `SelectedItems` in `Single` mode | `InvalidOperationException`. |
| `SelectedItems.Add` with an item not in the list | Returns `-1` and changes nothing. |
| `SelectedItems.Insert` with an item not in the list | `ArgumentException`. |
| `ScrollIntoView(null)` | `ArgumentNullException`. |
| One `ListBoxItem` used in two lists | `InvalidOperationException`. |
| Change to `Single` with several items selected | Only the first stays selected. |

### Extend or replace it

A subclass can override `GetContainerForItemOverride`. The container must be a `ListBoxItem`, or preparing it throws `InvalidOperationException`. See [ItemsControl](items-control.md) for the other override points.

### Differences from WPF

- `SelectionChanged` fires before the item `Selected` and `Unselected` events. WPF raises the item events first.
- A right-click does not select an item.
- Dragging the mouse does not select a range.
- Typing letters does not jump to an item.

### Source

- `src/RPF.PresentationFramework/ListBox.cs`
- `src/RPF.PresentationFramework/ListBoxItem.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ListBoxStyles.cs`

## See also

- [ListView](list-view.md)
- [ComboBox](combo-box.md)
- [Selection](selector.md)
- [Collection views: sort and filter](../data/collection-views.md)
