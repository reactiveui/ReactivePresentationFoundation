# Compiled bindings

[Docs](../README.md) > [Data](README.md) > Compiled bindings

**In one line:** `{x:Bind}` creates a binding that the build checks and turns into ordinary C# code.

A compiled binding is a binding that the build turns into ordinary C# code. You write it as `{x:Bind ...}`. It is an RPF addition that WPF does not have. It builds on [data binding](data-binding.md).

## Decide when to use one

A normal `{Binding}` looks up your properties by name while the app runs, using [reflection](../platform/native-aot-and-trimming.md). A compiled binding does not.

| | `{Binding}` | `{x:Bind}` |
|---|---|---|
| Wrong property name | Found when the app runs | The build fails |
| Reads your properties | By reflection | By direct C# calls |
| Native AOT and trimming | Needs care | Works without reflection |
| Works with Microsoft's WPF backend | Yes | No |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    subgraph Reflection ["Binding"]
        direction LR
        Build(["Build:<br/>path not checked"]):::neutral --> Run(["App runs:<br/>looks up the names"]):::warn
    end
    subgraph Compiled ["x:Bind"]
        direction LR
        Check(["Build:<br/>checks the path"]):::model --> Direct(["App runs:<br/>direct C# calls"]):::model
    end
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

[Trimming and Native AOT](../platform/native-aot-and-trimming.md) can remove code that reflection needs. A `Portable` app cannot be published that way yet.

