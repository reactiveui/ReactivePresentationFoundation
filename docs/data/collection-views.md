# Collection views

[Docs](../README.md) > [Data](README.md) > Collection views

**In one line:** a collection view sorts, filters and groups a list on screen without changing the list.

A collection view is a layer between your list and the screen. It sorts, filters and groups what you see. It does not change your list.

You reach a view through the `ICollectionView` interface. When you bind a list control to a [collection](collections.md), the control already uses a view.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    List(["Your collection"]):::vm
    subgraph View ["Collection view"]
        direction LR
        Filter(["Filter"]):::model
        Sort(["Sort"]):::model
        Group(["Group"]):::model
        Filter --> Sort --> Group
    end
    Control(["List control"]):::view
    List --> Filter
    Group --> Control
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Get the view of a list

`CollectionViewSource.GetDefaultView` returns the default view.

> [!WARNING]
> **Watch out: controls share the default view.** Every control bound to the same collection uses it. A filter or sort that you set changes all of them.

```csharp
using System.ComponentModel;
using System.Windows.Data;

ICollectionView view = CollectionViewSource.GetDefaultView(people);
```

Choose where to set up the view:

| Where | Use it when |
|---|---|
| In your view model | Your code changes the sort or filter, or you want to test it. |
| [`CollectionViewSource` in XAML](#make-a-second-view-in-xaml) | The order is fixed and only one screen cares about it. |

## Sort the rows

Add a `SortDescription` for each sort level.

```csharp
view.SortDescriptions.Add(new(nameof(Person.LastName), ListSortDirection.Ascending));
view.SortDescriptions.Add(new(nameof(Person.Age), ListSortDirection.Descending));
```

## Filter the rows

A filter is a method that returns `true` for each item to keep.

```csharp
view.Filter = item => item is Person person && person.Age >= 18;
```

> [!WARNING]
> **Watch out: the filter does not run again by itself.** The view does not know when the data that your filter reads has changed. Call `Refresh`.

```csharp
view.Refresh();
```

To make several changes with one refresh, use `DeferRefresh`.

```csharp
using (view.DeferRefresh())
{
    view.SortDescriptions.Clear();
    view.SortDescriptions.Add(new(nameof(Person.Age), ListSortDirection.Ascending));
}
```

## Group the rows

Add a `PropertyGroupDescription`. A `GroupStyle` says how the control shows each group header.

```csharp
view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Person.City)));
```

```xml
<ListBox ItemsSource="{Binding People}">
  <ListBox.GroupStyle>
    <GroupStyle>
      <GroupStyle.HeaderTemplate>
        <DataTemplate>
          <TextBlock Text="{Binding Name}" FontWeight="Bold" />
        </DataTemplate>
      </GroupStyle.HeaderTemplate>
    </GroupStyle>
  </ListBox.GroupStyle>
</ListBox>
```

Inside the header, `Name` is the value the group shares, such as the city. The header is a [data template](data-templates.md).

## Track the current item

Current item tracking is an older way to show the details of a selected row. In new code, [bind `SelectedItem`](collections.md#know-which-item-is-selected) to a property on your view model. RPF supports both, as WPF does.

A view remembers one item as the current item. Set `IsSynchronizedWithCurrentItem` so that the selection and the current item stay the same.

```xml
<ListBox ItemsSource="{Binding People}" IsSynchronizedWithCurrentItem="True"
         DisplayMemberPath="Name" />
<TextBlock Text="{Binding People/Name}" />
```

The `/` in a binding path means "the current item of". The `TextBlock` shows the name of the selected person.

Move the current item from code with `MoveCurrentToFirst`, `MoveCurrentToPrevious`, `MoveCurrentToNext` and `MoveCurrentToLast`.

```csharp
view.MoveCurrentToNext();
if (view.IsCurrentAfterLast)
{
    view.MoveCurrentToFirst();
}
```

## Make a second view in XAML

A `CollectionViewSource` creates its own view. Two lists can then show the same data in different ways. Here it is a resource.

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:sort="clr-namespace:System.ComponentModel;assembly=WindowsBase"
        x:Class="MyApp.MainWindow">
  <Window.Resources>
    <CollectionViewSource x:Key="ByCity" Source="{Binding People}" Filter="OnFilterAdults">
      <CollectionViewSource.SortDescriptions>
        <sort:SortDescription PropertyName="LastName" />
      </CollectionViewSource.SortDescriptions>
      <CollectionViewSource.GroupDescriptions>
        <PropertyGroupDescription PropertyName="City" />
      </CollectionViewSource.GroupDescriptions>
    </CollectionViewSource>
  </Window.Resources>
  <ListBox ItemsSource="{Binding Source={StaticResource ByCity}}" DisplayMemberPath="LastName" />
</Window>
```

```csharp
private void OnFilterAdults(object sender, FilterEventArgs args) =>
    args.Accepted = args.Item is Person { Age: >= 18 };
```

## Look up the main view members

| Member of `ICollectionView` | What it does |
|---|---|
| `SortDescriptions` | The sort order. |
| `Filter` | Chooses which items appear. |
| `GroupDescriptions` | How items are grouped. |
| `Groups` | The groups that result. |
| `CurrentItem`, `CurrentPosition` | The current item and its position. |
| `CurrentChanging` | Raised before the current item changes. You can cancel it. |
| `CurrentChanged` | Raised after the current item changes. |
| `Refresh()`, `DeferRefresh()` | Rebuild the view. |

## Observe it reactively

This code shows the current item each time it changes.

```csharp
using ReactiveUI.Primitives;
using System.ComponentModel;

var subscription = view.ObserveCurrentChanged()
    .Subscribe(_ => StatusText.Text = view.CurrentItem?.ToString() ?? string.Empty);

Closed += (_, _) => subscription.Dispose();
```

`ObserveCurrentChanging()` follows the event that can cancel a move.

## Go deeper

See `CollectionView`, `ListCollectionView`, `CollectionViewSource` and `CompositeCollection` in the [`System.Windows.Data` reference](../reference/system-windows-data.md).

### How it works

RPF chooses the view type from the collection.

| Collection | View type | Sort | Filter | Group |
|---|---|---|---|---|
| Implements `IBindingList`, such as a `DataView` | `BindingListCollectionView` | If the list supports it | No | Yes |
| Implements `IList`, such as `ObservableCollection<T>` | `ListCollectionView` | Yes | Yes | Yes |
| Only implements `IEnumerable` | `CollectionView` | No | Yes | No |

A collection that implements `ICollectionViewFactory` creates its own view. Each thread keeps its own cache of views, so call `GetDefaultView` on the UI thread.

A `ListCollectionView` builds what you see in this order: filter, then sort, then group. When the source adds or removes an item, the view places or removes that item. It reads the filter and sort values at that moment.

Sorting reads each `PropertyName` through .NET property descriptors. A dotted name such as `Address.City` works. A name that does not exist sorts as `null`, with no error. `null` sorts first. Text compares with `view.Culture`, or the current culture.

Grouping compares group names with `StringComparison.Ordinal` by default. Change it with `PropertyGroupDescription.StringComparison`.

A view sorts an item when the item is added. It does not move the item when a property changes later.

> [!WARNING]
> **Watch out: an edited item does not move.** Turn on live shaping, or call `Refresh`.

Live shaping is a setting that makes the view watch the properties you name. The view then sorts, filters or groups again by itself. The items must implement `INotifyPropertyChanged`.

```csharp
if (view is ICollectionViewLiveShaping { CanChangeLiveSorting: true } live)
{
    live.LiveSortingProperties.Add(nameof(Person.Age));
    live.IsLiveSorting = true;
}
```

`LiveFilteringProperties` with `IsLiveFiltering`, and `LiveGroupingProperties` with `IsLiveGrouping`, work the same way.

### Every option

`ListCollectionView` adds `CustomSort`, which takes an `IComparer`. Your comparer reads the properties directly, not by name. A `CustomSort` replaces the sort descriptions.

```csharp
if (view is ListCollectionView listView)
{
    listView.CustomSort = StringComparer.Ordinal;
}
```

This comparer suits a list of strings. Write your own `IComparer` for other types.

| Member | Type and default | Effect |
|---|---|---|
| `CollectionViewSource.Source` | `object`, `null` | An `IEnumerable`, `IListSource` or data provider. |
| `CollectionViewSource.CollectionViewType` | `Type`, `null` | A view class of your own. Set it during initialization. |
| `CollectionViewSource.View` | `ICollectionView`, read-only | The view. |
| `PropertyGroupDescription.Converter` | `IValueConverter`, `null` | Makes the group name from the value. |
| `PropertyGroupDescription.CustomSort` | `IComparer`, `null` | Orders the groups. `CompareNameAscending` is ready to use. |

`ListCollectionView` also implements `IEditableCollectionView`, which adds, edits and removes items through the view.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Sort, filter or group a view that cannot, through `CollectionViewSource` | `InvalidOperationException` |
| `Refresh` during `AddNew` or `EditItem` | `InvalidOperationException` |
| Read the current item while a refresh is deferred | `InvalidOperationException` |
| Set `CollectionViewType` after initialization | `InvalidOperationException` |
| A view type with no constructor for the collection | `ArgumentException` |
| The source changes on another thread, with no registration | `NotSupportedException` |

### Threading

Use a view on the thread that created it. For changes from other threads, see [collections](collections.md#go-deeper).

### Performance

- `Refresh` filters, sorts and groups the whole list again. `DeferRefresh` runs it once for several changes.
- Each live property adds a listener on every item. Turn on only what you need.
- Sorting by name reads properties by reflection. A `CustomSort` avoids that.

### Extend or replace it

A `CompositeCollection` shows several lists and single items as one list. A `CollectionContainer` holds each list.

It is rarely used. It suits XAML that mixes fixed rows with a bound list. When your C# code owns the data, building one list is simpler: `string[] choices = ["Choose one", .. names];`.

```csharp
var all = new CompositeCollection
{
    "Choose one",
    new CollectionContainer { Collection = people },
};
PeopleList.ItemsSource = all;
```

With the `RPF.CollectionViewReflectionFallbackEnabled` app switch off, call `CollectionViewTypeRegistry.RegisterItemType` for each item type. `AddNew` needs it to create items.

### Source

- `src/RPF.PresentationFramework/Data/ListCollectionView.cs`
- `src/RPF.PresentationFramework/Data/CollectionViewSource.cs`
- `src/RPF.PresentationFramework/Data/PropertyGroupDescription.cs`


## See also

- [Collections](collections.md)
- [Data templates](data-templates.md)
- [Data grid](../controls/data-grid.md)
