# Ink

[Docs](../README.md) > [Documents](README.md) > Ink

**In one line:** ink is handwriting or drawing made with a pen, finger or mouse, for sketches and signatures.

RPF stores ink as strokes that you can draw, change, save and load. A stroke is one line the user draws.

`InkCanvas` is still the built-in WPF way to collect a signature or a sketch. Some ink features date from Windows Tablet PC, Microsoft's early pen computers. These include the ISF file format and gesture recognition.

## Let the user draw

An `InkCanvas` is a control that collects strokes as the user draws.

> [!IMPORTANT]
> **Limit: create `InkCanvas` in C#.** The portable XAML compiler does not accept it yet.

This window makes the canvas its whole content:

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public partial class MainWindow : Window
{
    private readonly InkCanvas _pad = new() { Background = Brushes.White };

    public MainWindow()
    {
        InitializeComponent();
        Content = _pad;
    }
}
```

The later examples use `_pad`. [InkCanvas](../controls/ink-canvas.md) covers editing modes, selection and erasing.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    draw(["1. The user draws on InkCanvas"]):::view
    strokes(["2. StrokeCollection: the strokes"]):::model
    show(["InkPresenter: shows them"]):::view
    file(["ISF stream: saves them"]):::neutral
    draw -->|"collected into"| strokes
    strokes -->|"show without editing"| show
    strokes -->|"Save"| file
    file -->|"new StrokeCollection"| strokes
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Set how ink looks

| Type | What it is |
|---|---|
| `Stroke` | A single stroke, made of points |
| `StrokeCollection` | A list of strokes |
| `DrawingAttributes` | How a stroke looks |
| `StylusPointCollection` | The points of a stroke, with pen pressure |

Set the look of new ink:

```csharp
using System.Windows.Ink;
using System.Windows.Media;

_pad.DefaultDrawingAttributes = new DrawingAttributes
{
    Color = Colors.DarkBlue,
    Width = 3,
    Height = 3,
    FitToCurve = true,
};
```

| Property | What it sets |
|---|---|
| `Color` | The ink color |
| `Width`, `Height` | The size of the pen tip |
| `IsHighlighter` | See-through ink, like a marker pen |
| `FitToCurve` | Smooth the line |
| `IgnorePressure` | Keep one width, however hard the user presses |
| `StylusTip` | Round or rectangular tip |

## Show ink that the user cannot edit

`InkPresenter` is a control that shows strokes without collecting them.

```csharp
using System.Windows.Controls;

var signature = new InkPresenter { Strokes = _pad.Strokes.Clone() };
```

Add `signature` to a panel to show it.

## Save and load ink

Ink Serialized Format (ISF) is a compact binary format for ink. Use it when your app must load the strokes again.

> [!TIP]
> **Few other programs read ISF.** Share a drawing as a [picture](../graphics/images-and-bitmaps.md) instead.

```csharp
using System.IO;

await using var buffer = new MemoryStream();
_pad.Strokes.Save(buffer);
await File.WriteAllBytesAsync(path, buffer.ToArray());
```

```csharp
using System.IO;
using System.Windows.Ink;

var bytes = await File.ReadAllBytesAsync(path);
await using var input = new MemoryStream(bytes);
_pad.Strokes = new StrokeCollection(input);
```

`Save(stream, compress: false)` turns compression off.

## Watch new strokes

This example counts the strokes each time the user adds one.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = _pad.ObserveStrokeCollected()
    .Subscribe(_ => status.Text = $"{_pad.Strokes.Count} strokes");

// When the view closes:
subscription.Dispose();
```

`status` is a `TextBlock`. `_pad.Strokes.ObserveStrokesChanged()` reports strokes added or removed from one collection.

> [!WARNING]
> **Watch out: the subscription follows one collection.** If you replace `_pad.Strokes`, subscribe again.

## Find strokes at a place

`HitTest` finds strokes near a point, inside a rectangle or inside a lasso shape.

```csharp
using System.Windows;
using System.Windows.Media;

var near = _pad.Strokes.HitTest(new Point(40, 40), 8);
foreach (var stroke in near)
{
    stroke.DrawingAttributes.Color = Colors.Red;
}
```

## Recognize gestures