In a portable build, prefer `{x:Bind}` for the paths and options it supports. The build catches mistakes, and your app does not look up names while it runs. Use `{Binding}` for the [features `{x:Bind}` lacks](#differences-from-wpf), and for XAML that must also build for Microsoft's WPF.

## Turn on the Portable backend

> [!IMPORTANT]
> **Limit: portable builds only.** Compiled bindings need a portable build. On Windows, a `-windows` target uses Microsoft's WPF by default.

Set the backend in your project file.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
    <RPFBackend>Portable</RPFBackend>
  </PropertyGroup>
</Project>
```

`VERSION` is the version of the RPF package you installed.

## Create your first compiled binding

Add `x:DataType` to say what type the data context will be.

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:MyApp"
        x:DataType="local:Workspace">
  <StackPanel Margin="12">
    <TextBox Text="{x:Bind Name, UpdateSourceTrigger=PropertyChanged}" />
    <TextBlock Text="{x:Bind Name}" />
    <TextBlock Text="{x:Bind Address.City, FallbackValue=No city}" />
  </StackPanel>
</Window>
```

`x:DataType` does not create the object. You still set `DataContext` in code.

```csharp
public MainWindow()
{
    InitializeComponent();
    DataContext = new Workspace();
}
```

`Workspace` implements `INotifyPropertyChanged` so that the screen follows its changes.

## Use one in a data template

You can write `{x:Bind}` inside a [data template](data-templates.md).

> [!NOTE]
> **Give each template its own `x:DataType`.** It does not take the type from the window.

```xml
<ListBox ItemsSource="{x:Bind People}">
  <ListBox.ItemTemplate>
    <DataTemplate x:DataType="local:Person">
      <TextBlock Text="{x:Bind Name}" />
    </DataTemplate>
  </ListBox.ItemTemplate>
</ListBox>
```

A control template also needs its own `x:DataType`.

## Choose a path you can write

| Path | Example |
|---|---|
| A property or field | `{x:Bind Name}` |
| A nested member | `{x:Bind Address.City}` |
| A number index | `{x:Bind People[0].Name}` |
| A text index | `{x:Bind PeopleByKey['active'].Name}` |

A path cannot call a method or contain a calculation. Put that in a property on your class.

> [!WARNING]
> **Watch out: fields do not update the screen.** A field can be read, but the screen is not told when it changes. Use properties for values that change.

## Set binding options

| Option | Values |
|---|---|
| `Mode` | `Default`, `OneWay`, `TwoWay`, `OneTime`, `OneWayToSource` |
| `UpdateSourceTrigger` | `Default`, `PropertyChanged`, `LostFocus`, `Explicit` |
| `Converter` | `{StaticResource Key}` |
| `ConverterParameter`, `FallbackValue`, `TargetNullValue` | Plain text, `{StaticResource Key}` or `{x:Null}` |
| `ConverterCulture` | A culture name, such as `en-AU` |
| `StringFormat` | A .NET format string |
| `Source` | `{StaticResource Key}` or `{x:Null}` |

They mean the same as for a normal binding. The defaults are the same too. `TextBox.Text` is `TwoWay` and saves when it loses focus.

With `Source`, the binding reads from that resource, and `x:DataType` must name its type.

## Fix build errors

| Message is about | What to do |
|---|---|
| Missing `x:DataType` | Add it to the root element or to the template. |
| Unknown or inaccessible member | Check the spelling. The member must be `public` or `internal` and have a getter. |
| Read-only path with `TwoWay` | Add a setter, or set `Mode=OneWay`. |
| Unsupported option | Use only the options in the table above. |

## Go deeper

See `CompiledBinding` in the [presentation framework reference](../reference/rpf-presentation-framework.md). The support types are in the [core reference](../reference/rpf-core-and-platform.md).

### How it works

The build checks each path part against `x:DataType`. It then generates a call to `CompiledBinding.Create` with three `static` functions: read, write and observe.

At run time:

1. The root is `Source`, or the element's data context.
2. A root that is not the `x:DataType` type counts as no value.
3. The observe function subscribes to each step with `PropertyChanged`, `CollectionChanged` or a dependency property.
4. The read function returns the value. A `null` step gives no value, so the fallback shows.
5. After a change, RPF drops the subscriptions and builds them again.

An index that is out of range, or a key that is missing, also gives no value.

When the element raises `Unloaded`, the binding stops listening to the source. `Loaded` starts it again.

To save on a button press, use `UpdateSourceTrigger=Explicit` and call `UpdateSource`.

```xml
<TextBox x:Name="NoteBox" Text="{x:Bind Note, Mode=TwoWay, UpdateSourceTrigger=Explicit}" />
<Button Content="Save" Click="OnSave" />
```

```csharp
private void OnSave(object sender, RoutedEventArgs args) =>
    BindingOperations.GetBindingExpressionBase(NoteBox, TextBox.TextProperty)?.UpdateSource();
```

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Default `TwoWay` target and a read-only path | `InvalidOperationException` when the binding is set |
| Source getter throws another exception | It is not caught |
| Source setter throws | It is not caught. No validation error appears. |
| Converter throws | It is not caught |
| Target value cannot be converted back | Nothing is written and nothing is reported |
| Source value cannot be converted for the target | `FallbackValue`, or the property default |
| Path keeps changing during 32 reads | `InvalidOperationException` |
| `StaticResource` key is missing | `ResourceReferenceKeyNotFoundException` |

> [!WARNING]
> **Watch out: `Status` stays `Unattached`.** A compiled binding expression reports `Unattached` even while it works, until it is removed. It also writes nothing to `BindingDiagnostics`.

The first row happens at run time. The build rejects a read-only path only when you write `Mode=TwoWay` or `Mode=OneWayToSource`.

### Threading

Set and remove the binding on the UI thread. A source may raise its change event on another thread. RPF queues the read on the element's dispatcher.

### Performance

- Reads and writes are direct C# calls, with no property lookup by name.
- Each change rebuilds the subscriptions for the whole path, so a long path costs more.
- `OneTime` does not subscribe to the source.

### Extend or replace it

Use `CompiledBinding.Create` when you set a binding from code. You give it three functions: one reads, one writes and one watches for changes. Make them `static` so they capture nothing.

```csharp
using RPF.CompiledBindings;
using RPF.Core.CompiledBindings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

var isSelected = CompiledBinding.Create<Person, bool>(
    static person => CompiledBindingValue.From(person.IsSelected),
    static (person, value) =>
    {
        person.IsSelected = value;
        return true;
    },
    static (person, observer) => observer.Observe(person, nameof(Person.IsSelected)));
isSelected.Mode = BindingMode.TwoWay;

var style = new Style(typeof(ListBoxItem));
style.Setters.Add(new Setter(ListBoxItem.IsSelectedProperty, isSelected));
PeopleList.ItemContainerStyle = style;
```

This links the selected state of each row to its `Person`. Each row gets its own link. Pass `null` as the write function for a read-only value.

Wrap this code in `#if RPF_PORTABLE` if the same project also builds for Microsoft's WPF.

`CompiledBinding<T>` has `Mode`, `UpdateSourceTrigger`, `Source`, `Converter`, `ConverterParameter` and `ConverterCulture`. It also has `FallbackValue`, `TargetNullValue` and `StringFormat`.

### Differences from WPF

Microsoft's WPF has no `{x:Bind}`. Compared with `{Binding}` in RPF:

- Without a converter, only basic .NET values convert. Type converters are not used, so the text `Red` does not become a brush.
- There are no validation rules, `INotifyDataErrorInfo` errors or `Delay`.
- `ElementName` and `RelativeSource` are not available. Use `{Binding}` for them. You can use both kinds in one window.
- A portable app still cannot be published with trimming or Native AOT. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

### Source

- `src/RPF.Xaml.Compiler/CompiledBindingEmitter.cs` and `CompiledBindingPath.cs`
- `src/RPF.PresentationFramework/CompiledBindingExpression.cs`
- `src/RPF.Core/CompiledBindings/CompiledBindingController.cs`


## See also

- [Data binding](data-binding.md)
- [Data templates](data-templates.md)
- [Native AOT and trimming](../platform/native-aot-and-trimming.md)
