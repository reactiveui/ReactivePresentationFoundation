# RadioButton

[Docs](../README.md) > [Controls](README.md) > RadioButton

**In one line:** a `RadioButton` is one choice in a group where only one can be on.

Selecting one clears the others in the group.

## Show a group of choices

Radio buttons form one group when they share a parent and have no group name.

```xml
<StackPanel>
    <RadioButton x:Name="SmallChoice" Content="Small" />
    <RadioButton x:Name="MediumChoice" Content="Medium" IsChecked="True" />
    <RadioButton x:Name="LargeChoice" Content="Large" />
</StackPanel>
```

```csharp
string size = SmallChoice.IsChecked == true ? "Small"
    : MediumChoice.IsChecked == true ? "Medium"
    : "Large";
```

Pressing a selected radio button again leaves it selected.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    actor User
    participant Large
    participant Medium as Medium (on)
    participant Code as Your handlers
    User->>Large: Press
    Large->>Large: IsChecked becomes true
    Large->>Medium: IsChecked becomes false
    Medium->>Code: Unchecked
    Large->>Code: Checked
```

## Make two groups in one place

Give each group its own `GroupName`.

> [!WARNING]
> **Watch out: named groups reach across panels.** A named group covers the whole window, even across different panels.

```xml
<StackPanel>
    <RadioButton GroupName="Size" Content="Small" />
    <RadioButton GroupName="Size" Content="Large" />
    <RadioButton GroupName="Color" Content="Red" />
    <RadioButton GroupName="Color" Content="Blue" />
</StackPanel>
```

## Handle any choice in one place

`Checked` is a routed event. So a panel can handle it for every button inside.

```xml
<StackPanel x:Name="Sizes">
    <RadioButton Content="Small" />
    <RadioButton Content="Large" />
</StackPanel>
```

```csharp
using System.Windows.Controls.Primitives;

public MainWindow()
{
    InitializeComponent();
    Sizes.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnSizeChosen));
}

private void OnSizeChosen(object sender, RoutedEventArgs e)
{
    var choice = (RadioButton)e.OriginalSource;
    StatusText.Text = $"{choice.Content} chosen";
}
```

This assumes a `TextBlock` named `StatusText`. See [routed events](../fundamentals/routed-events.md).

## Properties and events you use most

| Member | What it does |
| --- | --- |
| `IsChecked` | `true` when this choice is on. Binds two ways by default. |
| `GroupName` | Names the group. Empty means the buttons that share a parent. |
| `Content` | The label. |
| `Checked`, `Unchecked` | Raised when this button turns on or off. |

## Observe the choice reactively

This example reacts when the large size is chosen.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IDisposable chosen = LargeChoice.ObserveChecked()
    .Subscribe(_ => StatusText.Text = "Large chosen");
Closed += (_, _) => chosen.Dispose();
```

`ObserveIsChecked()` watches the state. `ObserveGroupName()` watches the group name.

## Go deeper

See the [`RadioButton` reference row](../reference/system-windows-controls.md).

### How it works

A click calls `OnToggle`, which only sets `IsChecked` to `true`. RPF then does this, in order:

1. Unchecks the other buttons in the group. Each one raises `Unchecked`.
2. Raises `Checked` on the clicked button.
3. Runs your `Click` handlers, then the `Command`.

The group is also checked again when a checked button joins a tree, or its `GroupName` changes.

| `GroupName` | Who is in the group |
| --- | --- |
| Empty | Buttons with no name that have the same visual parent. |
| Set | All buttons with that name, anywhere in the same window. |

Names are compared exactly, including case. A popup has its own window, so a named group does not reach into it.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `IsChecked` | `bool?` | `false` |
| `IsThreeState` | `bool` | `false` |
| `GroupName` | `string` | `""` |
| `ClickMode` | `ClickMode` | `Release` |

`IsThreeState` does not change what a click does. You can set `IsChecked` to `null` in code, which raises `Indeterminate`.

### Exceptions and edge cases

- A button with no parent does not uncheck anyone until it joins a tree.
- Setting `GroupName` to `null` gives the empty name.
- Two buttons set to `true` before they share a tree are reconciled when the second one joins.

### Extend or replace it

Override `OnToggle`, `OnChecked` or `OnUnchecked`. The default theme shows states with triggers, not visual states.

The access key moves focus to the button and then checks it. UI Automation offers the selection item pattern. `RemoveFromSelection` on a checked button throws `InvalidOperationException`.

### Differences from WPF

- RPF groups unnamed buttons by their visual parent. WPF uses the logical parent. Buttons wrapped in separate panels or borders do not group.
- Enter checks a focused radio button. In WPF, Space does and Enter does not.

Arrow keys move focus. They do not check the button.

### Source

- `src/RPF.PresentationFramework/RadioButton.cs`
- `src/RPF.PresentationFramework/ToggleButton.cs`
- `src/RPF.PresentationFramework/ButtonBase.cs`

## See also

- [CheckBox](check-box.md), for choices that are each on or off.
- [ToggleButton](toggle-button.md), which `RadioButton` is built on.