A gesture is a shape that means a command, such as scratching out a word. `GestureRecognizer` reads strokes and returns likely `ApplicationGesture` values.

Pen gestures are rarely used in new apps, and RPF supports them because WPF has them.

> [!TIP]
> **Prefer a visible button.** Users find it more easily. For example, `<Button Content="Clear" Click="OnClear" />` can call `_pad.Strokes.Clear()`.

```csharp
using System.Windows.Ink;

using var recognizer = new GestureRecognizer([ApplicationGesture.Check, ApplicationGesture.ScratchOut]);
if (recognizer.IsRecognizerAvailable && _pad.Strokes.Count > 0)
{
    var newest = new StrokeCollection { _pad.Strokes[^1] };
    var results = recognizer.Recognize(newest);
    status.Text = results.Count > 0 ? results[0].ApplicationGesture.ToString() : "No gesture";
}
```

> [!WARNING]
> **Watch out: recognition takes at most two strokes.** `Recognize` throws `ArgumentException` for three or more. Pass only the newest strokes.

> [!IMPORTANT]
> **Limit: no handwriting to text.** RPF only recognizes gesture shapes.

## Limits

- Gesture results can differ between Windows and other systems.
- ISF files might not move between RPF and Microsoft WPF. Test this if you must share files.
- On Linux and macOS, pen and eraser cursors fall back to system cursors.

## Go deeper

The types are [`StrokeCollection` and `GestureRecognizer`](../reference/system-windows-ink.md) and [`InkPresenter`](../reference/system-windows-controls.md).

### How it works

- `Save` encodes the strokes as ISF. The constructor that takes a stream decodes them.
- The reader also accepts Base64 ISF and ISF stored in a GIF image.
- A stream that cannot seek is copied into memory first.
- `GestureRecognizer` uses the Windows Tablet PC recognizer when it loads. Otherwise it uses RPF's own recognizer.

### Every option

| Member | Default | Effect |
|---|---|---|
| `DrawingAttributes.Color` | Black | Ink color |
| `Width`, `Height` | About 2.0 | Pen tip size |
| `StylusTip` | `Ellipse` | Tip shape |
| `FitToCurve`, `IgnorePressure`, `IsHighlighter` | `false` | Smoothing, fixed width, see-through ink |
| `StrokeCollection.Clip`, `Erase` | | Keep or remove the ink inside a shape |
| `AddPropertyData`, `GetPropertyData` | | Store your own data with a `Guid` key |
| `InkPresenter.AttachVisuals` | | Adds a visual that draws strokes as they arrive |

### Exceptions and edge cases

| Exception | When |
|---|---|
| `ArgumentException` | `Save` to a stream you cannot write, or a load from empty or invalid data |
| `ArgumentException` | `Clip` or `Erase` with an empty point list, or `Replace` of a missing stroke |
| `ArgumentException` | `Recognize` with more than two strokes |
| `ArgumentOutOfRangeException` | A `Width` outside `MinWidth` to `MaxWidth` |
| `ArgumentNullException` | Setting `InkPresenter.Strokes` to `null` |
| `ObjectDisposedException` | A recognizer call after `Dispose` |
| `InvalidOperationException` | A recognizer call when no recognizer exists |

### Threading

Use a `GestureRecognizer` and an `InkPresenter` on the thread that created them.

### Performance

`Save` compresses by default.

### Differences from WPF

- RPF's own recognizer ignores timing and separates shapes by size and form.
- Its curved shapes, such as semicircles and loops, are approximate.
- A closed shape turned by more than 20 degrees is not recognized.
- The portable backend draws ink on the UI thread, so very fast drawing can lag slightly more than in WPF.
- On Linux and macOS, pen and eraser cursors fall back to system cursors.

### Source

- `src/RPF.PresentationCore/Ink/StrokeCollection.cs`
- `src/RPF.PresentationCore/Ink/Serialization/`
- `src/RPF.PresentationCore/Ink/GestureRecognizer.cs`
- `src/RPF.PresentationCore/Ink/GestureRecognition/`
- `src/RPF.PresentationFramework/Controls/InkPresenter.cs`

## See also

- [InkCanvas](../controls/ink-canvas.md)
- [Annotations](annotations.md), which can hold ink sticky notes
