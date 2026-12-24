# Data binding

[Docs](../README.md) > [Data](README.md) > Data binding

**In one line:** data binding links an element property to your data, so you do not copy values yourself.

Data binding is a link between a property of an element and a property of your data. When one changes, the other updates. People also say "a binding". You can [limit a binding to one direction](#choose-the-direction-with-mode).

## Create your first binding

Start with a view model. A view model is a class that holds the data and actions for one screen. It knows nothing about the controls that show it.

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HelloBinding;

public sealed class GreetingViewModel : INotifyPropertyChanged
{
    private string _name = "Ada";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            Notify();
            Notify(nameof(Greeting));
        }
    }

    public string Greeting => $"Hello, {Name}";

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new(property));
}
```

Next, write the screen. `{Binding Name}` means "use the `Name` property of the data".

```xml
<Window x:Class="HelloBinding.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Hello" Width="300" Height="150">
  <StackPanel Margin="12">
    <TextBox x:Name="NameBox" Text="{Binding Name, UpdateSourceTrigger=PropertyChanged}" />
    <TextBlock Text="{Binding Greeting}" />
  </StackPanel>
</Window>
```

Last, give the window its data.

```csharp
using System.Windows;

namespace HelloBinding;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new GreetingViewModel();
    }
}
```

Type in the box. The greeting changes with each letter.

## Give elements their data with the data context

The data context is the object that an element's bindings read from when you name no other source. An element inherits it from its parent. You set it with the `DataContext` property.

In the example, you set it on the window. The `TextBox` and the `TextBlock` both use it.

You can set a different data context on any element. Its children then use that one.

```xml
<StackPanel DataContext="{Binding Address}">
  <TextBlock Text="{Binding Street}" />
  <TextBlock Text="{Binding City}" />
</StackPanel>
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TD
    Window(["Window<br/>DataContext: view model"]):::view
    Name(["TextBox<br/>reads the view model"]):::view
    Panel(["StackPanel<br/>DataContext: Address"]):::view
    Street(["TextBlock<br/>reads Address.Street"]):::view
    City(["TextBlock<br/>reads Address.City"]):::view
    Window -->|"inherits"| Name
    Window -->|"sets its own"| Panel
    Panel -->|"inherits"| Street
    Panel -->|"inherits"| City
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
```

## Choose the property with a binding path

The binding path is the text that says which property to read. It can follow properties into other objects.

| Path | What it reads |
|---|---|
| `{Binding Name}` | `Name` on the data context |
| `{Binding Address.City}` | `City` on the object in `Address` |
| `{Binding People[0].Name}` | `Name` of the first item |
| `{Binding}` | The data context itself |

> [!WARNING]
> **Watch out: a misspelled path fails silently.** The app builds and runs, but the element shows nothing or an old value. See [debugging bindings](debugging-bindings.md).

The source is the object a binding reads from. The target is the element property that the binding sets. In the first example, the view model is the source and `TextBox.Text` is the target.

## Tell the screen about changes

> [!WARNING]
> **Watch out: the screen does not update by itself.** A binding reads your property once when it starts. It learns about a later change only if your class tells it.

This is called change notification. A view model does it with `INotifyPropertyChanged`. A list does it with [`ObservableCollection<T>`](collections.md).

For a view model, implement `INotifyPropertyChanged` and raise `PropertyChanged` with the property name. If one property depends on another, raise the event for both. `Greeting` in the first example does this.

If the screen does not update, check this first. See [debugging bindings](debugging-bindings.md).

## Choose the direction with Mode

`Mode` says which way values travel.

| Mode | What happens |
|---|---|
| `OneWay` | Source changes go to the target. |
| `TwoWay` | Changes go both ways. |
| `OneTime` | The target reads the source when the binding starts, then stops listening. |
| `OneWayToSource` | Target changes go to the source. |
| `Default` | The target property decides. |

![A view model property Name linked to a TextBox. OneWay, TwoWay and OneTime copy from the view model to the TextBox. TwoWay and OneWayToSource copy from the TextBox to the view model.](../images/data/binding-directions.jpg)

You rarely need to write `Mode`. A `TextBox.Text` binding is `TwoWay` by default. A `TextBlock.Text` binding is `OneWay` by default.

```xml
<TextBlock Text="{Binding CreatedAt, Mode=OneTime}" />
<Slider Value="{Binding Volume, Mode=TwoWay}" />
```

## Choose when to save with UpdateSourceTrigger

`UpdateSourceTrigger` says when a `TwoWay` or `OneWayToSource` binding writes to the source.

| Value | When the source is written |
|---|---|
| `PropertyChanged` | Every time the target changes. |
| `LostFocus` | When the element loses keyboard focus. |
| `Explicit` | Only when your code calls `UpdateSource()`. |
| `Default` | The target property decides. `TextBox.Text` uses `LostFocus`. |

> [!WARNING]
> **Watch out: typing is not saved at once.** By default, `TextBox.Text` writes to your data only when the box loses focus.

Keep the default for most text boxes. Use `PropertyChanged` when the screen must react to each letter, such as a search or a live check. Use `Explicit` for a form with a Save button.

Many apps handle Save another way. The view model keeps the typed values, and a [command](../fundamentals/commands.md) saves them.

```xml
<TextBox x:Name="NoteBox" Text="{Binding Note, UpdateSourceTrigger=Explicit}" />
<Button Content="Save" Click="OnSave" />
```

```csharp
private void OnSave(object sender, RoutedEventArgs args) =>
    NoteBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
