# Value converters

[Docs](../README.md) > [Data](README.md) > Value converters

**In one line:** a value converter changes a value on its way between your data and the screen.

A value converter is a class that changes a value while a [binding](data-binding.md) copies it. For example, your data holds `true` or `false`, but the screen needs to show or hide an element.

## Show or hide with a built-in converter

`BooleanToVisibilityConverter` turns `true` into `Visibility.Visible` and `false` into `Visibility.Collapsed`. A collapsed element takes no space.

Declare the converter once as a resource.

> [!IMPORTANT]
> **Limit: map the built-in converter's namespace.** Portable builds do not accept `<BooleanToVisibilityConverter />` without a prefix. Use `clr-namespace`, as shown here.

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wpf="clr-namespace:System.Windows.Controls;assembly=PresentationFramework">
  <Window.Resources>
    <wpf:BooleanToVisibilityConverter x:Key="BoolToVisibility" />
  </Window.Resources>
  <StackPanel>
    <CheckBox Content="Show details" IsChecked="{Binding ShowDetails}" />
    <TextBlock Text="These are the details."
               Visibility="{Binding ShowDetails, Converter={StaticResource BoolToVisibility}}" />
  </StackPanel>
</Window>
```

The data context here needs a `bool ShowDetails` property that raises `PropertyChanged`.

## Write your own converter

Implement `IValueConverter`. `Convert` runs from source to target. `ConvertBack` runs from target to source.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MyApp;

public sealed class CelsiusToFahrenheitConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double celsius ? ((celsius * 9 / 5) + 32).ToString("F1", culture) : Binding.DoNothing;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        double.TryParse(value as string, NumberStyles.Float, culture, out var fahrenheit)
            ? (fahrenheit - 32) * 5 / 9
            : DependencyProperty.UnsetValue;
}
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Source(["Source<br/>Celsius, a double"]):::vm
    Converter(["Converter"]):::vm
    Target(["Target<br/>TextBox.Text"]):::view
    Source -->|"Convert"| Converter
    Converter -->|"text"| Target
    Target -->|"ConvertBack"| Converter
    Converter -->|"number"| Source
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
```

`DependencyProperty` is in the `System.Windows` namespace. Use the converter in XAML like this:

```xml
<Window.Resources>
  <local:CelsiusToFahrenheitConverter x:Key="ToFahrenheit" />
</Window.Resources>

<TextBox Text="{Binding Celsius, Converter={StaticResource ToFahrenheit}}" />
```

`xmlns:local="clr-namespace:MyApp"` on the root element lets XAML find your class.

## Return a special value

| Return value | What the binding does |
|---|---|
| `Binding.DoNothing` | Copies nothing this time. |
| `DependencyProperty.UnsetValue` | Treats the value as missing. In `Convert`, the binding uses `FallbackValue`, or the property's default value. In `ConvertBack`, it writes nothing. |

> [!WARNING]
> **Watch out: do not throw for bad input.** Return one of these values instead.

To show a message to the user, see [validation](validation.md).

## Pass a setting with ConverterParameter

`ConverterParameter` sends one extra value to the converter. Your converter reads it as `parameter`.

```xml
<TextBlock Text="{Binding Price, Converter={StaticResource Money}, ConverterParameter=NZD}" />
```

Here `Money` is a converter that you write and declare as a resource.

> [!NOTE]
> **`ConverterParameter` is a fixed value.** It cannot be a binding.

To use two values that both change, use a [multi-binding](multi-and-priority-bindings.md).

## Decide if you need a converter

| You want to | Use |
|---|---|
| Format a number or date as text | `StringFormat` |
| Show text for `null` | `TargetNullValue` |
| Change a value to another type or meaning | A converter |
| Combine several values | A multi-value converter |
| Prepare text that only one screen needs | A property on your view model |

A view model property is often the simplest choice, because you can test it without a window. A converter suits a display change that many screens share, such as `true` to `Visibility`.

## Go deeper

See `IValueConverter` and `IMultiValueConverter` in the [`System.Windows.Data` reference](../reference/system-windows-data.md). `BooleanToVisibilityConverter` and `AlternationConverter` are in the [`System.Windows.Controls` reference](../reference/system-windows-controls.md).

### How it works

On the way to the target, RPF does this:

1. Calls `Convert`. `targetType` is the type of the target property. `culture` is `ConverterCulture`, or the current culture.
2. If the result is `null` and `TargetNullValue` is set, uses that value.
3. If the result has the wrong type, converts it with the type converter for the two types.
4. If the target rejects the result, uses `FallbackValue` or the property default.

On the way back, RPF calls `ConvertBack` with the source property type. It then converts a wrong type in the same way.

A path that does not resolve skips your converter.

A multi-value converter is a converter that takes several values and returns one. It implements `IMultiValueConverter`. It receives an array with one value from each binding. It works with `MultiBinding`.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MyApp;

public sealed class FullNameConverter : IMultiValueConverter
{
    public object? Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [string first, string last] ? $"{first} {last}" : DependencyProperty.UnsetValue;

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This converter is one-way.");
}
```

See [multi and priority bindings](multi-and-priority-bindings.md) for the XAML.

A culture is the set of rules for a language and region, such as how to write dates. Pass `culture` to `ToString` and `TryParse`. Do not use the current thread culture, because the two can differ.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| `Convert` or `ConvertBack` throws | The exception reaches the caller. RPF does not catch it. |
| `Convert` returns `DoNothing` | The target keeps its value |
| `ConvertBack` returns `DoNothing` | The source is not written, and no error is added |
| `ConvertBack` returns `UnsetValue` | A conversion error is added to the field |
| A result cannot be converted to the needed type | The same as `UnsetValue` |

A failed `Convert` result can be reported to [`BindingDiagnostics`](debugging-bindings.md#go-deeper).

### Threading

Converters run on the dispatcher thread of the target.

### Performance

- RPF calls your converter on each transfer. Keep it short and free of slow work.
- One instance in a resource serves every binding that uses it. Do not keep per-element state in it.
- Converting a `double` or other value type boxes it.

### Differences from WPF

These apply to portable builds:

- A converter in XAML must come from `{StaticResource Key}`. Declare it in a `Resources` section on the window or a parent.
- In `{Binding ...}` markup, `ConverterParameter` must be plain text.
- WPF can turn a `ConvertBack` exception into a validation error. RPF lets it reach the caller.

### Source

- `src/RPF.PresentationFramework/BindingExpression.cs` and `BindingExpression.Transfers.cs`
- `src/RPF.PresentationFramework/DefaultValueConverter.cs`
- `src/RPF.PresentationFramework/BooleanToVisibilityConverter.cs`


## See also

- [Data binding](data-binding.md)
- [Multi and priority bindings](multi-and-priority-bindings.md)
- [Validation](validation.md)
