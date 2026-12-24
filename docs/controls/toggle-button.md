# ToggleButton

[Docs](../README.md) > [Controls](README.md) > ToggleButton

**In one line:** A `ToggleButton` is a button that stays pressed until the user presses it again.

It stores the on or off state in `IsChecked`. [CheckBox](check-box.md) and [RadioButton](radio-button.md) are special kinds of `ToggleButton`.

`ToggleButton` is in the `System.Windows.Controls.Primitives` namespace.

## Show a toggle button

> [!IMPORTANT]
> **Limit: create `ToggleButton` in C#.** The portable XAML compiler does not accept `ToggleButton` yet.

Create the button in C# and add it to a panel from your XAML.

```xml
<StackPanel x:Name="Toolbar" Orientation="Horizontal" />
```

```csharp
using System.Windows.Controls.Primitives;

var bold = new ToggleButton { Content = "Bold" };
Toolbar.Children.Add(bold);
```

Read the state with `bold.IsChecked`.

![A Bold toggle button drawn twice. Unchecked, IsChecked is false. Checked, it stays pressed and IsChecked is true.](../images/controls/toggle-button-states.jpg)

> [!NOTE]
> `IsChecked` is a `bool?`, so it can be `true`, `false` or `null`. **Compare it with `== true`** to get a plain `bool`.

## Run code when the state changes

The button raises `Checked` when it turns on and `Unchecked` when it turns off.

```csharp
bold.Checked += (_, _) => StatusText.Text = "Bold on";
bold.Unchecked += (_, _) => StatusText.Text = "Bold off";
```

This assumes a `TextBlock` named `StatusText`. These are [routed events](../fundamentals/routed-events.md).

## Allow a third state

Set `IsThreeState` to add a "partly on" state, where `IsChecked` is `null`. Each press moves from off, to on, to partly on, then back to off. The button raises `Indeterminate` for the third state.

```csharp
var selectAll = new ToggleButton { Content = "Select all", IsThreeState = true };
```

## Bind the state

`IsChecked` binds two ways by default, so a press updates your object.

```csharp
using System.Windows.Data;

var grid = new ToggleButton { Content = "Show grid" };
grid.SetBinding(ToggleButton.IsCheckedProperty, new Binding("ShowGrid"));
```

See [data binding](../data/data-binding.md).

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `IsChecked` | The state: `true`, `false` or `null`. |
| `IsThreeState` | Lets the user choose the `null` state. |
| `Checked`, `Unchecked`, `Indeterminate` | Raised when the state changes. |
| `Content` | What the button shows. |
| `Click`, `Command` | The same as on a [Button](button.md). |

## Observe the state reactively

This example makes the editor bold while the button is pressed.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

IDisposable state = bold.ObserveIsChecked()
    .Subscribe(isChecked => Editor.FontWeight = isChecked == true ? FontWeights.Bold : FontWeights.Normal);
Closed += (_, _) => state.Dispose();
```

This assumes a `TextBox` named `Editor`. `ObserveChecked()`, `ObserveUnchecked()` and `ObserveIndeterminate()` watch the events. `ObserveIsThreeState()` watches that property. See [observe properties](../reactive/observe-properties.md).

## Go deeper

See the [reference row](../reference/system-windows-controls-primitives.md) for `ToggleButton`.

### How it works

`ToggleButton` derives from `ButtonBase`. It listens to its own `Click` event and calls `OnToggle`. A click from a child element does not toggle it.

One press runs in this order:

1. `OnToggle` changes `IsChecked` with `SetCurrentValue`, so a binding stays.
2. `Checked`, `Unchecked` or `Indeterminate` is raised.
3. Your `Click` handlers run.
4. The button runs its `Command`.

So a `Click` handler already sees the new value.

| Before | After, two states | After, three states |
| --- | --- | --- |
| `false` | `true` | `true` |
| `true` | `false` | `null` |
| `null` | `false` | `false` |

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `false` | The state. Binds two ways by default. |
| `IsThreeState` | `bool` | `false` | Adds `null` to the cycle. |
| `ClickMode` | `ClickMode` | `Release` | When a press counts. |

`OnToggle`, `OnChecked`, `OnUnchecked` and `OnIndeterminate` are virtual.

### Keyboard and accessibility

Space presses the button and releases it on key up. Enter presses it at once. Escape cancels a held press.

The automation peer offers the `Toggle` pattern. Its `Toggle()` calls `OnToggle`, so it raises no `Click` and runs no command.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `IsChecked` set from code | Raises the state event, not `Click`. |
| `IsThreeState` set to `false` while `IsChecked` is `null` | The value stays `null`. |
| `Toggle()` through automation when disabled | `ElementNotEnabledException`. |

### Extend or replace it

A template can use the common states `Normal`, `MouseOver`, `Pressed` and `Disabled`. It can also use `Focused`, `Unfocused` and the validation states. Use a trigger on `IsChecked` to show the checked look.

### Differences from WPF

- RPF does not move to the `Checked`, `Unchecked` or `Indeterminate` visual states. A template with those states does not react.
- Raising `ButtonBase.ClickEvent` yourself toggles the button. In WPF it does not.

### Source

- `src/RPF.PresentationFramework/ToggleButton.cs`
- `src/RPF.PresentationFramework/ButtonBase.cs`

## See also

- [CheckBox](check-box.md)
- [RadioButton](radio-button.md)
- [ToolBar](tool-bar.md)
