# Validation

[Docs](../README.md) > [Data](README.md) > Validation

**In one line:** check what the user types and mark the field that is wrong.

Validation is checking what the user entered before your app trusts it. [Data binding](data-binding.md) can run the check for you.

## Choose a way to check

| Way | Where the check lives | Good for |
|---|---|---|
| `INotifyDataErrorInfo` | Your view model | Most apps. Many errors per property, and checks that finish later. |
| `IDataErrorInfo` | Your view model | Simple checks with one message per property. |
| `ValidationRule` | A separate class | Checking the typed value before it reaches your data. |
| Exceptions | Your property setter | Code that already throws for bad values. |

> [!WARNING]
> **Watch out: a bad value can still reach your data.** The two error interfaces check after the value is saved. A value that fails a `ValidationRule` or cannot be converted leaves your data unchanged.

> [!WARNING]
> **Watch out: setter exceptions are hidden by default.** A setter exception shows as an error only with `ValidatesOnExceptions=True`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TD
    Typed(["Typed text"]):::view
    Rule(["ValidationRule"]):::vm
    Convert(["Convert to the source type"]):::model
    Setter(["Property setter"]):::vm
    After(["IDataErrorInfo and<br/>INotifyDataErrorInfo checks"]):::vm
    Error(["Field shows an error"]):::warn
    Typed --> Rule
    Rule -->|"passes"| Convert
    Convert -->|"works"| Setter
    Setter -->|"value saved"| After
    Rule -->|"fails"| Error
    Convert -->|"fails"| Error
    Setter -->|"throws"| Error
    After -->|"reports an error"| Error
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
```

Use `INotifyDataErrorInfo` in new code. It is the current WPF practice. `IDataErrorInfo` is the older interface, and RPF supports it because WPF has it.

Throwing from a setter to report bad input is also an older style. A `ValidationRule` still suits checks on the typed text, such as "is this a number?".

## Check in your view model

Implement `INotifyDataErrorInfo`. Raise `ErrorsChanged` when the errors for a property change.

```csharp
using System.Collections;
using System.ComponentModel;

public sealed class SignUpViewModel : INotifyDataErrorInfo
{
    private string _userName = string.Empty;
    private string? _userNameError = "Enter a user name.";

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public bool HasErrors => _userNameError is not null;

    public string UserName
    {
        get => _userName;
        set
        {
            _userName = value;
            _userNameError = value.Length < 3 ? "Use at least 3 letters." : null;
            ErrorsChanged?.Invoke(this, new(nameof(UserName)));
        }
    }

    public IEnumerable GetErrors(string? propertyName) =>
        propertyName == nameof(UserName) && _userNameError is not null
            ? [_userNameError]
            : Array.Empty<string>();
}
```

```xml
<TextBox x:Name="UserNameBox"
         Text="{Binding UserName, UpdateSourceTrigger=PropertyChanged}" />
```

The binding reads these errors by itself. A field with an error gets a red border.

## Show the message

`Validation.HasError` is `true` while an element has an error. It is an [attached property](../fundamentals/attached-properties.md). `Validation.GetErrors` returns the errors.

This style shows the first message as a tooltip.

> [!IMPORTANT]
> **Limit: no `{Binding}` in a setter's `Value` attribute.** In portable builds, use `Setter.Value` with a `Binding` element, as shown here.

```xml
<Style TargetType="TextBox">
  <Style.Triggers>
    <Trigger Property="Validation.HasError" Value="True">
      <Setter Property="ToolTip">
        <Setter.Value>
          <Binding Path="(Validation.Errors)[0].ErrorContent"
                   RelativeSource="{RelativeSource Self}" />
        </Setter.Value>
      </Setter>
    </Trigger>
  </Style.Triggers>
</Style>
```

## Design the error mark

`Validation.ErrorTemplate` is a control template that RPF draws on top of a field with an error. `AdornedElementPlaceholder` marks where the field sits.

Declare the template first, then a style that uses it. Keep both in the same `Resources` section.

> [!IMPORTANT]
> **Limit: set the template through a style.** In portable builds, you cannot write `Validation.ErrorTemplate="{StaticResource ...}"` on an element. Use a style setter, or set it in C#.

```xml
<Window.Resources>
  <ControlTemplate x:Key="ErrorMark">
    <StackPanel Orientation="Horizontal">
      <Border BorderBrush="Red" BorderThickness="2">
        <AdornedElementPlaceholder />
      </Border>
      <TextBlock Text="!" Foreground="Red" Margin="4,0,0,0" />
    </StackPanel>
  </ControlTemplate>

  <Style x:Key="MarkedField" TargetType="TextBox">
    <Setter Property="Validation.ErrorTemplate" Value="{StaticResource ErrorMark}" />
  </Style>
