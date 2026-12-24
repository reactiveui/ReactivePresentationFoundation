# Drag and drop

[Docs](../README.md) > [Platforms](README.md) > Drag and drop

**In one line:** let users drag something from one place and drop it on another.

Every drag has two ends. The element where it starts is the **source**, and the element where the user lets go is the **target**. You can write code for either end or both.

## Accept a drop

An element refuses drops until you set `AllowDrop`. Then handle two [routed events](../fundamentals/routed-events.md): `DragOver` says whether a drop is welcome, and `Drop` receives the data. This list accepts files.

```xml
<ListBox x:Name="FilesList" />
```

> [!IMPORTANT]
> **Limit: set up drop targets in C#.** The portable XAML compiler does not accept `AllowDrop` or the drag events yet.

```csharp
public MainWindow()
{
    InitializeComponent();
    FilesList.AllowDrop = true;
    FilesList.DragOver += Files_DragOver;
    FilesList.Drop += Files_Drop;
}

private void Files_DragOver(object sender, DragEventArgs e)
{
    e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
    e.Handled = true;
}

private void Files_Drop(object sender, DragEventArgs e)
{
    if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
    {
        var list = (ListBox)sender;
        foreach (var path in paths)
        {
            list.Items.Add(path);
        }
    }
}
```

These handlers are view code. Keep application logic in your view model.

`DragDropEffects` says what the drop will do: `Copy`, `Move`, `Link` or `None`.

> [!NOTE]
> **A `None` effect means no drop.** A drop happens only with another effect.

## Start a drag

Call `DragDrop.DoDragDrop` from a mouse move handler. It returns when the user drops or cancels, and the result is the effect that the target chose.

```csharp
private Point _start;

private void Card_MouseDown(object sender, MouseButtonEventArgs e) => _start = e.GetPosition(null);

private void Card_MouseMove(object sender, MouseEventArgs e)
{
    var moved = e.GetPosition(null) - _start;
    if (e.LeftButton != MouseButtonState.Pressed ||
        (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
         Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance))
    {
        return;
    }

    var result = DragDrop.DoDragDrop((DependencyObject)sender, "A card", DragDropEffects.Copy);
}
```

The distance check stops a small hand movement from starting a drag.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    participant Source
    participant Drag as DragDrop
    participant Target
    Source->>Drag: DoDragDrop
    Drag->>Target: DragEnter
    loop While the pointer is over the target
        Drag->>Source: QueryContinueDrag
        Drag->>Target: DragOver
        Target-->>Drag: Effects
        Drag->>Source: GiveFeedback
    end
    Note over Source,Drag: The user lets go
    Drag->>Target: Drop, if the effect is not None
    Drag-->>Source: DoDragDrop returns the result
```

## Show a picture while dragging on Windows

This is an RPF extra for the `Portable` backend. WPF has no public API for it. Add a `byte[]` to your `DataObject` under the format name `RPF.DragImage`.

The array holds these parts, in order. Each number is a 4-byte little-endian integer, which stores its lowest byte first.

| Part | Meaning |
| --- | --- |
| Width | Picture width in pixels, at most 16,384. |
| Height | Picture height in pixels, at most 16,384. |
| Offset X | Distance from the picture's left edge to the pointer. |
| Offset Y | Distance from the picture's top edge to the pointer. |
| Pixels | 4 bytes each: blue, green, red and alpha. The top row comes first. |

The colors are premultiplied, which means already multiplied by the alpha.

```csharp
using System.Buffers.Binary;

var pixels = new byte[32 * 32 * 4];
Array.Fill(pixels, (byte)255);                  // a solid white square

var picture = new byte[16 + pixels.Length];
BinaryPrimitives.WriteInt32LittleEndian(picture, 32);              // width
BinaryPrimitives.WriteInt32LittleEndian(picture.AsSpan(4), 32);    // height
BinaryPrimitives.WriteInt32LittleEndian(picture.AsSpan(8), 16);    // offset X
BinaryPrimitives.WriteInt32LittleEndian(picture.AsSpan(12), 16);   // offset Y
pixels.CopyTo(picture, 16);

