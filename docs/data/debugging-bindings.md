# Debugging bindings

[Docs](../README.md) > [Data](README.md) > Debugging bindings

**In one line:** find out why a binding shows nothing or an old value.

This page is about a broken [data binding](data-binding.md).

> [!WARNING]
> **Watch out: a broken binding does not stop your app.** The screen is just empty or shows an old value.

> [!IMPORTANT]
> **Limit: no debugger message in portable builds.** A failed `Binding` writes nothing to the debugger output window. Use the expression state or `BindingDiagnostics`.

## Check the common mistakes

| What you see | Likely cause | Fix |
|---|---|---|
| Nothing shows | The `DataContext` is not set | Set `DataContext` |
| Nothing shows | The path is spelled wrong | Match the property name, including capitals |
| Nothing shows | The source is a field | Bind to a property |
| Shows once, never updates | The class does not raise `PropertyChanged` | Implement `INotifyPropertyChanged` |
| List does not grow | The list is a `List<T>` | Use `ObservableCollection<T>` |
| Typing does not reach your data | The text box saves when it loses focus | Set `UpdateSourceTrigger=PropertyChanged` |
| Typing does not reach your data | The mode is `OneWay`, so values only go to the screen | Set `Mode=TwoWay` |
| Row binding finds nothing | Inside a list row, the data context is one item | Use `RelativeSource` to reach the parent |