</Window.Resources>

<TextBox Style="{StaticResource MarkedField}"
         Text="{Binding UserName, UpdateSourceTrigger=PropertyChanged}" />
```

## Check with a ValidationRule

A validation rule is a class that checks one value. It runs on the typed text before the source changes. If it fails, the source keeps its old value.

```csharp
using System.Globalization;
using System.Windows.Controls;

public sealed class AgeRule : ValidationRule
{
    public override ValidationResult Validate(object value, CultureInfo cultureInfo) =>
        int.TryParse(value as string, NumberStyles.Integer, cultureInfo, out var age) && age is >= 0 and <= 130
            ? ValidationResult.ValidResult
            : new(false, "Enter an age from 0 to 130.");
}
```

```xml
<TextBox>
  <TextBox.Text>
    <Binding Path="Age" UpdateSourceTrigger="PropertyChanged">
      <Binding.ValidationRules>
        <local:AgeRule />
      </Binding.ValidationRules>
    </Binding>
  </TextBox.Text>
</TextBox>
```

`local` is a prefix you map to your namespace with `xmlns:local="clr-namespace:MyApp"`.

## Turn on other checks

Turn these on in the binding.

| Option | What it does |
|---|---|
| `ValidatesOnExceptions=True` | An exception from the setter or the built-in type conversion becomes an error. |
| `ValidatesOnDataErrors=True` | Reads `IDataErrorInfo` after the source changes. |
| `ValidatesOnNotifyDataErrors` | Reads `INotifyDataErrorInfo`. It is on by default. |
| `NotifyOnValidationError=True` | Raises the `Validation.Error` event when an error is added or removed. |

## Observe it reactively

This example enables a button only while the field is valid.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = Validation.ObserveHasError(UserNameBox)
    .Subscribe(hasError => SaveButton.IsEnabled = !hasError);

Closed += (_, _) => subscription.Dispose();
```

`Validation.ObserveErrors(element)` gives the error list. `Validation.ObserveError(element)` follows the `Validation.Error` event.

## Go deeper

See `Validation`, `ValidationRule` and the other types in the [`System.Windows.Controls` reference](../reference/system-windows-controls.md). `BindingGroup` is in the [`System.Windows.Data` reference](../reference/system-windows-data.md).

### How it works

A write from the target to the source runs these steps. It stops at the first failure.

| Order | Step | What a `ValidationRule` at this step receives |
|---|---|---|
| 1 | Rules with `RawProposedValue` | The target value, such as the typed text |
| 2 | Your `Converter`, then the built-in type conversion | No rules run |
| 3 | Rules with `ConvertedProposedValue` | The converted value |
| 4 | Write the source property | No rules run |
| 5 | A `TwoWay` binding reads the source back | No rules run |
| 6 | Rules with `UpdatedValue` | The `BindingExpression` |
| 7 | `IDataErrorInfo`, with `ValidatesOnDataErrors` | No rules run |
| 8 | Rules with `CommittedValue` | The `BindingExpression` |

A rule runs at `RawProposedValue` unless it sets `ValidationStep`.

> [!WARNING]
> **Watch out: late rules do not receive the value.** At `UpdatedValue` and `CommittedValue`, `Validate` gets the `BindingExpression`. Read the value from its `ResolvedSource`.

A rule also runs when the source updates the target if `ValidatesOnTargetUpdated` is `true`. `IDataErrorInfo` is read on target updates too.

`INotifyDataErrorInfo` works apart from these steps. RPF reads errors from the object that owns the property. It also reads them from the property value, if that value implements the interface. A binding can therefore hold several errors.

`Validation.Errors` lists the errors on the element. The error template is drawn in the nearest adorner layer. If there is none yet, RPF tries again after layout, and again when the element becomes visible.

### Every option

