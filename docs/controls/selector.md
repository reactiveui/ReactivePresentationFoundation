# Selection (Selector)

[Docs](../README.md) > [Controls](README.md) > Selection (Selector)

**In one line:** `Selector` is the base class of list controls that let the user pick an item.

`ListBox`, `ListView`, `ComboBox`, `TabControl` and `DataGrid` are selectors. `Selector` defines their shared selection properties, so you use the same names on all of them. You never create a `Selector` yourself.

[TreeView](tree-view.md) is not a `Selector`. It has its own selection members.

## Read the selection

```xml
<ListBox x:Name="FruitList"
         SelectionChanged="OnSelectionChanged">
    <ListBoxItem Content="Apple" />
    <ListBoxItem Content="Banana" />
</ListBox>
```

```csharp
private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
{
    var index = FruitList.SelectedIndex;
    var item = FruitList.SelectedItem;
}
```

| Property | Value |
| --- | --- |
| `SelectedItem` | The selected object, or `null`. |
| `SelectedIndex` | Its position, starting at 0. It is `-1` when nothing is selected. |
| `SelectedValue` | One property of the selected object. |

All three describe the same selection, so changing one changes the others.

To let the user pick several items, use a [ListBox](list-box.md) and set its `SelectionMode`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Row(["Selected row: the second one, New Zealand, code NZ"]):::view
    Row --> Item(["SelectedItem = the whole object"]):::vm
    Row --> Index(["SelectedIndex = 1"]):::vm
    Row --> Value(["SelectedValue = NZ"]):::vm
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
```

## Bind the selection

`SelectedItem` binds in both directions by default. When the user picks an item, your property changes. When your code changes the property, the list moves its highlight.

```xml
<ListBox ItemsSource="{Binding Pupils}"
         DisplayMemberPath="Name"
         SelectedItem="{Binding CurrentPupil}" />
```

> [!NOTE]
> Set the property to an item that is **in the list**.

See [data binding](../data/data-binding.md).

## Select by a key

Sometimes you want one property of the item, such as an ID, not the whole object. Set `SelectedValuePath` to the property name. Then `SelectedValue` reads and sets it.

```xml
<ComboBox ItemsSource="{Binding Countries}"
          DisplayMemberPath="Name"
          SelectedValuePath="Code"
          SelectedValue="{Binding CountryCode}" />
```

## Run code when the selection changes

`SelectionChanged` is a [routed event](../fundamentals/routed-events.md), so a parent can handle it. The event data lists `AddedItems` and `RemovedItems`.

```csharp
private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
{
    foreach (var added in e.AddedItems)
    {
        Debug.WriteLine($"Selected {added}");
    }
}
```

> [!WARNING]
> **Watch out: events from inner lists.** The event travels up, so a list inside a `TabControl` also sends it to the tab control. Check `e.OriginalSource` when you only care about one control.

## Keep selection and the current item in step

A collection view is an object that sorts, filters and groups a collection. It also keeps one "current item". See [collection views](../data/collection-views.md).

`IsSynchronizedWithCurrentItem` links the selection to that current item. Most apps bind `SelectedItem` instead and do not need this.

| Value | Behavior |
| --- | --- |
| `True` | The selection and the current item move together. |
| `False` | They are separate. |
| Not set | They move together only when `ItemsSource` is a view that you created yourself. |

```xml
<ListBox ItemsSource="{Binding Pupils}"
         IsSynchronizedWithCurrentItem="True" />
```

## Observe it reactively

This example writes the selected item each time it changes.

```csharp
using System.Diagnostics;
using System.Windows.Controls.Primitives;
using ReactiveUI.Primitives;

private readonly IDisposable _selection;

public MainWindow()
{
    InitializeComponent();
    _selection = FruitList.ObserveSelectedItem()
        .Subscribe(static item => Debug.WriteLine($"Current item: {item}"));
}

protected override void OnClosed(EventArgs e)
{
    _selection.Dispose();
    base.OnClosed(e);
}
```

| Method | Value |
| --- | --- |
| `ObserveSelectedItem()` | `object?` |
| `ObserveSelectedIndex()` | `int` |
| `ObserveSelectedValue()` | `object?` |
| `ObserveSelectedValuePath()` | `string` |
| `ObserveIsSynchronizedWithCurrentItem()` | `bool?` |
| `ObserveSelectionChanged()` | `SelectionChangedEventArgs` |

## Style selected items

A style with a trigger on `IsSelected` changes how the selected item looks.

```xml
<ListBox ItemsSource="{Binding Pupils}" DisplayMemberPath="Name">
    <ListBox.Resources>
        <Style TargetType="ListBoxItem">
            <Style.Triggers>
                <Trigger Property="IsSelected" Value="True">
                    <Setter Property="FontWeight" Value="Bold" />
                </Trigger>
            </Style.Triggers>
        </Style>
    </ListBox.Resources>
</ListBox>
```

`Selector.IsSelected` and `Selector.IsSelectionActive` are attached properties. `IsSelectionActive` is `true` while the selection has keyboard focus. Themes use it to draw a quieter highlight when focus is elsewhere.

Observe both with `Selector.ObserveIsSelected(element)` and `Selector.ObserveIsSelectionActive(element)`.

## Go deeper

See the [`Selector` reference row](../reference/system-windows-controls-primitives.md).

### How it works

When you set any selection property, RPF does this, in order:

1. Sets `SelectedIndex`, `SelectedItem` and `SelectedValue`, one after another.
2. Marks the matching item container as selected.
3. Raises `SelectionChanged`.

So a change callback for `SelectedIndex` can still see the old `SelectedItem`. Read the values in `SelectionChanged`.

A container can select itself. Its `Selected` event sets `SelectedIndex`, and the selector marks the event handled.

The selected object stays selected when items are inserted before it. Its index updates without an event. Removing it clears the selection.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `SelectedIndex` | `int` | `-1`, binds two ways |
| `SelectedItem` | `object` | `null`, binds two ways |
| `SelectedValue` | `object` | `null`, binds two ways |
| `SelectedValuePath` | `string` | `""` |
| `IsSynchronizedWithCurrentItem` | `bool?` | `null` |
| `IsSelected` (attached) | `bool` | `false`, binds two ways |

`SelectionChanged` is a bubbling routed event. `Selected` and `Unselected` come from the item containers.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `SelectedIndex` below -1 | `ArgumentException`. |
| `SelectedIndex` past the last item | Nothing is selected. |
| `SelectedItem` that is not in the list | The old selection stays. |
| `SelectedValue` that no item matches | Nothing is selected. |
| Two items that are equal | Selecting the second raises no event and does not move the highlight. |

> [!WARNING]
> **Watch out: equal items.** Use items that are not equal to each other, such as records with a unique ID.

### Extend or replace it

Override `OnSelectionChanged` to run code before and after the event. Call the base method, or the event is not raised.

`IsSelectionActive` is also `true` when focus moves to a menu or tool bar in the same window. UI Automation selection events are raised when a client listens.

### Source

- `src/RPF.PresentationFramework/SelectionCoordinator.cs`
- `src/RPF.PresentationFramework/SelectionCurrencyCoordinator.cs`
- `src/RPF.PresentationFramework/Selector.ContainerSelection.cs`
- `schema/selector.cs.template`

## See also

- [ListBox](list-box.md)
- [ItemsControl](items-control.md)
- [ComboBox](combo-box.md)
- [DataGrid](data-grid.md)
