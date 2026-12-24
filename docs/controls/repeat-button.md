# RepeatButton

[Docs](../README.md) > [Controls](README.md) > RepeatButton

**In one line:** a `RepeatButton` raises `Click` again and again while the user holds it down.

Use it to step a number up or down. `RepeatButton` is in the `System.Windows.Controls.Primitives` namespace. In XAML, the normal WPF namespace already includes it.

## Show a repeat button

```xml
<StackPanel Orientation="Horizontal">
    <RepeatButton x:Name="LessButton" Content="-" Click="OnLess" />
    <TextBlock x:Name="CountText" Text="0" Margin="8,0" />
    <RepeatButton x:Name="MoreButton" Content="+" Click="OnMore" />
</StackPanel>
```

```csharp
private int _count;

private void OnLess(object sender, RoutedEventArgs e) => Show(--_count);

private void OnMore(object sender, RoutedEventArgs e) => Show(++_count);

private void Show(int count) => CountText.Text = count.ToString();
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    press(["1. The user presses and holds"]):::neutral
    first["2. Click is raised"]:::view
    delay["3. Wait for Delay"]:::neutral
    held{"Still held down?"}:::neutral
    again["4. Click is raised again"]:::view
    interval["5. Wait for Interval"]:::neutral
    stop(["The clicks stop"]):::neutral
    press --> first --> delay --> held
    held -->|"Yes"| again
    again --> interval
    interval --> held
    held -->|"No"| stop
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Set the speed

`Delay` is the wait before the first repeat. `Interval` is the wait between later repeats. Both are in milliseconds.

```xml
<RepeatButton Content="+" Delay="500" Interval="100" />
```

If you do not set them, they follow the keyboard repeat settings of the computer. Holding the space bar on the button also repeats.

## Properties and events you use most

| Member | What it does |
| --- | --- |
| `Delay` | Milliseconds before the first repeat. Zero or more. |
| `Interval` | Milliseconds between repeats. More than zero. |
| `Click` | Raised for the first press and for each repeat. |
| `ClickMode` | `Press` by default, so the first click happens at once. |
| `Command` | The [command](../fundamentals/commands.md) to run on each click. |

## Observe clicks reactively

This example counts each repeat. Put it in the window constructor, and remove `Click="OnMore"` from the XAML.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

IDisposable clicks = MoreButton.ObserveClick()
    .Subscribe(_ => Show(++_count));
Closed += (_, _) => clicks.Dispose();
```

`ObserveDelay()` and `ObserveInterval()` watch the two timing properties.

## Go deeper

See the [`RepeatButton` reference row](../reference/system-windows-controls-primitives.md).

### How it works

When `IsPressed` becomes `true`, the button starts one `DispatcherTimer` and waits `Delay`. The first tick switches the timer to `Interval`. Every tick calls `OnClick`.

The timer stops when `IsPressed` becomes `false`. That happens on release, when the pointer leaves, on Escape, or when focus is lost. A pointer that comes back starts with `Delay` again.

A disabled or hidden button, or one with a disabled or hidden parent, stops too. Changing `Delay` or `Interval` while pressed applies to the current wait.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `Delay` | `int` | From the keyboard delay: 250 to 1000 ms. |
| `Interval` | `int` | From the keyboard speed: about 33 to 400 ms. |
| `ClickMode` | `ClickMode` | `Press` |

RPF reads the keyboard settings once, when the class first loads. With no setting from the system, the defaults are 500 and 33.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` | `Delay` below 0, or `Interval` of 0 or less. |

Enter clicks once and does not repeat. Holding Space repeats.

`ClickMode.Release` moves the first click to the release. The timer still repeats while the button is pressed.

### Performance

The button keeps one timer for its whole life. It does not add a new subscription on each press.

### Extend or replace it

Override `OnClick` to run code for every click and repeat. UI Automation offers the invoke pattern.

### Source

- `src/RPF.PresentationFramework/RepeatButton.cs`
- `src/RPF.PresentationFramework/ButtonBase.cs`

## See also

- [Button](button.md)
- [Slider](slider.md) lets the user pick a number by dragging.