| Member | Type and default | Effect |
|---|---|---|
| `ValidationRule.ValidatesOnTargetUpdated` | `bool`, `false` | Runs the rule on source changes. |
| `Binding.UpdateSourceExceptionFilter` | callback, `null` | Gets setter exceptions. Return a `ValidationError`, other error content, or `null` to ignore. |
| `Validation.ErrorTemplate` | `ControlTemplate`, a 1-unit red border | The mark drawn over the field. |
| `Validation.ValidationAdornerSite` | `DependencyObject`, `null` | Draws the mark on another element. |
| `Validation.MarkInvalid`, `ClearInvalid` | methods | Set or remove an error from your code. |
| `BindingExpression.ValidateWithoutUpdate()` | method | Runs steps 1 to 3 without writing. |

### Exceptions and edge cases

| Situation | Result |
|---|---|
| A rule returns `null` | `InvalidOperationException` |
| A rule throws | It is not caught |
| Your converter's `ConvertBack` throws | It is not caught, even with `ValidatesOnExceptions=True` |
| The text cannot be converted | An error is added without any option. The source keeps its value. |
| The setter throws, with no exception option | The binding status is `UpdateSourceError`. No error mark appears. |
| The `IDataErrorInfo` indexer throws | The exception is ignored |

A setter exception, and a failed built-in conversion, can reach [`BindingDiagnostics`](debugging-bindings.md#go-deeper). A rule that fails writes nothing there.

### Threading

Rules run on the UI thread. `ErrorsChanged` may be raised on any thread. RPF queues one refresh on the dispatcher for the changes that arrive before it runs.

### Extend or replace it

A `BindingGroup` is a set of bindings that you check and save as one. Use it when one rule compares two fields, such as a start day and an end day.

Binding groups are rarely used in new code. RPF supports them because WPF has them. You can usually compare the two fields in your view model instead. Report the error through `INotifyDataErrorInfo`, as in [check in your view model](#check-in-your-view-model):

```csharp
// Call this from the StartDay and EndDay setters. Then raise ErrorsChanged for EndDay.
_endDayError = EndDay < StartDay ? "The end day must not be before the start day." : null;
```

```xml
<StackPanel x:Name="Form">
  <StackPanel.BindingGroup>
    <BindingGroup Name="Booking">
      <BindingGroup.ValidationRules>
        <local:DateOrderRule />
      </BindingGroup.ValidationRules>
    </BindingGroup>
  </StackPanel.BindingGroup>
  <TextBox Text="{Binding StartDay, BindingGroupName=Booking}" />
  <TextBox Text="{Binding EndDay, BindingGroupName=Booking}" />
  <Button Content="Save" Click="OnSave" />
</StackPanel>
```

The group rule reads the typed values before they are saved.

```csharp
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

public sealed class DateOrderRule : ValidationRule
{
    public override ValidationResult Validate(object value, CultureInfo cultureInfo)
    {
        var group = (BindingGroup)value;
        var booking = group.Items[0];
        return group.TryGetValue(booking, "StartDay", out var start)
            && group.TryGetValue(booking, "EndDay", out var end)
            && int.TryParse(start as string, NumberStyles.Integer, cultureInfo, out var first)
            && int.TryParse(end as string, NumberStyles.Integer, cultureInfo, out var last)
            && first > last
                ? new(false, "The end day must not be before the start day.")
                : ValidationResult.ValidResult;
    }
}
```

```csharp
private void OnSave(object sender, RoutedEventArgs args) => Form.BindingGroup.CommitEdit();
```

| Method | What it does |
|---|---|
| `ValidateWithoutUpdate()` | Checks the values and saves nothing. |
| `UpdateSources()` | Checks, then writes the values to the source. |
| `BeginEdit()` | Starts an edit that you can cancel, if the source implements `IEditableObject`. |
| `CancelEdit()` | Restores the old values. |
| `CommitEdit()` | Checks, saves and ends the edit. Returns `false` if a check fails. |

In a group, a setter exception always becomes a validation error.

### Differences from WPF

These apply to portable builds:

- An exception from your converter's `ConvertBack` is not turned into a validation error.
- `ValidatesOnNotifyDataErrors` has no effect on a [multi-binding](multi-and-priority-bindings.md) or on its child bindings.

### Source

- `src/RPF.PresentationFramework/BindingExpression.Transfers.cs` and `BindingExpression.Validation.cs`
- `src/RPF.PresentationFramework/Controls/Validation.cs`
- `src/RPF.PresentationFramework/BindingGroup.cs`


## See also

- [Data binding](data-binding.md)
- [Value converters](value-converters.md)
- [Multi and priority bindings](multi-and-priority-bindings.md)
- [Data grid](../controls/data-grid.md)
