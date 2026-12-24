# Input

[Docs](../README.md) > [Fundamentals](README.md) > Input

**In one line:** input is what the user does with a keyboard, mouse, touch screen or pen.

Elements report it with [routed events](routed-events.md).

## Handle the keyboard

`KeyDown` and `KeyUp` report keys. `TextInput` reports the characters that typing produces.

```xml
<TextBox x:Name="SearchBox" KeyDown="OnSearchKeyDown" />
```

```csharp
private void OnSearchKeyDown(object sender, KeyEventArgs e)
{
    if (e.Key == Key.Enter)
    {
        RunSearch(SearchBox.Text);
        e.Handled = true;
    }
}
```

`RunSearch` is your own method. `KeyEventArgs` and `Key` are in `System.Windows.Input`.

For an action of your app, such as this search, use a [key binding](commands.md#add-keyboard-shortcuts). The same [command](commands.md) can then serve a button too.

```csharp
SearchBox.InputBindings.Add(new KeyBinding(viewModel.Search, Key.Enter, ModifierKeys.None));
```

Here `viewModel.Search` is your own command.

The `Keyboard` class tells you the current state:

```csharp
bool controlHeld = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
bool shiftHeld = Keyboard.IsKeyDown(Key.LeftShift);
```

For shortcuts such as Ctrl+S, use a [command](commands.md) with a key binding.

## Handle the mouse

> [!IMPORTANT]
> **Limit: connect mouse, touch and stylus events in C#.** The portable XAML compiler does not accept them yet. It does accept `KeyDown`, `KeyUp` and `TextInput`.

```csharp
board.MouseLeftButtonDown += OnBoardPressed;

private void OnBoardPressed(object sender, MouseButtonEventArgs e)
{
    Point where = e.GetPosition(board);
    if (e.ClickCount == 2)
    {
        AddMarker(where);
    }
}
```

`board` is one of your elements and `AddMarker` is your own method.

| Event | When |
| --- | --- |
| `MouseDown`, `MouseUp` | Any button is pressed or released. |
| `MouseLeftButtonDown`, `MouseRightButtonUp` | One named button. |
| `MouseMove` | The pointer moves. |
| `MouseWheel` | The wheel turns. |
| `MouseEnter`, `MouseLeave` | The pointer enters or leaves the element. |

> [!WARNING]
> **Watch out: empty areas ignore the mouse.** An element with no background is not hit in its empty areas. Set `Background="Transparent"` to receive input across the whole area.

## Keep receiving the mouse during a drag

Mouse capture sends all mouse input to one element, even when the pointer leaves it. Take it when a drag starts and release it when the drag ends.

```csharp
private Point _start;

private void OnPressed(object sender, MouseButtonEventArgs e)
{
    _start = e.GetPosition(board);
    board.CaptureMouse();
}

private void OnReleased(object sender, MouseButtonEventArgs e) => board.ReleaseMouseCapture();
```

Listen to `LostMouseCapture` so you can stop a drag if something else takes the capture.

## Change the cursor

The cursor is the picture that follows the mouse. Set it in C#.

```csharp
board.Cursor = Cursors.Hand;
Mouse.OverrideCursor = Cursors.Wait;
Mouse.OverrideCursor = null;
```

`OverrideCursor` changes the cursor for the whole app until you set it back to `null`.

## Watch input reactively

This example shows where the pointer is.

```csharp
using ReactiveUI.Primitives;

IDisposable moves = board.ObserveMouseMove()
    .Select(e => e.GetPosition(board))
    .Subscribe(point => status.Content = $"{point.X:0}, {point.Y:0}");

moves.Dispose();
```

`board.ObserveIsMouseOver()` gives a `bool` that changes as the pointer comes and goes.

## Handle touch and pen

A touch screen raises `TouchDown`, `TouchMove` and `TouchUp`. A pen raises [stylus](../platform/touch-stylus-and-manipulation.md) events such as `StylusDown`, `StylusMove` and `StylusUp`.

```csharp
canvas.TouchDown += (_, e) =>
{
    Point where = e.GetTouchPoint(canvas).Position;
    AddMarker(where);
};
```

If you do not handle a touch or pen event, it also arrives as a mouse event. Simple apps therefore work with touch with no extra code. Holding a finger or pen still opens the context menu, like a right click.

`StylusDevice.GetStylusPoints` gives each point with its pressure.

## Move, scale or turn with touch

Use [manipulation](../platform/touch-stylus-and-manipulation.md) events to move, scale or turn an element with touch. Turn them on and handle them.

```csharp
photo.IsManipulationEnabled = true;
photo.ManipulationDelta += (_, e) =>
{
    var change = e.DeltaManipulation;
    MovePhoto(change.Translation, change.Scale, change.Rotation);
};
```

`MovePhoto` is your own method. `ManipulationStarting`, `ManipulationInertiaStarting` and `ManipulationCompleted` report the other stages.

## Go deeper

### How it works

[`InputManager`](../reference/system-windows-input.md) processes each input item in this order.

1. `PreNotifyInput`.
2. `PreProcessInput`. A handler can cancel the item here.
3. The routed event is raised on its source, or on the device's target.
4. `PostProcessInput`. Keyboard navigation and access keys act here.
5. `PostNotifyInput`.

Mouse input goes to the element under the pointer. If that element is disabled, its nearest enabled ancestor receives the input. Captured input goes to the captor instead.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    input(["Mouse input arrives"]):::neutral
    captured{"Is the mouse captured?"}:::neutral
    enabled{"Is the element under the pointer enabled?"}:::neutral
    captor(["The captor receives it"]):::model
    under(["The element under the pointer receives it"]):::view
    ancestor(["The nearest enabled ancestor receives it"]):::view
    input --> captured
    captured -->|"yes, mode Element"| captor
    captured -->|"no"| enabled
    enabled -->|"yes"| under
    enabled -->|"no"| ancestor
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| `CaptureMode` | Who receives mouse input |
| --- | --- |
| `Element` | Only the captor. |
| `SubTree` | The element under the pointer inside the captor, otherwise the captor. |

`CaptureMouse()` uses `Element`. For the other mode, call `Mouse.Capture(element, CaptureMode.SubTree)`. Capture raises `LostMouseCapture` on the old owner and then `GotMouseCapture` on the new one.

### Timing and distances

| Gesture | Value |
| --- | --- |
| Double click | 500 ms and a 2 unit distance, unless the system settings give others. |
| Tap | Within 500 ms. |
| Press and hold | 800 ms. Turn it off with `Stylus.IsPressAndHoldEnabled`. |
| Drag start | 4 units with a pen, 10 with a finger. |

`MouseButtonEventArgs.ClickCount` counts presses of the same button within the double click limits.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Mouse.Capture` gets an undefined `CaptureMode` | `InvalidEnumArgumentException`. |
| `CaptureMouse` when the window refuses the capture | Returns `false`. |
| An input or capture call from another thread | `InvalidOperationException`. |

### Extend or replace it

- Handle `PreProcessInput` to see or cancel input for the whole app.
- Call `InputManager.Current.ProcessInput(args)` to send input from code, for example in a test.
- Attach class handlers with `EventManager.RegisterClassHandler` to react for every instance of a type.

### Differences from WPF

These limits apply to the `Portable` backend.

- Only Windows tells an app that another window took the mouse. Elsewhere, pop-ups close on the next press instead.
- Capturing a whole sub tree only tracks the pointer in the window that reports it.
- Pen and touch gestures such as tap and hold are worked out by RPF. Their timing can differ from Windows.
- A [`MouseBinding`](commands.md) does not run its command.

### Source

- `src/RPF.PresentationCore/InputManager.cs`
- `src/RPF.PresentationCore/MouseDevice.Capture.cs`
- `src/RPF.PresentationCore/MouseDevice.CaptureRouting.cs`
- `src/RPF.PresentationCore/MouseClickTracker.cs`
- `src/RPF.PresentationCore/Input/Pointer/HostPointerProcessor.Gestures.cs`

## See also

- [Routed events](routed-events.md)
- [Focus and keyboard navigation](focus-and-keyboard-navigation.md)
- [Platforms](../platform/README.md)
