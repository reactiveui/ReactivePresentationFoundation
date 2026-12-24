# InkCanvas

[Docs](../README.md) > [Controls](README.md) > InkCanvas

**In one line:** an `InkCanvas` lets the user draw with a mouse, finger or pen.

Each line the user draws is a [stroke](../documents/ink.md). `InkCanvas` is the standard WPF control for drawing and signatures.

> [!IMPORTANT]
> **Limit: create the `InkCanvas` in C#.** The portable XAML compiler does not accept it yet.

## Show a drawing area

Declare a panel in XAML, then create the `InkCanvas` in C#.

```xml
<StackPanel x:Name="Host">
    <TextBlock x:Name="StatusText" />
</StackPanel>
```

```csharp
using System.Windows.Media;

var pad = new InkCanvas { Height = 300, Background = Brushes.White };
Host.Children.Add(pad);
```

> [!NOTE]
> **An `InkCanvas` starts with the window color.** When `Width` or `Height` is not set, it is also at least 350 wide or 250 high.

## Change the pen

```csharp
using System.Windows.Ink;

pad.DefaultDrawingAttributes = new DrawingAttributes
{
    Color = Colors.DarkBlue,
    Width = 4,
    Height = 4,
};
```

## Erase or select

`EditingMode` sets what the pointer does.

```csharp
pad.EditingMode = InkCanvasEditingMode.EraseByStroke;
```

| Mode | Effect |
| --- | --- |
| `Ink` (default) | Draw. |
| `Select` | Move and resize strokes and elements. |
| `EraseByPoint` | Erase part of a stroke. |
| `EraseByStroke` | Erase a whole stroke. |
| `GestureOnly`, `InkAndGesture` | Recognize marks such as a tick or a scratch-out. |
| `None` | Ignore the pointer. |

> [!IMPORTANT]
> **Limit: gesture results can differ.** Outside Windows, RPF uses its own gesture recognizer. Its results can differ from Windows.

> [!IMPORTANT]
> **Limit: no pen cursor on Linux and macOS.** The `Portable` backend shows the system arrow in place of the pen and eraser cursors there.

## Save and load a drawing

`Strokes` holds the drawing. It saves to a binary format called Ink Serialized Format (ISF).

> [!TIP]
> Few other programs read ISF. To share a drawing, **save it as a picture** instead. [Images and bitmaps](../graphics/images-and-bitmaps.md) covers picture files.

```csharp
using System.IO;

await using (var save = File.Create("drawing.isf"))
{
    pad.Strokes.Save(save);
}

await using (var load = File.OpenRead("drawing.isf"))
{
    pad.Strokes = new StrokeCollection(load);
}
```

## Put controls on the canvas

Add elements as children and place them with `InkCanvas.SetLeft` and `InkCanvas.SetTop`.

```csharp
var hint = new TextBlock { Text = "Sign here" };
InkCanvas.SetLeft(hint, 20);
InkCanvas.SetTop(hint, 10);
pad.Children.Add(hint);
```

## Members you use most

| Member | What it does |
| --- | --- |
| `Strokes` | The drawing. |
| `DefaultDrawingAttributes` | The pen color and size. |
| `EditingMode`, `EditingModeInverted` | What the pointer, or the eraser end of a pen, does. |
| `StrokeCollected` | Raised when a new stroke is finished. |
| `SelectionChanged` | Raised when the selection changes. |
| `Gesture` | Raised when a mark is recognized. |
| `CopySelection()`, `CutSelection()`, `Paste()` | Clipboard actions. |

## Observe drawing reactively

This example shows the number of strokes after each new one.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable strokes = pad.ObserveStrokeCollected()
    .Subscribe(_ => StatusText.Text = $"{pad.Strokes.Count} strokes");
