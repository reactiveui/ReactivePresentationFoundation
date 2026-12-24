# Touch, stylus and manipulation

[Docs](../README.md) > [Platforms](README.md) > Touch, stylus and manipulation

**In one line:** handle fingers and pens, so users can draw, drag, pinch and rotate.

Your buttons and lists already work with touch, because a finger or pen that you do not handle acts like a mouse. Read this page when you want more than a click.

**Touch** means input from a finger on a screen. A **stylus** is a pen made for a screen or a drawing tablet.

For gestures with several fingers, such as pinching to zoom, use the manipulation events. For a pen, use the stylus events. Their name dates from early Windows pen computers, but they are still how WPF reads a pen.

## React to a finger

Handle `TouchDown`, `TouchMove` and `TouchUp`. The event tells you where the finger is.

```xml
<Canvas x:Name="Surface" Background="White" />
```

```csharp
public MainWindow()
{
    InitializeComponent();
    Surface.TouchDown += static (sender, e) =>
    {
        var surface = (Canvas)sender!;
        var point = e.GetTouchPoint(surface).Position;
        Console.WriteLine(point);
        e.Handled = true;
    };
}
```

> [!NOTE]
> **Set `Handled` to stop mouse clicks.** Do this when your code has dealt with the finger. RPF then does not turn it into a mouse click.

## Read a pen

A stylus reports more than a position. `PressureFactor` says how hard the user presses, from 0 to 1.

```csharp
Surface.StylusMove += static (sender, e) =>
{
    var points = e.GetStylusPoints((IInputElement)sender!);
    var pressure = points[points.Count - 1].PressureFactor;
};
```

To collect handwriting, use an [InkCanvas](../controls/ink-canvas.md) instead of handling these events yourself.

## Move, resize and rotate with fingers

Working out a pinch or a twist from separate finger positions is hard. RPF can do it for you and report a **manipulation**: how far to move, resize and rotate. Turn this on with `IsManipulationEnabled`.

```xml
<Canvas x:Name="Surface" Background="White">
  <Border x:Name="Card" Canvas.Left="40" Canvas.Top="40"
          Width="200" Height="120" Background="SteelBlue" />
</Canvas>
```

```csharp
public MainWindow()
{
    InitializeComponent();

    var transform = new MatrixTransform();
    Card.RenderTransform = transform;
    Card.IsManipulationEnabled = true;

    Card.ManipulationStarting += (_, e) =>
    {
        e.ManipulationContainer = Surface;
        e.Handled = true;
    };

    Card.ManipulationDelta += (_, e) =>
    {
        var change = e.DeltaManipulation;
        var center = e.ManipulationOrigin;
        var matrix = transform.Matrix;
        matrix.ScaleAt(change.Scale.X, change.Scale.Y, center.X, center.Y);
        matrix.RotateAt(change.Rotation, center.X, center.Y);
        matrix.Translate(change.Translation.X, change.Translation.Y);
        transform.Matrix = matrix;
        e.Handled = true;
    };
}
```

`ManipulationContainer` is the element that positions are measured from. `DeltaManipulation` is the change since the last event.

| Event | When RPF raises it |
| --- | --- |
| `ManipulationStarting` | A finger goes down. Choose the container and `Mode`. |
| `ManipulationStarted` | The movement begins. |
| `ManipulationDelta` | The fingers move, or the element is still sliding. |
| `ManipulationInertiaStarting` | The fingers lift. Choose how the element slows down. |
| `ManipulationCompleted` | The movement ends. |

> [!WARNING]
> **Watch out: manipulation takes over the finger.** An element with `IsManipulationEnabled` gets no mouse events. A short tap still becomes a click.

> [!IMPORTANT]
> **Limit: add touch, stylus and manipulation handlers in C#.** The portable XAML compiler does not accept these events yet.

## Let the element keep sliding

When you flick a list on a phone, it keeps moving and gradually stops. That is called **inertia**. To get it, say how quickly the movement should slow down.

```csharp
Card.ManipulationInertiaStarting += static (_, e) =>
{
    e.TranslationBehavior.DesiredDeceleration = 0.001;
    e.Handled = true;
};
```

The value is in device-independent units per millisecond squared.

## Pan a list with a finger

A `ScrollViewer` can scroll when the user drags a finger across it.

```csharp
ItemsScroller.PanningMode = PanningMode.VerticalOnly;
```

## Observe input reactively

This example observes a finger going down and the movement of a card.

```csharp
using ReactiveUI.Primitives;

IDisposable touches = Surface.ObserveTouchDown()
    .Subscribe(static e => e.Handled = true);
IDisposable moves = Card.ObserveManipulationDelta()
    .Subscribe(static e => Console.WriteLine(e.CumulativeManipulation.Translation));

Closed += (_, _) =>
{
    touches.Dispose();
    moves.Dispose();
};
```