var data = new DataObject(DataFormats.Text, "A card");
data.SetData("RPF.DragImage", picture);
DragDrop.DoDragDrop(card, data, DragDropEffects.Copy);
```

> [!WARNING]
> **Watch out: a wrong length gives no error.** RPF ignores the picture unless the pixel bytes equal width times height times 4.

RPF removes this value from the system drag, so targets do not receive it. Linux and macOS show no picture from it.

## Handle the drag events

| Event | Raised on | When |
| --- | --- | --- |
| `DragEnter`, `DragLeave` | Target | The pointer enters or leaves. |
| `DragOver` | Target | The pointer moves over it. |
| `Drop` | Target | The user lets go. |
| `GiveFeedback` | Source | Set the cursor. |
| `QueryContinueDrag` | Source | Decide to continue, drop or cancel. |

Each has a `Preview` form that is raised first.

## Drag text in text boxes

`TextBox` and `RichTextBox` let users drag selected text. They accept dropped text without extra code.

> [!WARNING]
> **Watch out: a text box handles `DragOver` itself.** Your `DragOver` handler on it does not run. To accept files there, handle `PreviewDragOver` and `PreviewDrop`, and set `Handled`.

## Watch drops reactively

This example observes each drop on the list. See [RPF reactive features](../reactive/README.md).

```csharp
using ReactiveUI.Primitives;

IDisposable drops = FilesList.ObserveDrop()
    .Subscribe(static e => Console.WriteLine(e.Effects));
Closed += (_, _) => drops.Dispose();
```

## Behavior on each system

| Drag | Linux (Wayland) | Windows | macOS |
| --- | --- | --- | --- |
| Inside your app | Through the [compositor](linux.md). | Supported. | Supported. |
| To or from other apps | Through the compositor. | Through OLE, the Windows object sharing system. | Through AppKit. |

With `WindowsWpf`, Microsoft's drag and drop code is used.

> [!IMPORTANT]
> **Limit: dragging between apps is newer than dragging inside your app.** Test it with the apps your users use.

## Differences on the portable backend

- The default drag cursors are the arrow and the "not allowed" symbol.
- On Wayland, `QueryContinueDrag` does not report keys or the pointer position. `Link` is not offered.
- On macOS, the system draws the pointer and drag picture. A cursor set in `GiveFeedback` is ignored.
- A target does not scroll when you drag over its edge.
- Text boxes do not scroll while you drag text over their edge.

## Go deeper

### How it works

`DoDragDrop` does not return until the drag ends. It first tries the native drag service of the window (`NativeDragSession`). If there is none, RPF runs the drag itself (`DragDropSession`) in a nested message loop.

In RPF's own session, each step runs in this order:

1. `QueryContinueDrag` on the source decides to continue, drop or cancel.
2. RPF finds the topmost window under the pointer and hit tests it.
3. The target gets `DragEnter`, `DragOver` or `DragLeave`.
4. `GiveFeedback` on the source chooses the cursor.

The members are listed in [System.Windows.Input](../reference/system-windows-input.md) and [core types](../reference/system-windows-core.md).

### Every option

| Member | Effect |
| --- | --- |
| `AllowDrop` | `false` by default. Child elements inherit it. |
| `DragDrop.AddDropHandler` and the other `Add...Handler` methods | Attach a handler to any element. |
| `QueryContinueDragEventArgs.Action` | `Continue`, `Drop` or `Cancel`. |
| `DragEventArgs.KeyStates` | Mouse button and Shift, Control and Alt keys. |

If your handler does not mark `DragOver` as handled, RPF picks `Move` when the source allows it. With Control held, it picks `Copy`.

### Exceptions and edge cases

| Call or condition | Result |
| --- | --- |
| `DoDragDrop` with a `null` source or data | `ArgumentNullException`. |
| `DoDragDrop` from a thread that does not own the source | `InvalidOperationException`. |
| `DoDragDrop` while RPF's own drag is running | Returns `None` at once. |
| Data that is not an `IDataObject` | RPF wraps it in a `DataObject`. |
| The user presses Escape | The default action cancels the drag. |
| The element under the pointer does not allow drops | No drag events are raised on it. |

### Threading

Call `DoDragDrop` on the UI thread. Your handlers run on that thread while `DoDragDrop` waits.

### Extend or replace it

A host can register its own drag service for a window with `NativeDragDropHost.Register`. It implements `INativeDragSource`.

### Differences from WPF

- On Wayland, `QueryContinueDrag` gets no key states or pointer position, and `Link` is not offered.
- On macOS, the system draws the drag picture.
- A target does not scroll when you drag over its edge.

### Source

- `src/RPF.PresentationCore/DragDrop.cs` and `DragDrop.Session.cs`
- `src/RPF.PresentationCore/DragDropSession.cs`, `DragDropSource.cs` and `DragDropTarget.cs`
- `src/RPF.PresentationCore/NativeDragSession.cs`

## See also

- [Clipboard](clipboard.md)
- [Input](../fundamentals/input.md)
