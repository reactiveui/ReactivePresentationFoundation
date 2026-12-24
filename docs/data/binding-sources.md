# Binding sources

[Docs](../README.md) > [Data](README.md) > Binding sources

**In one line:** pick where a binding reads from, such as another element, a parent or a resource.

By default, the source of a [binding](data-binding.md) is the [data context](data-binding.md#give-elements-their-data-with-the-data-context). This page shows the other choices.

## Pick a source

| You want to read from | Use |
|---|---|
| The data for this screen | `{Binding Name}` |
| Another named element | `ElementName` |
| The element itself, a parent or a template owner | `RelativeSource` |
| An object in your resources | `Source` |
| A constant or static property | `x:Static` |

> [!NOTE]
> **Set only one source property.** Use one of `Source`, `ElementName` and `RelativeSource` on a binding.

## Read another element with ElementName

Give an element a name with `x:Name`. Then bind to its properties.

```xml
<StackPanel>
  <Slider x:Name="SizeSlider" Minimum="10" Maximum="40" Value="16" />
  <TextBlock Text="Sample text"
             FontSize="{Binding Value, ElementName=SizeSlider}" />
</StackPanel>
```

Move the slider and the text grows. No C# is needed.

## Read itself or a parent with RelativeSource

`RelativeSource` finds the source by its position, compared with the element that has the binding.

### Read the same element with Self

`Self` reads another property of the same element.

```xml
<Border Width="100"
        Height="{Binding Width, RelativeSource={RelativeSource Self}}" />
```

### Search parents with FindAncestor

An ancestor is a parent of an element, or a parent of its parent, and so on. `FindAncestor` searches upward for an ancestor of the type you give.

```xml
<Button Content="Delete"
        Command="{Binding DataContext.DeleteCommand,
                          RelativeSource={RelativeSource AncestorType={x:Type ItemsControl}}}"
        CommandParameter="{Binding}" />
```

This pattern is common inside a list. The data context of each row is one item. The delete [command](../fundamentals/commands.md) is on the view model of the whole list, so the button searches upward for it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    button(["1. Start at the Button that has the binding"]):::model
    panel(["2. Check its parent: not an ItemsControl"]):::neutral
    higher(["3. Check each parent above it"]):::neutral
    list(["4. Stop at the ItemsControl: it matches"]):::view
    command(["5. Read DataContext.DeleteCommand from it"]):::view
    button --> panel
    panel --> higher
    higher --> list
    list --> command
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

`AncestorLevel=2` picks the second match instead of the first.

### Read the templated control with TemplatedParent

The templated parent is the control that uses a control template. `TemplatedParent` reads from that control.

```xml
<ControlTemplate TargetType="Button">
  <Border Background="{Binding Background, RelativeSource={RelativeSource TemplatedParent}}">
    <ContentPresenter />
  </Border>
</ControlTemplate>
```

[`{TemplateBinding Background}`](../fundamentals/templates.md) is a shorter form for the simple one-way case.

### Read the item before with PreviousData

In a list, `PreviousData` reads the item before the current one. It has no value for the first item.

It is rarely used. If the text depends on the order of your data, a property on each item is often clearer and easier to test.

```xml
<TextBlock Text="{Binding Name, RelativeSource={RelativeSource PreviousData},
                          StringFormat='After {0}', FallbackValue=First in the list}" />
```

Put this inside a [data template](data-templates.md).

## Read an object in resources with Source

`Source` with `StaticResource` binds to a resource.

> [!IMPORTANT]
> **Limit: markup takes a resource only.** In portable builds, `Source` in `{Binding ...}` markup accepts only `{StaticResource Key}`. To use another object as the source, set `Binding.Source` in code.

```xml
<Window.Resources>
  <local:AppSettings x:Key="Settings" />
</Window.Resources>

<TextBlock Text="{Binding UserName, Source={StaticResource Settings}}" />
```

`xmlns:local="clr-namespace:MyApp"` on the root element maps the `local` prefix to your C# namespace.

## Read a static member with x:Static

A static member belongs to a type, not to an object. `x:Static` reads it once.

```xml
<TextBlock Text="{x:Static local:AppInfo.Name}" />
```

```csharp
public static class AppInfo
{
    public static string Name => "Inventory";
}
```

> [!WARNING]
> **Watch out: `x:Static` is not a binding.** The screen does not change when the value changes later.

## Go deeper

See `Binding` and `RelativeSource` in the [`System.Windows.Data` reference](../reference/system-windows-data.md), and `PropertyPath` in the [framework reference](../reference/system-windows-framework.md).

### How it works

RPF resolves the source when the binding attaches, and again when the context that selects it changes.

| Source | How RPF finds it | When it looks again |
|---|---|---|
| Data context | The element's `DataContext` | The data context changes |
| `ElementName` | Searches name scopes, from the element outward. From a template part, it searches that template's names only. | The name scopes above the element change |
| `Self` | The element itself | Never |
| `TemplatedParent` | The control that owns the template | Never |
| `FindAncestor` | Walks up the tree and counts type matches up to `AncestorLevel` | Until it finds one. It then keeps that object. |
| `PreviousData` | The data context of the item before | That item's data context changes |
| `Source` | The object you set | Never |

A type matches `FindAncestor` when the ancestor is an instance of `AncestorType`. Derived types and interfaces match.

> [!WARNING]
> **Watch out: a found ancestor is kept.** If you move the element under another parent while the binding stays attached, it still reads the old ancestor.

A `CollectionViewSource` as the source gives its view. A `DataSourceProvider` gives its `Data`.

A binding can follow a static property that changes. In new code, prefer an object that implements `INotifyPropertyChanged`. Build the path from the property itself, in code. Here `ThemeText` is a `TextBlock` in your window.

```csharp
var property = typeof(ThemeSettings).GetProperty(nameof(ThemeSettings.Theme))!;
var binding = new Binding { Path = new PropertyPath("(0)", property) };
BindingOperations.SetBinding(ThemeText, TextBlock.TextProperty, binding);
```

The class announces changes with a static event:

```csharp
using System.ComponentModel;

public static class ThemeSettings
{
    private static string _theme = "Light";

    public static event PropertyChangedEventHandler? StaticPropertyChanged;

    public static string Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            StaticPropertyChanged?.Invoke(null, new(nameof(Theme)));
        }
    }
}
```

RPF looks for a `StaticPropertyChanged` event first. Otherwise it listens to `EventHandler` events named after a property, such as `ThemeChanged`.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| `AncestorLevel` below 1 | `ArgumentOutOfRangeException` |
| Set `AncestorType` or `AncestorLevel` in another mode | `InvalidOperationException` |
| `FindAncestor` with no `AncestorType` | `InvalidOperationException` |
| Name or ancestor not found | The target shows the fallback. RPF tries again when the tree changes. |
| `Source` set to `null` | The binding has no source. It does not fall back to the data context. |

A name or ancestor that is not found is reported only to [`BindingDiagnostics`](debugging-bindings.md#go-deeper).

### Threading

A static event may be raised on any thread. RPF calls the binding on the thread that subscribed.

### Extend or replace it

Trimming and Native AOT can remove what [reflection](../platform/native-aot-and-trimming.md) needs to find a static event. Registering the event avoids that. This is an RPF addition, so it compiles only in portable builds.

> [!IMPORTANT]
> **Limit: registration only prepares your code.** A `Portable` app cannot be published trimmed or as Native AOT yet.

```csharp
#if RPF_PORTABLE
RPF.RuntimeTypeRegistry.RegisterStaticPropertyChanged(
    typeof(ThemeSettings),
    static handler => ThemeSettings.StaticPropertyChanged += handler,
    static handler => ThemeSettings.StaticPropertyChanged -= handler);
#endif
```

RPF registers `SystemParameters` itself. Pass an empty property name from your handler to refresh all static bindings of the type.

### Differences from WPF

These apply to portable builds:

- `x:Reference` is not supported. Use `ElementName`.
- `Source` in `{Binding ...}` markup takes only `{StaticResource Key}`.

### Source

- `src/RPF.PresentationFramework/BindingValueObserver.ElementName.cs`
- `src/RPF.PresentationFramework/BindingValueObserver.RelativeSource.cs`
- `src/RPF.PresentationFramework/StaticPropertySource.cs`
- `src/RPF.WindowsBase/RuntimeTypeRegistry.StaticPropertyChanges.cs`


## See also

- [Data binding](data-binding.md)
- [Data templates](data-templates.md)
- [Data providers](data-providers.md)
