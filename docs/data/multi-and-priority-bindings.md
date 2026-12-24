# Multi and priority bindings

[Docs](../README.md) > [Data](README.md) > Multi and priority bindings

**In one line:** build one value from several sources, or show a quick value while a slow one loads.

A normal [binding](data-binding.md) reads one value. A multi-binding builds one value from several. A priority binding tries several values and shows the best one that is ready.

## Join values with MultiBinding

A `MultiBinding` holds a list of `Binding` objects. You write it with [property element syntax](../fundamentals/xaml.md).

For plain text, `StringFormat` is enough. `{0}` is the first value and `{1}` is the second.

```xml
<TextBlock>
  <TextBlock.Text>
    <MultiBinding StringFormat="{}{0} {1}">
      <Binding Path="FirstName" />
      <Binding Path="LastName" />
    </MultiBinding>
  </TextBlock.Text>
</TextBlock>
```

The `{}` at the start tells XAML that the braces are part of the text.

> [!IMPORTANT]
> **Limit: portable XAML is stricter.** Each child must be a `<Binding>` element, and a converter must come from `{StaticResource Key}`. You cannot put a `MultiBinding` or `PriorityBinding` inside another one.

## Join values with a converter

This uses a [multi-value converter](value-converters.md#how-it-works). That page shows the code for `FullNameConverter`.

```xml
<Window.Resources>
  <local:FullNameConverter x:Key="FullName" />
</Window.Resources>

<TextBlock>
  <TextBlock.Text>
    <MultiBinding Converter="{StaticResource FullName}" FallbackValue="Unknown">
      <Binding Path="FirstName" />
      <Binding Path="LastName" />
    </MultiBinding>
  </TextBlock.Text>
</TextBlock>
```

`local` is a prefix you map to your namespace with `xmlns:local="clr-namespace:MyApp"`. The converter runs again when any of the values changes.

## Enable a button from several fields

A multi-binding can also read other elements.

If the button runs an action in your app, a command is usually the better choice. A [command](../fundamentals/commands.md) keeps the rule in your view model.

Declare the converter with `<local:AllFilledConverter x:Key="AllFilled" />` in a `Resources` section.

```xml
<Button Content="Sign in">
  <Button.IsEnabled>
    <MultiBinding Converter="{StaticResource AllFilled}">
      <Binding Path="Text" ElementName="UserBox" />
      <Binding Path="Text" ElementName="ServerBox" />
    </MultiBinding>
  </Button.IsEnabled>
</Button>
```

```csharp
using System.Globalization;
using System.Windows.Data;

public sealed class AllFilledConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        Array.TrueForAll(values, static value => value is string { Length: > 0 });

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This converter is one-way.");
}
```

## Show the best value with PriorityBinding

A `PriorityBinding` lists bindings from best to worst. The target shows the first one in the list that has a value. When a better one gets a value, the target switches to it.

It exists to show a quick answer while a slow one loads, and it is rarely used today. RPF supports it because WPF has it. In new code, load with `async` in your view model and set one property each time a better answer arrives:

```csharp
// The Report setter raises PropertyChanged.
Report = Title;
Report = await LoadSummaryAsync(token);
Report = await LoadFullReportAsync(token);
```

`IsAsync=True` reads a property on a background thread, so the window stays responsive.

```xml
<TextBlock>
  <TextBlock.Text>
    <PriorityBinding FallbackValue="Loading...">
      <Binding Path="FullReport" IsAsync="True" />
      <Binding Path="Summary" IsAsync="True" />
      <Binding Path="Title" />
    </PriorityBinding>
  </TextBlock.Text>
</TextBlock>
```

`Title` shows first. `Summary` replaces it when it is ready. `FullReport` replaces both when it is ready.

> [!WARNING]
> **Watch out: `IsAsync` getters run on another thread.** The getters must be safe to call from there.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    full{"Does FullReport have a value?"}:::model
    full -->|"yes"| showFull(["Show FullReport"]):::view
    full -->|"no"| summary{"Does Summary have a value?"}:::neutral
    summary -->|"yes"| showSummary(["Show Summary"]):::view
    summary -->|"no"| title{"Does Title have a value?"}:::neutral
    title -->|"yes"| showTitle(["Show Title"]):::view
    title -->|"no"| fallback(["Show the FallbackValue: Loading..."]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Look up the binding members

| Member | What it does |
|---|---|
| `MultiBinding.Bindings` | The child bindings, in order. |
| `MultiBinding.Converter` | Combines the values. |
| `MultiBinding.StringFormat` | Formats the values as text. |
| `MultiBinding.Mode`, `UpdateSourceTrigger` | Direction and timing. |
| `FallbackValue`, `TargetNullValue` | Values to use when there is no result. |
| `PriorityBinding.Bindings` | The bindings, from best to worst. |

## Go deeper

See `MultiBinding` and `PriorityBinding` in the [`System.Windows.Data` reference](../reference/system-windows-data.md).

### How it works

A `MultiBinding` creates one child expression for each `Binding`. When any child changes, RPF does this:

1. Collects one value from each child.
2. Calls your `Converter`. A child that has no value passes `DependencyProperty.UnsetValue`.
3. Without a converter, one missing value makes the whole result missing.
4. Applies `StringFormat`, then `TargetNullValue`.
5. Uses `FallbackValue`, or the property default, if the target rejects the result.

A `TwoWay` multi-binding writes back in this order:

1. `ValidationRule` objects with `RawProposedValue` run on the target value.
2. `ConvertBack` returns one value for each child, in order.
3. Each value is converted to its source type. One failure stops the whole write.
4. Rules with `ConvertedProposedValue` run.
5. Each child source is written. `Binding.DoNothing` skips that source.

```csharp
public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
    value is string text && text.Split(' ', 2) is [var first, var last]
        ? [first, last]
        : [Binding.DoNothing, Binding.DoNothing];
```

A `PriorityBinding` takes the first child in its list that has a value. It keeps listening to the children above that one. It stops listening to the children below it.

A child has a value when its path resolves, or when that child has its own `FallbackValue`. An `IsAsync` child has no value until its read finishes.

> [!WARNING]
> **Watch out: a child `FallbackValue` wins.** The child then always has a value, so RPF never tries the children below it. Set `FallbackValue` on the `PriorityBinding` instead.

A write from a priority binding goes to the active child.

### Every option

`MultiBinding` also has `ConverterParameter`, `ConverterCulture`, `ValidationRules`, `ValidatesOnExceptions`, `UpdateSourceExceptionFilter` and the `NotifyOn...` options.

Use `BindingOperations` to get the live expression:

```csharp
MultiBindingExpression? multi = BindingOperations.GetMultiBindingExpression(NameText, TextBlock.TextProperty);
multi?.UpdateTarget();

PriorityBindingExpression? priority = BindingOperations.GetPriorityBindingExpression(ReportText, TextBlock.TextProperty);
```

`UpdateTarget` reads the sources again. `BindingExpressions` lists the child expressions. `GetBindingExpression` on a priority binding returns the active child.

### Exceptions and edge cases

| Situation | Result |
|---|---|
| No `Converter` and no `StringFormat` on a `MultiBinding` | `InvalidOperationException` |
| A child is not a `Binding` | `NotSupportedException` |
| A child has `UpdateSourceTrigger` `LostFocus` or `Explicit` | `InvalidOperationException` |
| Only a `StringFormat`, and the target is not a `string` | The target shows the fallback |
| `Convert` or `ConvertBack` throws | It is not caught |
| `ConvertBack` returns `null` | Nothing is written. A validation error is added. |
| `ConvertBack` returns `UnsetValue` for a child | Nothing is written. A validation error is added. |
| `ConvertBack` returns the wrong number of values | Only the matching positions are written |
| Sources keep changing during 32 passes | `InvalidOperationException` |

Several of these rows are reported to [`BindingDiagnostics`](debugging-bindings.md#go-deeper).

### Threading

The rules for [a single binding](data-binding.md#threading) apply to each child. `IsAsync=True` reads a child property on a thread pool thread.

### Performance

A multi-binding reads and converts all its values after each change to any of them. A `StringFormat` or converter on value types boxes them.

### Differences from WPF

These apply to portable builds:

- `ValidatesOnNotifyDataErrors` has no effect on a multi-binding or its child bindings.
- In XAML, a converter must come from `{StaticResource Key}`.

### Source

- `src/RPF.PresentationFramework/MultiBindingExpression.cs`
- `src/RPF.PresentationFramework/PriorityBindingExpression.cs`
- `src/RPF.PresentationFramework/MultiBinding.cs` and `PriorityBinding.cs`


## See also

- [Data binding](data-binding.md)
- [Value converters](value-converters.md)
- [Validation](validation.md)