```

A binding expression is the live link for one property of one element. `GetBindingExpression` returns it, as a `BindingExpression`.

## Wait for the user to stop typing with Delay

`Delay` is a time in milliseconds. The binding waits that long after the last change before it writes to the source. This helps when each write starts slow work, such as a search.

```xml
<TextBox Text="{Binding SearchText, UpdateSourceTrigger=PropertyChanged, Delay=500}" />
```

## Format text with StringFormat

`StringFormat` formats a value when the target shows text. It uses normal .NET format strings.

```xml
<TextBlock Text="{Binding Price, StringFormat=C}" />
<TextBlock Text="{Binding Price, StringFormat='Total: {0:C}'}" />
```

The first line formats the value as money. The second puts it inside a sentence.

> [!IMPORTANT]
> **Limit: no leading `{}` in `{Binding ...}` markup.** In portable builds, `StringFormat` does not remove it. Start the format with ordinary text, or use a short form such as `StringFormat=C`.

## Show something when there is no value

`FallbackValue` is the value the target shows when the binding cannot get one. `TargetNullValue` covers a value that is `null`.

| Option | When it is used |
|---|---|
| `FallbackValue` | The binding cannot get a value, for example because `Address` is `null` in `Address.City`. |
| `TargetNullValue` | The binding reaches the property, and its value is `null`. |

```xml
<TextBlock Text="{Binding Address.City, FallbackValue=No address, TargetNullValue=No city}" />
```

## Observe it reactively

This example watches the text that the `TextBox` binding changes, with no event handler.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = NameBox.ObserveText()
    .Subscribe(static text => System.Diagnostics.Debug.WriteLine(text));

// Stop listening when the window closes.
Closed += (_, _) => subscription.Dispose();
```

`element.ObserveDataContext()` does the same for the data context. It needs `using System.Windows;`. See [observable properties and events](../reactive/README.md).

## Go deeper

This part is for readers who want exact behavior. The types are in the [`System.Windows.Data` reference](../reference/system-windows-data.md): `Binding`, `BindingBase`, `BindingExpression` and `BindingOperations`.

### How it works

`BindingOperations.SetBinding` seals the `Binding` and creates a `BindingExpression`. A `BindingValueObserver` inside it finds the source and walks the path.

