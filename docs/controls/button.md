# Button

[Docs](../README.md) > [Controls](README.md) > Button

**In one line:** a `Button` runs an action when the user presses it with a mouse, finger or key.

It raises `Click` for each press.

## Show a button

This button goes inside your window:

```xml
<Button x:Name="SaveButton" Content="Save" Click="OnSave" />
```

The handler goes in the code-behind:

```csharp
private void OnSave(object sender, RoutedEventArgs e) => StatusText.Text = "Saved";
```

This assumes a `TextBlock` named `StatusText`.

A `Button` is a [content control](content-control.md), so `Content` can be text or an element.

## Run a command instead of a handler

A `Click` handler suits code that only changes what is on screen.

> [!TIP]
> For application actions, such as save or delete, use a **command on a view model**. This is the best practice in WPF.

Set `Command` to connect a button to a command. The button disables itself while the command cannot run.

```xml
<Button Content="Delete" Command="{Binding DeleteCommand}" CommandParameter="{Binding SelectedItem}" />
```

[Commands](../fundamentals/commands.md) shows how to write one. See also [view models](../reactive/view-models.md) and [data binding](../data/data-binding.md).

## Answer Enter and Escape

In a dialog, set `IsDefault` on the button that Enter presses. Set `IsCancel` on the button that Escape presses.

> [!IMPORTANT]
> **Limit: set `IsDefault` and `IsCancel` in C#.** The portable XAML compiler does not accept them yet.

```xml
<StackPanel Orientation="Horizontal">
    <Button x:Name="OkButton" Content="OK" Click="OnOk" />
    <Button x:Name="CancelButton" Content="Cancel" />
</StackPanel>
```

```csharp
public MainWindow()
{
    InitializeComponent();
    OkButton.IsDefault = true;
    CancelButton.IsCancel = true;
}

private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;
```

A cancel button with no command closes the dialog window that holds it.

## Add a keyboard shortcut letter

Put an underscore before a letter. Alt and that letter then press the button.

```xml
<Button Content="_Open" />
```

See [access text](access-text.md).

## Properties and events you use most

| Member | What it does |
| --- | --- |
| `Content` | What the button shows. |
| `Click` | Raised when the user presses the button. |
| `Command`, `CommandParameter` | The command to run and the value to pass it. |
| `IsEnabled` | `false` grays the button out. |
| `IsDefault`, `IsCancel` | Connect Enter or Escape to the button. |
| `IsPressed` | `true` while the user holds the button down. |
| `ClickMode` | When `Click` happens: `Release` (default), `Press` or `Hover`. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Mode(["ClickMode"]):::neutral
    Mode -- "Release" --> PressRelease(["Mouse button down on the button"]):::view
    Mode -- "Press" --> PressNow(["Mouse button down on the button"]):::view
    Mode -- "Hover" --> Enter(["Pointer moves onto the button"]):::view
    PressRelease --> Up(["Mouse button up"]):::view
    Up -- "over the button" --> Click(["Click is raised"]):::vm
    Up -- "outside the button" --> None(["No Click"]):::warn
    PressNow --> Click
    Enter --> Click
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

`Click` is a [routed event](../fundamentals/routed-events.md), so a parent panel can handle it too.

## Observe clicks reactively

