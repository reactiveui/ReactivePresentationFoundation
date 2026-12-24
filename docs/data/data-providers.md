# Data providers

[Docs](../README.md) > [Data](README.md) > Data providers

**In one line:** a data provider fetches data from a method or from XML for your bindings.

A data provider is an object that fetches data and offers it to [bindings](data-binding.md). RPF has two: `ObjectDataProvider` calls a method, and `XmlDataProvider` reads XML.

Both providers were made to load data from XAML, and they are rarely used today. RPF supports them because WPF has them.

> [!TIP]
> **Load data in a view model.** Do this in new code.

> [!IMPORTANT]
> **Limit: create providers in C#.** In portable builds, XAML cannot declare them by their plain element names.

## Load data in a view model instead

Call your own method, put the results in an `ObservableCollection<T>` and bind to it. The compiler checks the call, and you can test it without a window. `Catalog` is the class shown in the next section.

```csharp
using System.Collections.ObjectModel;

public sealed class CatalogViewModel
{
    public ObservableCollection<string> Fruit { get; } = [.. new Catalog().Find("Fruit")];
}
```

```xml
<ListBox ItemsSource="{Binding Fruit}" />
```

For slow work, use `async` and add the items when they arrive. See [collections](collections.md). For XML, read it into your own objects with `System.Xml.Linq`, then bind to those.

## Call a method with ObjectDataProvider

The provider creates an object, calls a method on it and keeps the result in its `Data` property.

```csharp
using System.Windows.Data;

public sealed class Catalog
{
    public string[] Find(string category) => category == "Fruit" ? ["Apple", "Pear"] : [];
}
```

```csharp
var provider = new ObjectDataProvider
{
    ObjectType = typeof(Catalog),
    MethodName = nameof(Catalog.Find),
};
provider.MethodParameters.Add("Fruit");

FruitList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding { Source = provider });
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    provider(["1. ObjectDataProvider calls Catalog.Find"]):::model
    data(["2. The result goes into Data"]):::neutral
    binding(["3. The binding reads Data, not the provider"]):::neutral
    list(["4. FruitList shows the items"]):::view
    provider --> data
    data --> binding
    binding --> list
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

When you change `MethodParameters`, the provider calls the method again and the list updates.

```csharp
provider.MethodParameters[0] = "Vegetable";
```

To use an object you already have, set `ObjectInstance` instead of `ObjectType`. Do not set both.

## Read XML with XmlDataProvider

XPath is a short language that picks parts of an XML document. `XmlDataProvider` runs an XPath query and offers the matching nodes.

```csharp
using System.Xml;

var document = new XmlDocument { XmlResolver = null };
document.LoadXml("<books><book><title>Dune</title></book><book><title>Emma</title></book></books>");

var provider = new XmlDataProvider { Document = document, XPath = "/books/book" };
BookList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding { Source = provider });
```

Each row is an XML node. Use `XPath` in the row's binding to pick the text.

```xml
<ListBox x:Name="BookList">
  <ListBox.ItemTemplate>
    <DataTemplate>
      <TextBlock Text="{Binding XPath=title}" />
    </DataTemplate>
  </ListBox.ItemTemplate>
</ListBox>
```

The list follows changes to the document, such as added and removed nodes.

Set `Source` to a `Uri` to load a file or web address. `Source` and `Document` replace each other.

## Look up the provider members

| Member | What it does |
|---|---|
| `Data` | The result. |
| `Error` | The exception from the last query, or `null`. |
| `Refresh()` | Runs the query again. |
| `DeferRefresh()` | Holds back queries while you change several settings. |
| `IsInitialLoadEnabled` | Set to `false` to stop the first query from running by itself. |
| `IsAsynchronous` | Runs the query on a background thread. It is `false` by default for `ObjectDataProvider` and `true` for `XmlDataProvider`. |

## Handle failures

> [!WARNING]
> **Watch out: a failed query is easy to miss.** The exception usually goes into `Error`, and the screen only shows no data. Check `Error` when a query finishes.

This code shows the error, or "Loaded", each time the data changes.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Data;

var subscription = provider.ObserveDataChanged()
    .Subscribe(_ => StatusText.Text = provider.Error?.Message ?? "Loaded");

Closed += (_, _) => subscription.Dispose();
```

Subscribe before the first query. To do that, create the provider with `IsInitialLoadEnabled = false`, subscribe, then call `Refresh`.

## Go deeper