## What each system reports

| System | Fingers | Pens |
| --- | --- | --- |
| Windows, `WindowsWpf` | Microsoft's behavior. | Microsoft's behavior. |
| Windows, `Portable` | Windows pointer messages. | Windows pointer messages, with pressure and tilt. |
| Linux (Wayland) | The [compositor's](linux.md) touch events. | The compositor's tablet events, with pressure and tilt. |
| macOS | None. A Mac has no touch screen, and the trackpad is not touch. | Tablet events, with pressure and tilt. |

## When a finger or pen acts like a mouse

RPF raises stylus events first, then touch events for a finger. If nothing handles them, RPF raises mouse events.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    stylus(["1. RPF raises stylus events"]):::neutral
    finger{"Is it a finger?"}:::neutral
    touch(["2. RPF raises touch events"]):::neutral
    handled{"Did your code handle it?"}:::model
    stylus --> finger
    finger -->|"yes"| touch
    finger -->|"no, a pen"| handled
    touch --> handled
    handled -->|"yes"| done(["It stops there"]):::view
    handled -->|"no"| mouse(["3. RPF raises mouse events"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

A finger or pen that stays still on an element acts as a right click. This opens a context menu. Turn it off for an element with `Stylus.SetIsPressAndHoldEnabled(element, false)`.

## Use the manipulation processors without elements

Most apps never need this. Use the manipulation events above for anything on screen.

The `RPF.Input.Manipulations` package holds the math on its own, in the namespace `System.Windows.Input.Manipulations`. It is a rarely used, lower-level part of WPF. Use it to process points that do not come from RPF elements. The SDK adds the package for you.

```csharp
using System.Windows.Input.Manipulations;

var processor = new ManipulationProcessor2D(Manipulations2D.Translate | Manipulations2D.Scale);
processor.Delta += static (_, e) => Console.WriteLine(e.Delta.TranslationX);

processor.ProcessManipulators(timestamp, [new Manipulator2D(1, x, y)]);
```

`timestamp` is in 100 nanosecond units, the same unit as `TimeSpan.Ticks`. `InertiaProcessor2D` does the same job for inertia.

## Limits

- RPF decides what a tap, hold or drag is with its own timing. The result can differ from Windows.
- Flick gestures are not raised.
- Touch and pen support in `Portable` apps is new. Test on the hardware your users have.
- On Wayland, a window does not move when a user pans past the end of a list.

## Go deeper

### How it works

The window layer sends pointer reports to `HostPointerProcessor`. It raises stylus events, then touch events, then mouse events if nothing handles them. It also works out gestures such as tap, hold and drag.

When `IsManipulationEnabled` is `true`, a manipulation device captures the touch. `ManipulationLogic` turns contact positions into deltas. Inertia updates run every 15 milliseconds.

The event rows are in [System.Windows.Input](../reference/system-windows-input.md).

### Every option

Gesture thresholds on `Portable`:

| Gesture | Limit |
| --- | --- |
| Tap | Ends within 500 ms. |
| Press and hold | 800 ms without dragging. Checked every 100 ms. |
| Drag | 4 units for a pen, 10 for a finger. |
| Double tap, pen | Within 800 ms and 15 units. |
| Double tap, finger | Within 300 ms and 45 units. |

| `ScrollViewer` property | Default | Effect |
| --- | --- | --- |
| `PanningMode` | `None` | Turns finger panning on and sets the directions. |
| `PanningDeceleration` | 0.001 | How fast a flicked view slows. |
| `PanningRatio` | 1 | How far content moves for a finger movement. |

### Exceptions and edge cases

| Call or condition | Result |
| --- | --- |
| A `Manipulation` method for an element without `IsManipulationEnabled` | `InvalidOperationException`. |
| A `Manipulation` method when none is active on the element | `InvalidOperationException`. |
| `InertiaProcessor2D` given a timestamp lower than the last one | `ArgumentOutOfRangeException`. |

### Extend or replace it

`RPF.Input.Manipulations` works without any element. Feed `ManipulationProcessor2D` your own contact points.

### Differences from WPF

- RPF times taps, holds and drags itself, so results can differ from Windows.
- Flick gestures are not raised.
- macOS reports no finger touch.

### Source

- `src/RPF.PresentationCore/Input/Pointer/HostPointerProcessor.cs`
- `src/RPF.PresentationCore/Input/ManipulationLogic.cs` and `Manipulation.cs`
- `src/RPF.PresentationFramework/ScrollViewer.Panning.cs`
- `src/RPF.Input.Manipulations/`

## See also

- [Input](../fundamentals/input.md)
- [InkCanvas](../controls/ink-canvas.md)
- [Ink](../documents/ink.md)
