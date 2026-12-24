# CheckBox

[Docs](../README.md) > [Controls](README.md) > CheckBox

**In one line:** a `CheckBox` lets the user turn one choice on or off with a tick.

## Show a check box

```xml
<CheckBox x:Name="UpdatesBox" Content="Send me updates" />
```

```csharp
bool wantsUpdates = UpdatesBox.IsChecked == true;
```

> [!NOTE]
> `IsChecked` is a **`bool?`**, not a `bool`. It is `true` for ticked, `false` for empty and `null` for the mixed state.

## Act when the tick changes

The `Checked` and `Unchecked` events tell you when the tick changes.

```xml
<StackPanel>
    <CheckBox Content="Dark mode" Checked="OnDarkOn" Unchecked="OnDarkOff" />
    <Border x:Name="Preview" Height="40" Background="White" />
</StackPanel>
```

```csharp
private void OnDarkOn(object sender, RoutedEventArgs e) => Preview.Background = Brushes.Black;

private void OnDarkOff(object sender, RoutedEventArgs e) => Preview.Background = Brushes.White;
```

`Brushes` is in the `System.Windows.Media` namespace.

## Bind the tick to your data

`IsChecked` binds two ways by default.

```xml
<CheckBox Content="Remember me" IsChecked="{Binding RememberMe}" />
```

See [data binding](../data/data-binding.md).

## Show that only some items are ticked

A "select all" box often needs a third state. Set `IsChecked` to `null` to show it.

```xml
<StackPanel>
    <CheckBox x:Name="AllBox" Content="All toppings" />
    <CheckBox x:Name="CheeseBox" Content="Cheese" Margin="20,0,0,0" Click="OnTopping" />
    <CheckBox x:Name="OliveBox" Content="Olives" Margin="20,0,0,0" Click="OnTopping" />
</StackPanel>
```

```csharp
private void OnTopping(object sender, RoutedEventArgs e)
{
    bool cheese = CheeseBox.IsChecked == true;
    bool olives = OliveBox.IsChecked == true;
    AllBox.IsChecked = cheese == olives ? cheese : null;
}
```

To let the user reach the third state by pressing, set `AllBox.IsThreeState = true;` in the constructor.

> [!IMPORTANT]
> **Limit: set `IsThreeState` in C#.** The portable XAML compiler does not accept it yet.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    state "Unchecked (false)" as Off
    state "Checked (true)" as On
    state "Indeterminate (null)" as Mixed
    [*] --> Off
    Off --> On : Press
    On --> Off : Press, IsThreeState is false
    On --> Mixed : Press, IsThreeState is true
    Mixed --> Off : Press
    Off --> Mixed : Code sets null
```

## Properties and events you use most

| Member | What it does |
| --- | --- |
| `Content` | The label beside the box. |
| `IsChecked` | The state: `true`, `false` or `null`. |
| `IsThreeState` | Lets the user choose the mixed state. |
| `Checked`, `Unchecked`, `Indeterminate` | Raised when the state changes. |
| `Click` | Raised when the user presses the box. |

## Observe the tick reactively

This example enables a text box only while the box is ticked.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

IDisposable state = UpdatesBox.ObserveIsChecked()
    .Subscribe(isChecked => EmailBox.IsEnabled = isChecked == true);
Closed += (_, _) => state.Dispose();
```

This assumes a `TextBox` named `EmailBox`. `ObserveChecked()` and `ObserveUnchecked()` watch the events.

## Go deeper

`CheckBox` derives from `ToggleButton`, which derives from `ButtonBase`. It adds no properties of its own. See the [`CheckBox`](../reference/system-windows-controls.md#buttons-labels-and-simple-containers) and [`ToggleButton`](../reference/system-windows-controls-primitives.md#buttons) reference rows.

### How it works

`ToggleButton` subscribes to its own `Click` event in its constructor. So the state changes before your `Click` handlers run.

One press runs these steps in order.

1. `OnToggle` writes the next value with `SetCurrentValue`, so a binding stays in place.
2. `Checked`, `Unchecked` or `Indeterminate` is raised.
3. Your `Click` handlers run.
4. The command runs.

| Current value | Next value |
| --- | --- |
| `false` | `true` |
| `true` | `null` if `IsThreeState`, else `false` |
| `null` | `false` |

Code can set `null` even when `IsThreeState` is `false`. The state events fire for code and bindings too, not only for presses.

#### Keyboard and access keys

| Key | Effect |
| --- | --- |
| Space | Toggles on release. |
| Enter | Toggles. |
| Alt and the access key | Focuses the box, then toggles it. |

#### Automation

`CheckBoxAutomationPeer` offers the Toggle pattern. Toggle changes the state, but does not raise `Click` or run the command.

### Every option

| Member | Type | Default | Notes |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `false` | Binds two ways by default. |
| `IsThreeState` | `bool` | `false` | Affects user presses only. |
| `ClickMode` | `ClickMode` | `Release` | See [Button](button.md). |
| `Command`, `CommandParameter` | | `null` | The command runs after the state changes. |

### Extend or replace it

Override `OnToggle` to change the order of states. Override `OnChecked`, `OnUnchecked` or `OnIndeterminate` to act before or after the event.

#### Template and visual states

The Aero2 template has two columns: the box, then a `ContentPresenter`. It has no required template parts. Triggers change the marks for `IsChecked`, and the colors for mouse over, pressed and disabled.

The common, focus and validation visual states are the same as on a [Button](button.md).

> [!IMPORTANT]
> **Limit: no check visual states.** RPF does not move to `Checked`, `Unchecked` or `Indeterminate` visual states. Use a trigger on `IsChecked` in a custom template.

### Differences from WPF

- Enter toggles the box.
- The plus and minus keys do not check or clear it.
- The check visual states are not used.

### Source

- `src/RPF.PresentationFramework/ToggleButton.cs`
- `src/RPF.PresentationFramework/CheckBox.cs`
- `src/RPF.PresentationFramework/CheckBox.AccessKey.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/CheckBoxStyles.cs`

## See also

- [RadioButton](radio-button.md), for one choice out of several.
- [ToggleButton](toggle-button.md), which `CheckBox` is built on.