Closed += (_, _) => strokes.Dispose();
```

`ObserveStrokes()`, `ObserveStrokeErased()`, `ObserveSelectionChanged()`, `ObserveGesture()` and `ObserveEditingMode()` also exist.

## Go deeper

Type row: [`InkCanvas` in the reference](../reference/system-windows-controls.md#drawing-with-ink).

### How it works

`InkCanvas` is a `FrameworkElement`, not a `Control`. It has no control template, template parts or visual states. It builds its own tree: an adorner layer, then an `InkPresenter` for strokes, then an inner canvas for `Children`. Its automation peer reports the control type `Custom`.

A left mouse button, pen or touch starts a session. The session kind follows `ActiveEditingMode`: ink, erase, move, resize or lasso. The canvas captures the device until release. Losing capture commits the session.

For a finished stroke, the order is:

1. In `GestureOnly` or `InkAndGesture`, the recognizer runs and `Gesture` fires. Unless a handler sets `Cancel`, the stroke is discarded.
2. In `Ink` or `InkAndGesture`, the stroke joins `Strokes`.
3. `StrokeCollected` fires.

In `GestureOnly`, a mark that is not recognized is discarded. A recognizer result of `NoGesture` starts with `Cancel` already `true`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    finished(["The user finishes a stroke"]):::neutral
    gestureMode{"Is the mode GestureOnly<br/>or InkAndGesture?"}:::neutral
    gesture(["Gesture is raised for a recognized mark"]):::neutral
    cancel{"Was Gesture raised<br/>and not canceled?"}:::neutral
    inkMode{"Is the mode Ink<br/>or InkAndGesture?"}:::neutral
    discard(["The stroke is discarded"]):::neutral
    kept(["The stroke joins Strokes,<br/>then StrokeCollected is raised"]):::view
    finished --> gestureMode
    gestureMode -->|"yes"| gesture
    gestureMode -->|"no"| inkMode
    gesture --> cancel
    cancel -->|"yes"| discard
    cancel -->|"no"| inkMode
    inkMode -->|"yes"| kept
    inkMode -->|"no"| discard
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Erasing raises `StrokeErasing`, which you can cancel, and then `StrokeErased`. An eraser end of a pen switches to `EditingModeInverted`.

A tap in `Select` mode picks the topmost stroke within 5 units, or else an element. A lasso picks strokes that are at least 80% inside it. `SelectionChanging` can cancel or replace the choice, and `SelectionChanged` follows. Moving and resizing raise `SelectionMoving` and `SelectionResizing`, which can cancel or change the rectangle. `SelectionMoved` and `SelectionResized` follow.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `EditingMode` | `InkCanvasEditingMode` | `Ink` | What the pointer does. |
| `EditingModeInverted` | `InkCanvasEditingMode` | `EraseByStroke` | Mode for the eraser end of a pen. |
| `ActiveEditingMode` | `InkCanvasEditingMode` | `Ink` | Read-only. The mode in use now. |
| `EraserShape` | `StylusShape` | 8 by 8 rectangle | Size and shape of the eraser. |
| `UseCustomCursor` | `bool` | `false` | Keeps your own `Cursor`. |
| `MoveEnabled`, `ResizeEnabled` | `bool` | `true` | Lets the user move or resize a selection. |
| `DefaultStylusPointDescription` | `StylusPointDescription` | New description | Data recorded for each point. |
| `PreferredPasteFormats` | Formats | Ink Serialized Format only | Formats that `Paste` accepts, in order. |
| `IsGestureRecognizerAvailable` | `bool` | | Whether a recognizer exists. |
| `SetEnabledGestures`, `GetEnabledGestures` | Methods | All gestures | Which gestures the recognizer reports. |
| `Select`, `GetSelectedStrokes`, `GetSelectedElements` | Methods | | Set or read the selection. |
| `HitTestSelection(point)` | Method | | Which part of the selection is under a point. |

`Select` switches to `Select` mode first. It drops strokes and elements that do not belong to the canvas.

`ClipToBounds` and `Focusable` default to `true`, and there is no focus visual. These events are routed: `StrokeCollected`, `Gesture`, `StrokeErased`, `EditingModeChanged`, `EditingModeInvertedChanged` and `ActiveEditingModeChanged`. The selection, erasing and replacement events are plain .NET events.

The canvas binds these keys:

| Keys | Action |
| --- | --- |
| Ctrl+A | Select all, in `Select` mode only. |
| Escape | Clear the selection. |
| Ctrl+Insert, Shift+Insert, Shift+Delete | Copy, paste, cut. |

The standard `Cut`, `Copy`, `Paste` and `Delete` commands also work. No command runs while the user is drawing or dragging.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Strokes` or `DefaultDrawingAttributes` set to `null` | `ArgumentNullException`. |
| `EraserShape` or `DefaultStylusPointDescription` set to `null` | `ArgumentNullException`. |
| `SetLeft` and similar with an infinite value | Rejected. A finite number or `NaN` is valid. |
| `Paste(point)` with a point that is not finite | `ArgumentException`. |
| An undefined `PreferredPasteFormats` value | `ArgumentException`. |
| The clipboard fails | Copy and paste do nothing. |

The canvas accepts hits anywhere inside its bounds, even when `Background` is `null`. Replacing `Strokes` clears the selected strokes.

### Threading

Call members on the UI thread. Members such as `EraserShape`, `Select` and `Paste` check the thread.

### Performance

While you draw, a `DynamicRenderer` shows the live stroke. The collected stroke joins `Strokes` when the pointer is released. A subclass can replace the protected `DynamicRenderer`.

### Differences from WPF

- On Windows, RPF uses the Windows gesture library `mshwgst.dll` when it loads. Otherwise, and on Linux and macOS, it uses a recognizer written in C#.

### Source

- `src/RPF.PresentationFramework/Controls/InkCanvas.cs`
- `src/RPF.PresentationFramework/Controls/InkCanvas.Input.cs`
- `src/RPF.PresentationFramework/Controls/InkCanvas.Selection.cs`
- `src/RPF.PresentationFramework/Controls/InkCanvasEditingCoordinator.cs`
- `src/RPF.PresentationCore/Ink/GestureRecognition/`

## See also

- [Ink](../documents/ink.md)
