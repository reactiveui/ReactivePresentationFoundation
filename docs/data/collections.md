# Collections

[Docs](../README.md) > [Data](README.md) > Collections

**In one line:** bind a list control to a collection so the screen shows each item and stays current.

A collection is a list of objects. This page uses [data binding](data-binding.md).

## Show a list

`ItemsControl`, `ListBox` and `ComboBox` are [items controls](../controls/items-control.md). Bind their `ItemsSource` property to your list.

```csharp
using System.Collections.ObjectModel;

namespace ShoppingApp;

public sealed class ShoppingViewModel
{
    public ObservableCollection<string> Items { get; } = ["Milk", "Bread"];
}
```

```xml
<StackPanel Margin="12">
  <TextBox x:Name="NewItem" />
  <Button Content="Add" Click="OnAdd" />
  <ListBox ItemsSource="{Binding Items}" />
</StackPanel>
```

```csharp
using System.Windows;

namespace ShoppingApp;

public partial class MainWindow : Window
{
    private readonly ShoppingViewModel _model = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _model;
    }

    private void OnAdd(object sender, RoutedEventArgs args) => _model.Items.Add(NewItem.Text);
}
```

Press Add and the list grows.

The `Click` handler keeps this first example short. For actions in a real app, bind the button to a [command](../fundamentals/commands.md) on the view model.

## Keep the screen current with ObservableCollection

`ObservableCollection<T>` is a .NET list that announces when items are added, removed or moved. It does this through the `INotifyCollectionChanged` interface. The list reads your collection through a [collection view](collection-views.md).

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Code(["Your code<br/>calls Add"]):::vm
    List(["ObservableCollection"]):::vm
    View(["Collection view"]):::model
    Box(["ListBox<br/>adds a row"]):::view
    Code --> List
    List -->|"CollectionChanged"| View
    View --> Box
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

> [!WARNING]
> **Watch out: a `List<T>` does not update the screen.** It does not announce changes. A list bound to it shows the items once.

> [!NOTE]
> **Keep the same collection object.** Change its contents. If you replace the whole collection, raise `PropertyChanged` for the property.

| Change | Does the screen update? |
|---|---|
| Add, remove, replace or move an item in an `ObservableCollection<T>` | Yes |
| Change a property of one item | Only if the item implements `INotifyPropertyChanged` |
| Assign a new collection to the property | Only if you raise `PropertyChanged` |

## Choose how each item looks

By default, a list shows the text from `ToString()`. To show one property, set `DisplayMemberPath`.

```xml
<ListBox ItemsSource="{Binding People}" DisplayMemberPath="Name" />
```

To design each row, use a [data template](data-templates.md).

## List the values of an enum

To let the user pick an enum value, give the list the values from .NET.

```csharp
public Priority[] Priorities { get; } = Enum.GetValues<Priority>();
```

```xml
<ComboBox ItemsSource="{Binding Priorities}" SelectedItem="{Binding Priority}" />
```

## Know which item is selected

`ListBox` and `ComboBox` have a `SelectedItem` property. Bind it to a property on your view model.

```xml
<ListBox ItemsSource="{Binding People}" SelectedItem="{Binding SelectedPerson}" />
<TextBlock Text="{Binding SelectedPerson.Name, FallbackValue=Nothing selected}" />
```

## Observe it reactively

This code reacts each time the selection changes.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var subscription = PeopleList.ObserveSelectedItem()
    .Subscribe(item => StatusText.Text = item?.ToString() ?? "Nothing selected");

Closed += (_, _) => subscription.Dispose();
```

## Go deeper

`ObservableCollection<T>` is part of .NET. See `BindingOperations` and `CompositeCollection` in the [`System.Windows.Data` reference](../reference/system-windows-data.md).

### How it works

The list control reads your collection through a [collection view](collection-views.md). The view listens to `CollectionChanged` and updates only the changed items. A `Reset` notification makes it read the whole list again.

A collection that raises `CollectionChanged` from a thread other than the view's thread needs a registration. RPF then queues the change and applies it on the UI thread at `ContextIdle` priority.

The simplest fix is to fetch data in the background and add it on the UI thread. An `await` in an event handler returns to the UI thread for you. Here `LoadItemsAsync` is your own method.

```csharp
private async void OnLoad(object sender, RoutedEventArgs args)
{
    try
    {
        var items = await LoadItemsAsync(CancellationToken.None);
        foreach (var item in items)
        {
            _model.Items.Add(item);
        }
    }
    catch (HttpRequestException exception)
    {
        StatusText.Text = exception.Message;
    }
}
```

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Change a viewed list from another thread, with no registration | `NotSupportedException` on the thread that made the change |
| Register on a thread other than the UI thread | The UI thread does not see the registration |
| The callback object has been collected | `InvalidOperationException` |

> [!WARNING]
> **Watch out: background changes raise an exception.** If a list is on the screen, change it only on the UI thread, or register it first.

### Threading

Prefer to change the list on the UI thread. It needs no lock. Sometimes a background task must change the list itself.

Register a lock with `BindingOperations.EnableCollectionSynchronization`. Do this on the UI thread, because the registration belongs to the calling thread. Then hold the same lock whenever you change the list.

```csharp
using System.Collections.ObjectModel;
using System.Windows.Data;

public sealed class LogViewModel
{
    private readonly object _gate = new();

    public LogViewModel() => BindingOperations.EnableCollectionSynchronization(Lines, _gate);

    public ObservableCollection<string> Lines { get; } = [];

    public void Append(string line)
    {
        lock (_gate)
        {
            Lines.Add(line);
        }
    }
}
```

Create this object on the UI thread. `BindingOperations` is in `System.Windows.Data`. Call `BindingOperations.DisableCollectionSynchronization` when you no longer need the registration.

> [!WARNING]
> **Watch out: use a plain `object` as the lock.** RPF locks it as a monitor. With a `System.Threading.Lock`, your code and RPF do not block each other.

### Performance

- Each `Add` sends one notification. Many adds in a loop mean many updates.
- While a change waits in the queue, a `Reset` drops the older changes.

### Extend or replace it

An overload of `EnableCollectionSynchronization` takes your own callback instead of a lock object. Use it when the list needs a different kind of protection. RPF keeps only a weak reference to the callback's target.

`BindingOperations.AccessCollection` runs your action under the registered protection.

### Source

- `src/RPF.PresentationFramework/Data/CollectionSynchronizationRegistry.cs`
- `src/RPF.PresentationFramework/Data/CollectionView.CrossThreadChanges.cs`
- `src/RPF.PresentationFramework/BindingOperations.cs`


## See also

- [Collection views](collection-views.md)
- [Data templates](data-templates.md)
- [Threading](../fundamentals/threading.md)
- [Items control](../controls/items-control.md)
