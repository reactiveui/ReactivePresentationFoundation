# ToolTip

[Docs](../README.md) > [Controls](README.md) > ToolTip

**In one line:** A `ToolTip` is a small hint that appears when the pointer rests on an element.

## Add a hint

```xml
<Button Content="Save" ToolTip="Save the file (Ctrl+S)" />
```

![A Save button with the pointer resting on it. Below the pointer, a tool tip reads "Save the file (Ctrl+S)".](../images/controls/tool-tip-under-pointer.jpg)

## Show more than text

```xml
<Button Content="Export">
    <Button.ToolTip>
        <StackPanel>
            <TextBlock Text="Export" FontWeight="Bold" />
            <TextBlock Text="Writes a copy as a PDF file." />
        </StackPanel>
    </Button.ToolTip>
</Button>
```

## Change the timing

`ToolTipService` has attached properties for timing. Times are in milliseconds.

```xml
<Button Content="Help"
        ToolTip="Open the manual"
        ToolTipService.InitialShowDelay="200"
        ToolTipService.ShowDuration="10000" />
```

The delay before showing is 400 by default, and the time on screen is 5000.

## Show a hint on a disabled control

> [!WARNING]
> **Watch out: no hint when disabled.** A disabled control shows no hint unless you set `ToolTipService.ShowOnDisabled` to `True`.

```xml
<Button IsEnabled="False" ToolTip="Sign in first" ToolTipService.ShowOnDisabled="True" />
```

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `ToolTipService.ToolTip` | The hint. `ToolTip="..."` sets it. |
| `ToolTipService.InitialShowDelay` | Wait before showing. |
| `ToolTipService.BetweenShowDelay` | Window in which the next hint shows at once. |
| `ToolTipService.ShowDuration` | How long it stays. |
| `ToolTipService.Placement` | Where it appears. |
| `ToolTipService.IsEnabled` | Turns the hint off. |
| `ToolTipOpening`, `ToolTipClosing` | Raised before the hint opens or closes. |

## Fill a hint when it opens

Use `ObserveToolTipOpening` to fill a hint only when it is needed.

```csharp
using ReactiveUI.Primitives;

var subscription = ToolTipService.ObserveToolTipOpening(diskLabel)
    .Subscribe(_ => diskLabel.ToolTip = $"{drive.AvailableFreeSpace} bytes free");
```

Keep this work quick, because it runs on the UI thread. See [the reactive guide](../reactive/README.md).

> [!NOTE]
> The element needs a hint already, or the event is never raised. **Set a placeholder** such as `diskLabel.ToolTip = "..."` first.

> [!WARNING]
> **Watch out: assigning `ToolTip` here restarts the hover.** The hint can then stay on screen too long. Set a `TextBlock` as the hint once, and change its `Text` in the handler.

## Style the hint box

Use a `ToolTip` element when you want to set its properties or give it a style.

```xml
<Button Content="Delete">
    <Button.ToolTip>
        <ToolTip Placement="Right" Content="This cannot be undone." />
    </Button.ToolTip>
</Button>
```

## Control hints for keyboard users

A hint can also open when an element gets keyboard focus. Only elements that can take focus do it.

> [!IMPORTANT]
> **Limit: set `ShowsToolTipOnKeyboardFocus` in C#.** The portable XAML compiler does not accept `ShowsToolTipOnKeyboardFocus` yet.

```csharp
ToolTipService.SetShowsToolTipOnKeyboardFocus(saveButton, false);
```

## Go deeper

See the [reference rows](../reference/system-windows-controls.md) for `ToolTip` and `ToolTipService`.

### How it works

Each UI thread has one hover session. On a pointer move, it finds the deepest element under the pointer. It then walks up to the first element that has a usable hint.

The session then runs in this order:

1. It waits `InitialShowDelay`. If another hint closed within `BetweenShowDelay`, it does not wait.
2. It raises `ToolTipOpening` on the element. Set `Handled` to cancel.
3. It opens the hint in a popup. A hint that is not a `ToolTip` is wrapped in one.
4. After `ShowDuration`, it raises `ToolTipClosing` and closes the hint.

Moving within the same element does not restart the timer. A pointer press, leaving the window or losing window focus closes the hint.

Attached `ToolTipService` values apply only where the `ToolTip` itself has no local value. The hint takes the element's `DataContext`.

### Every option

| Attached property | Type | Default | Effect |
| --- | --- | --- | --- |
| `InitialShowDelay` | `int` ms | 400 | Wait before showing. |
| `ShowDuration` | `int` ms | 5000 | Time on screen. |
| `BetweenShowDelay` | `int` ms | 100 | Window for an instant next hint. |
| `ShowOnDisabled` | `bool` | `false` | Allows disabled elements. |
| `IsEnabled` | `bool` | `true` | Turns the hint off. |
| `Placement` | `PlacementMode` | `Mouse` | Where it opens. |
| `PlacementTarget`, `PlacementRectangle`, `HorizontalOffset`, `VerticalOffset` | element, `Rect`, `double` | `null`, empty, 0, 0 | Placement detail. |
| `HasDropShadow` | `bool` | `false` | Shadow flag. |
| `ShowsToolTipOnKeyboardFocus` | `bool?` | `null` | `false` stops focus hints. |
| `IsOpen` | `bool`, read-only | `false` | The service is showing a hint. |

A `ToolTip` element adds `IsOpen`, `StaysOpen`, `CustomPopupPlacementCallback`, `Opened` and `Closed`. Its `Background` defaults to the system hint color. It is not focusable.

### Keyboard and accessibility

| Input | Effect |
| --- | --- |
| Focus by keyboard | Shows the hint after the delay. |
| Ctrl+Shift+F10 | Shows or hides the hint at once. |
| Ctrl pressed and released alone | Closes a keyboard hint. |
| Focus moving away | Closes a keyboard hint. |

A keyboard hint with `Mouse` placement opens below the element. The automation peer reports the `ToolTip` control type.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Negative delay or duration | `ArgumentException`. |
| Infinite or `NaN` offset, or an invalid `PlacementRectangle` | `ArgumentException`. |
| Adding a handler to an object that is not an element | `ArgumentException`. |
| A `ToolTip` element already used elsewhere | The service does not open it. |
| `ToolTip` set to `null` | No hint. |

### Threading

Set hints on the UI thread. Hover state belongs to the thread's dispatcher.

### Source

- `src/RPF.PresentationFramework/ToolTip.cs`
- `src/RPF.PresentationFramework/ToolTipService.cs`
- `src/RPF.PresentationFramework/ToolTipService.Hover.cs`
- `src/RPF.PresentationFramework/ToolTipService.Keyboard.cs`

## See also

- [Popup](popup.md), for floating content the user can click
- [Focus and keyboard navigation](../fundamentals/focus-and-keyboard-navigation.md)