See [collections](collections.md) and [binding sources](binding-sources.md) for the last cases.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    start{"What do you see?"}:::model
    start -->|"nothing shows"| context{"Is the DataContext set?"}:::neutral
    start -->|"shows once, never updates"| notify(["Implement INotifyPropertyChanged"]):::view
    start -->|"list does not grow"| list(["Use ObservableCollection"]):::view
    start -->|"typing does not reach your data"| mode{"Is the mode OneWay?"}:::neutral
    context -->|"no"| setContext(["Set DataContext"]):::view
    context -->|"yes"| row{"Is the binding in a list row?"}:::neutral
    row -->|"yes, and it needs the parent"| parent(["Use RelativeSource"]):::view
    row -->|"no"| path(["Check the path spelling, and bind to a property"]):::view
    mode -->|"yes"| twoWay(["Set Mode=TwoWay"]):::view
    mode -->|"no"| trigger(["Set UpdateSourceTrigger=PropertyChanged"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Show the value while you work

Add a [`FallbackValue`](data-binding.md#show-something-when-there-is-no-value). You then see that the binding failed.

```xml
<TextBlock Text="{Binding Customer.Name, FallbackValue=BINDING FAILED}" />
```

## Ask the binding what happened

Get the [binding expression](data-binding.md#choose-when-to-save-with-updatesourcetrigger) with `GetBindingExpression`, then read its state.

```csharp
using System.Windows.Data;

var expression = BindingOperations.GetBindingExpression(NameText, TextBlock.TextProperty);
if (expression is null)
{
    System.Diagnostics.Debug.WriteLine("No binding on this property.");
}
else
{
    System.Diagnostics.Debug.WriteLine($"Status: {expression.Status}");
    System.Diagnostics.Debug.WriteLine($"Data item: {expression.DataItem ?? "(none)"}");
    System.Diagnostics.Debug.WriteLine($"Resolved source: {expression.ResolvedSource ?? "(none)"}");
    System.Diagnostics.Debug.WriteLine($"Property: {expression.ResolvedSourcePropertyName}");
}
```

Run this after the window has loaded, for example in a `Loaded` handler. Earlier than that, the binding may not have found its source.

| `Status` | Meaning |
|---|---|
| `Active` | The binding works. |
| `Unattached` | The binding is not connected yet. |
| `Inactive` | The binding is not transferring values. |
| `Detached` | The binding was removed. |
| `AsyncRequestPending` | An `IsAsync` read has not finished. |
| `PathError` | The path does not match the source. |
| `UpdateTargetError` | The target property refused the value. Check the type. |
| `UpdateSourceError` | The value could not be written to your data. |

`HasError` and `ValidationError` tell you about failed checks. See [validation](validation.md).

## Force a copy

These calls help you find out whether the problem is the notification or the path.

```csharp
expression.UpdateTarget(); // Read the source again.
expression.UpdateSource(); // Write the target value to the source.
```

If `UpdateTarget` fixes the screen, your class is not raising `PropertyChanged`.

## Check what is set on a property

`BindingOperations` can tell you what is set on a property.

| Method | Returns |
|---|---|
| `IsDataBound(target, property)` | Whether a binding is set. |
| `GetBinding(target, property)` | The `Binding`, or `null`. |
| `GetBindingBase(target, property)` | Any kind of binding definition. |
| `GetBindingExpressionBase(target, property)` | Any kind of live expression. |

If `IsDataBound` is `false`, something removed the binding.

> [!WARNING]
> **Watch out: setting a property can remove its binding.** Setting it from code can replace a one-way binding. Use `SetCurrentValue` to change the value and keep the binding.

```csharp
NameText.SetCurrentValue(TextBlock.TextProperty, "Temporary");
```

## Go deeper

`BindingDiagnostics` is in the [other framework namespaces reference](../reference/presentation-framework-other-namespaces.md). `BindingExpression` and `BindingOperations` are in the [`System.Windows.Data` reference](../reference/system-windows-data.md).

### How it works

`BindingDiagnostics` raises an event for binding failures.

> [!NOTE]
> **Turn diagnostics on first.** A debugger must be attached, and the environment variable `ENABLE_XAML_DIAGNOSTICS_SOURCE_INFO` is set. Set the variable to any value before the app starts.

This code writes each failure message as it happens.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Diagnostics;

var subscription = BindingDiagnostics.ObserveBindingFailed()
    .Subscribe(static failure => System.Diagnostics.Debug.WriteLine(failure.Message));
```

Start this in your application's startup code and dispose it when the app exits.

RPF keeps up to 2000 failures that happen before the first listener attaches. The first listener gets them all. A path or source failure is reported once, when the status changes.

Each message starts with `System.Windows.Data Error:` and the code, even for a warning. The event also has `EventType`, `Code`, `Binding` and `Parameters`.

| Code | Failure | `EventType` |
|---|---|---|
| 4 | The `ElementName` or `RelativeSource` source is not found | Warning with a `FallbackValue`, else Error |
| 40 | The path does not resolve | Warning with a `FallbackValue`, else Error |
| 6 | Your `Convert` returned `UnsetValue` | Warning with a `FallbackValue`, else Error |
| 7 | The built-in conversion back to the source threw | Error |
| 8 | The source setter threw | Error |
| 5 | A multi-binding result that the target rejects | Warning with a `FallbackValue`, else Error |
| 27 | A multi-value `ConvertBack` returned `null` | Error |
| 28 | A multi-binding has no converter for a target that is not a string | Error |
| 30 | A multi-value `ConvertBack` returned the wrong number of values | Information |
| 32 | A multi-value `ConvertBack` returned `UnsetValue` | Information |

### Exceptions and edge cases

These failures raise no event:

- A source getter that throws, also with `IsAsync`.
- A `ValidationRule` that rejects a value.
- A value that a single binding's target property rejects.
- A built-in conversion that fails on the way to the target.
- Any failure of a [compiled binding](compiled-bindings.md).

Adding a `BindingFailed` handler does nothing when diagnostics are off.

### Extend or replace it

A trace source is a .NET object that sends log messages to listeners. `System.Diagnostics.PresentationTraceSources.DataBindingSource` is a trace source named `System.Windows.Data`. In portable builds, `ObjectDataProvider` and `XmlDataProvider` write their errors to it. Add a listener to see them.

```csharp
using System.Diagnostics;

PresentationTraceSources.DataBindingSource.Listeners.Add(new ConsoleTraceListener());
PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
```

The event IDs are on [data providers](data-providers.md#exceptions-and-edge-cases).

### Differences from WPF

In portable builds:

- A failed `Binding` writes nothing to the trace source or the debugger output. Use `BindingDiagnostics`.
- `PresentationTraceSources.TraceLevel` can be set on a binding, but it adds no extra messages.

### Source

- `src/RPF.PresentationFramework/Diagnostics/BindingDiagnostics.cs`
- `src/RPF.PresentationFramework/Diagnostics/BindingTrace.cs`
- `src/RPF.PresentationFramework/BindingExpression.Trace.cs`


## See also

- [Data binding](data-binding.md)
- [Compiled bindings](compiled-bindings.md), which report wrong paths when you build
- [Troubleshooting](../getting-started/troubleshooting.md)