This example shows "Saved" for each click.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        IDisposable clicks = SaveButton.ObserveClick()
            .Subscribe(_ => StatusText.Text = "Saved");
        Closed += (_, _) => clicks.Dispose();
    }
}
```

`ObserveIsPressed()` watches the pressed state. See [observe events](../reactive/observe-events.md).

## Go deeper

`Button` derives from `ButtonBase`, which derives from [`ContentControl`](content-control.md). See the [`Button`](../reference/system-windows-controls.md#buttons-labels-and-simple-containers) and [`ButtonBase`](../reference/system-windows-controls-primitives.md#buttons) reference rows.

### How it works

One click runs these steps in this order. `ButtonBase.OnClick` raises `Click`, so your handlers run before the command.

1. The button raises the `Click` routed event. It bubbles.
2. It tells UI Automation that it was invoked.
3. It runs `Command`, after it asks `CanExecute` once more.
4. A `Button` with `IsCancel` set and no command then closes the dialog.

The button watches `CanExecuteChanged` with a weak subscription, so a long-lived command does not keep the button alive. When the command cannot run, `IsEnabledCore` returns `false`. Your own `IsEnabled` value stays as you set it.

| Input, with `ClickMode.Release` | What happens |
| --- | --- |
| Left button down | `IsPressed` becomes `true`. |
| Pointer drags off the button | `IsPressed` becomes `false`. It returns when the pointer comes back. |
| Left button up inside | `IsPressed` becomes `false`, then `Click`. |
| Space down, then up | `IsPressed` on down, `Click` on up. |
| Enter down | `Click` at once. A held key does not repeat it. |
| Escape while pressed | The press is canceled. No `Click`. |

With `Press`, the click happens on the way down. With `Hover`, the pointer entering clicks, and the keyboard does nothing. A press is also canceled when the button loses focus, is disabled, is hidden or is unloaded.

#### Automation

`ButtonAutomationPeer` reports the control type `Button` and offers the Invoke pattern. Invoke does the same work as a click.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `ClickMode` | `ClickMode` | `Release` | When `Click` happens. |
| `CommandTarget` | `IInputElement?` | `null` | Where a `RoutedCommand` starts. Other commands ignore it. |
| `IsDefaulted` | `bool`, read-only | `false` | The default button is lit up for Enter. |
| `IsPressed` | `bool`, protected set | `false` | A press is in progress. |
| `Focusable` | `bool` | `true` | Set by `ButtonBase`. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `ClickMode` set to a value outside the enum | `ArgumentException`. |
| A command throws from `CanExecute` or `Execute` | The exception reaches the caller. |
| A command throws while the button subscribes to `CanExecuteChanged` | The exception reaches the caller and the button stays disabled. |
| Two elements share Enter, for example two default buttons | Enter moves focus between them and does not click. |

### Threading

Create and change the button on the UI thread. A command may raise `CanExecuteChanged` from any thread. The button moves that notice to its dispatcher, and merges notices that wait.

### Extend or replace it

- Override `OnClick` to add work around every click. Call `base.OnClick()` so the event and command still run.
- Override `OnIsPressedChanged` to react to the pressed state.
- Set `Template` or a style to change the look.

#### Template and visual states

The Aero2 template is a `Border` named `border` around a `ContentPresenter`. There are no required template parts. Triggers change the border for `IsDefaulted`, `IsMouseOver`, `IsPressed` and disabled.

A custom template can use these visual states.

| Group | States |
| --- | --- |
| Common | `Normal`, `MouseOver`, `Pressed`, `Disabled` |
| Focus | `Focused`, `Unfocused` |
| Validation | `Valid`, `InvalidFocused`, `InvalidUnfocused` |

### Differences from WPF

> [!WARNING]
> **Watch out: a lit default button.** `IsDefaulted` can stay `true` while another button has focus. Enter still presses the focused button.

The cause is that RPF does not mark buttons as taking Enter themselves. Only text boxes set `KeyboardNavigation.AcceptsReturn`.

### Source

- `src/RPF.PresentationFramework/ButtonBase.cs`
- `src/RPF.PresentationFramework/ButtonBase.Commands.cs`
- `src/RPF.PresentationFramework/Button.AccessKey.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ButtonStyles.cs`

## See also

- [Commands](../fundamentals/commands.md) to run actions from a button.
- [RepeatButton](repeat-button.md) clicks again while held.
- [ToggleButton](toggle-button.md) stays pressed.
- [Hyperlink](hyperlink.md) is a clickable piece of text.