RPF picks the source in this order:

1. A path that starts with a static property given as a path parameter needs no source object.
2. `Source`, if you set it, even to `null`.
3. `ElementName`, searched outward through name scopes.
4. `RelativeSource`.
5. The data context.

The source object then gets two adjustments:

- A `DataSourceProvider` supplies its `Data`.
- A `CollectionViewSource` supplies its view. `BindsDirectlyToSource` turns this off.

For each path step, RPF finds a public property with `Type.GetProperty`, or a matching indexer. It remembers the property for that step until the owner object changes. It listens with `PropertyChanged`, or with the dependency property's change stream on a `DependencyObject`.

A value travels from source to target like this:

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TD
    Read(["Read the path"]):::model --> Convert(["Run your Converter"]):::model
    Convert --> Null(["Apply TargetNullValue"]):::model
    Null --> Type(["Convert to the target type,<br/>or apply StringFormat"]):::model
    Type --> Check{"Value accepted?"}:::neutral
    Check -->|"yes"| Set(["Set the target"]):::view
    Check -->|"no"| Fall(["Use FallbackValue,<br/>else the property default"]):::warn
    Fall --> Set
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

A path that does not resolve skips your converter and goes straight to the fallback.

The trip back to the source is covered in [validation](validation.md#go-deeper). After a successful write, a `TwoWay` binding reads the property again. A setter that changes the value therefore shows its result on screen.

`Delay` uses one `DispatcherTimer` per expression, at `Background` priority. Each new edit restarts it. It applies only to the `PropertyChanged` trigger.

`LostFocus` uses the element's `LostFocus` event, which follows logical focus. A menu or toolbar with its own focus scope does not raise it.

Inside a [`BindingGroup`](validation.md#extend-or-replace-it), a binding with the `Default` trigger does not write on its own.

### Every option

These members are not shown above. `Source`, `ElementName` and `RelativeSource` are in [binding sources](binding-sources.md).

| Member | Type and default | Effect |
|---|---|---|
| `Binding.Path` | `PropertyPath`, empty | An empty path or `.` binds the source object itself. |
| `BindsDirectlyToSource` | `bool`, `false` | Binds to the `CollectionViewSource`, not its view. |
| `AsyncState` | `object`, `null` | A value for an asynchronous data source. |
| `ConverterCulture` | `CultureInfo`, `null` | `null` means the current thread culture. |
| `BindingGroupName` | `string`, empty | The group to join. |
| `NotifyOnTargetUpdated`, `NotifyOnSourceUpdated` | `bool`, `false` | Raise the copy events shown below. |
| `Binding.DoNothing` | value | A converter returns it to leave the other side unchanged. |
| `BindingExpression.ResolvedSource` | `object` | The object that owns the last property in the path. |
| `BindingExpression.IsDirty` | `bool` | The target holds an edit that the source has not accepted. |

Create a binding in code when you choose the path while the app runs. Here `GreetingText` is a `TextBlock`.

```csharp
var binding = new Binding(nameof(GreetingViewModel.Greeting)) { Mode = BindingMode.OneWay };
BindingOperations.SetBinding(GreetingText, TextBlock.TextProperty, binding);
```

Only a [dependency property](../fundamentals/dependency-properties.md) can be the target. Remove the binding with `BindingOperations.ClearBinding(GreetingText, TextBlock.TextProperty)`.

To run code when a value is copied, set `NotifyOnTargetUpdated=True` or `NotifyOnSourceUpdated=True`. Then handle the element's `TargetUpdated` or `SourceUpdated` event.

```xml
<TextBlock x:Name="TotalText" Text="{Binding Total, NotifyOnTargetUpdated=True}" />
```

```csharp
// In the window's constructor, after InitializeComponent.
TotalText.TargetUpdated += OnTotalShown;

private void OnTotalShown(object? sender, DataTransferEventArgs args) =>
    System.Diagnostics.Debug.WriteLine(args.Property.Name);
```

`DataTransferEventArgs` is in `System.Windows.Data`.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| Change a `Binding` after it was used | `InvalidOperationException` |
| Set two of `Source`, `ElementName`, `RelativeSource` | `InvalidOperationException` |
| Add `null` to `ValidationRules` | `ArgumentNullException` |
| Bind a read-only dependency property | `ArgumentException` |
| `TwoWay` or `OneWayToSource` on a read-only source property | `InvalidOperationException` when the binding attaches |
| `UpdateSource` or `UpdateTarget` on a removed binding | `InvalidOperationException` |
| Your converter throws | The exception reaches the caller. RPF does not catch it. |
| A source getter throws | The target shows the fallback. A later notification reads it again. |
| Source changes keep arriving during conversion, 32 times | `InvalidOperationException` |

### Threading

Call `SetBinding`, `ClearBinding`, `UpdateSource` and `UpdateTarget` on the target's dispatcher thread. Another thread gets `InvalidOperationException`.

A source may raise `PropertyChanged` from another thread. RPF queues the read on the dispatcher. Collections are different, so see [collections](collections.md#go-deeper).

`IsAsync=True` reads the property on a thread pool thread, so the window stays responsive. `FallbackValue` shows while the value loads.

```xml
<TextBlock Text="{Binding Report, IsAsync=True, FallbackValue=Loading...}" />
```

- A source write also runs on a thread pool thread.
- A `DependencyObject` source is always read on the dispatcher thread.
- If the getter throws, the fallback stays.

> [!WARNING]
> **Watch out: `IsAsync` needs thread-safe properties.** Both the getter and the setter can run off the UI thread. For most slow work, load the data with `async` and then set the property.

### Performance

- A `{Binding}` reads and writes properties by reflection. Value types are boxed.
- `OneTime` and `OneWayToSource` do not listen to source changes.
- The built-in type converter for a pair of types is chosen once per dispatcher.
- Source subscriptions hold the binding weakly. A long-lived view model does not keep a closed window alive.

A [compiled binding](compiled-bindings.md) replaces the reflection with direct C# calls.

### Extend or replace it

| Setting | Effect |
|---|---|
| `Converter`, `ValidationRules`, `UpdateSourceExceptionFilter` | Your code in the pipeline. |
| `RPF.ReflectionFallbackEnabled` app switch | Default: on when the runtime supports dynamic code. When off, register each source type. |
| `RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))` | Keeps the properties of `T` for path lookup. |
| `Switch.System.Windows.Data.Binding.IListIndexerHidesCustomIndexer` app switch | An `int` indexer on an `IList` reads through `IList`. |

With the switch off, a binding to an unregistered type throws `RuntimeTypeRegistrationException`. The switch is read once.

### Differences from WPF

These apply to portable builds:

- Path lookup uses public properties and indexers, plus `DataRowView` columns. It does not ask `ICustomTypeDescriptor`.
- In `{Binding ...}` markup, `ConverterParameter` must be plain text.
- `ConverterCulture` cannot be written in `{Binding ...}` markup. Set it in code.
- Binding failures write nothing to a trace source. See [debugging bindings](debugging-bindings.md#go-deeper).

Where [compiled bindings](compiled-bindings.md) support what you need, prefer them.

### Source

- `src/RPF.PresentationFramework/Binding.cs`
- `src/RPF.PresentationFramework/BindingBase.cs`
- `src/RPF.PresentationFramework/BindingExpression.cs` and `BindingExpression.Transfers.cs`
- `src/RPF.PresentationFramework/BindingValueObserver.cs`
- `src/RPF.PresentationFramework/BindingIndexerResolver.cs`


## See also

- [Collections](collections.md)
- [Binding sources](binding-sources.md)
- [Value converters](value-converters.md)
- [Validation](validation.md)
- [Compiled bindings](compiled-bindings.md)