See `ObjectDataProvider` and `XmlDataProvider` in the [`System.Windows.Data` reference](../reference/system-windows-data.md), and `DataSourceProvider` in the [`WindowsBase` reference](../reference/windows-base.md).

### How it works

A provider remembers the dispatcher of the thread that creates it. `Refresh` or `InitialLoad` calls `BeginQuery`. `OnQueryFinished` moves to that dispatcher if needed, then does this:

1. Stores `Error` and `Data`. A failed query has `null` data.
2. Raises `PropertyChanged` for `Data`.
3. Raises `DataChanged`.
4. Raises `PropertyChanged` for `Error`, if it changed.

A binding whose `Source` is a provider reads `Data`, not the provider.

With `IsInitialLoadEnabled` left as `true`, each change of a setting runs the query at once. Use `DeferRefresh` to run it once after several changes.

```csharp
using (provider.DeferRefresh())
{
    provider.ObjectType = typeof(Catalog);
    provider.MethodName = nameof(Catalog.Find);
    provider.MethodParameters.Add("Fruit");
}
```

### Every option

| Member | Type and default | Effect |
|---|---|---|
| `ObjectDataProvider.ObjectType` | `Type`, `null` | The type to create. |
| `ObjectDataProvider.ObjectInstance` | `object`, `null` | An object, or another provider whose `Data` is the object. |
| `ObjectDataProvider.ConstructorParameters` | `IList`, empty | Arguments for the constructor. A change creates a new object. |
| `ObjectDataProvider.MethodName` | `string`, `null` | With no name, `Data` is the object itself. |
| `ObjectDataProvider.MethodParameters` | `IList`, empty | Arguments for the method. |
| `XmlDataProvider.Document` | `XmlDocument`, `null` | A document you built. |
| `XmlDataProvider.Source` | `Uri`, `null` | A file, web or pack address. A relative address uses the base URI. |
| `XmlDataProvider.XPath` | `string`, empty | Empty selects the document node. |
| `XmlDataProvider.XmlNamespaceManager` | `null` | Namespace prefixes for the query. |

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Set both `ObjectType` and `ObjectInstance` | `InvalidOperationException` |
| No type and no instance | `Error` is an `InvalidOperationException` |
| Wrong method name or arguments, synchronous provider | `Error` is set |
| Your method throws, synchronous `ObjectDataProvider` | The exception is thrown to the caller. `Error` is not updated. |
| Your method throws, `IsAsynchronous` is `true` | `Error` is set |
| Invalid XPath | `Data` has no nodes. `Error` stays `null`. |
| Two asynchronous `ObjectDataProvider` queries overlap | The one that finishes last wins |

`XmlDataProvider` drops the result of a query that a newer setting replaced.

`ObjectDataProvider` writes to the `System.Windows.Data` trace source. Event 1 is a failed constructor, 2 is a failed method, and 3 is a missing source. `XmlDataProvider` uses 1 for a bad XPath, 2 for bad inline XML, and 3 for a failed load. See [debugging bindings](debugging-bindings.md#go-deeper) to read them.

### Threading

Create the provider and change its settings on the UI thread. An asynchronous query runs on a thread pool thread. The result comes back to the provider's dispatcher.

Your method must be safe to run off the UI thread when `IsAsynchronous` is `true`.

### Performance

`ObjectDataProvider` finds types, constructors and methods by [reflection](../platform/native-aot-and-trimming.md). Trimming can remove code that reflection needs. Calling your method directly is safer.

> [!IMPORTANT]
> **Limit: trimming is not available yet.** A `Portable` app cannot be published trimmed or as Native AOT, so this risk applies only in the future.

With `RPF.ReflectionFallbackEnabled` off, a method call on an `ObjectInstance` fails with `NotSupportedException`.

### Extend or replace it

Derive from `DataSourceProvider` to write your own. Override `BeginQuery`, then pass the result to `OnQueryFinished`. You can call `OnQueryFinished` from a background thread.

```csharp
public sealed class ClockProvider : DataSourceProvider
{
    protected override void BeginQuery() => OnQueryFinished(DateTime.Now);
}
```

The overload with an `Exception` argument reports a failure.

### Source

- `src/RPF.WindowsBase/DataSourceProvider.cs`
- `src/RPF.PresentationFramework/ObjectDataProvider.cs`
- `src/RPF.PresentationFramework/XmlDataProvider.cs`


## See also

- [Collections](collections.md)
- [Binding sources](binding-sources.md)
- [Native AOT and trimming](../platform/native-aot-and-trimming.md)
