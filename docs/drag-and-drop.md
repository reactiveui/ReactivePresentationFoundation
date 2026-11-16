# Drag and drop

`DragDrop.DoDragDrop` runs a drag operation and returns when the data is dropped or the drag is cancelled, as in WPF. This page says what works where.

## What works

| Area | State |
| --- | --- |
| Drag inside the process, between the windows of the process | Works on every platform. No operating system service is involved. |
| Drag to or from other applications on Wayland | Implemented (protocol, backend and window wiring); not run against a real compositor. |
| Drag to or from other applications on Windows (OLE) and macOS (NSDragging) | Not implemented. |
| Text drag and drop in `TextBox` and `RichTextBox` | Works inside the process. |

Verified on Linux with fakes and recorded protocol bytes. Not verified on Windows or macOS, and not verified against a real Wayland compositor.

## How a drag runs inside the process

`DoDragDrop` raises `DragDropStarted` (internal), then blocks in a nested dispatcher frame (the same mechanism as `Window.ShowDialog`). While it blocks:

- Pointer input that arrives at an element is taken by the drag instead of being routed to the element: the source sees no `MouseMove` or `MouseUp` of the drag. When the drag ends, the left button state of `Mouse` is reset to released.
- Key input is taken by the drag. Escape cancels; the modifier keys are part of the key states.
- On every pointer move and every key change `PreviewQueryContinueDrag` and `QueryContinueDrag` are raised on the source. The default answer is as in WPF: cancel on Escape or when a second button is held, drop when no button is held, continue otherwise.
- The element under the pointer, in any window of the process, receives `PreviewDragEnter`/`DragEnter`, `PreviewDragOver`/`DragOver`, `PreviewDragLeave`/`DragLeave` and `PreviewDrop`/`Drop` when it allows drops (`AllowDrop`, which is inherited). Moving from one element to another raises the leave event on the old one and the enter event on the new one. `DragEventArgs.GetPosition` is relative to the element that is asked.
- `GiveFeedback` events follow every step. When no handler handles the event, the standard cursors are used.

The windows are found through their screen position (`Visual.PointToScreen`). A window whose host reports no screen position is at the origin of the screen, so overlapping windows of such a host cannot be told apart; the window that was created last wins.

### Effects

The effects are negotiated as in WPF's `OleDropTarget`:

- A drag over an element starts with the allowed effects of the source (`DragEventArgs.Effects` is the allowed effects when the event is created).
- When nothing handles `DragEnter` or `DragOver`, the default is `Move` when the source allows it, and `Copy` while Ctrl is held. WPF has no default for Shift and Ctrl+Shift; neither does RPF.
- A drop is only raised when the last effect is not `None`; otherwise the target receives `DragLeave`. The effect of `Drop` is the return value of `DoDragDrop`.
- Without a target under the pointer, the effect is `None`.

### Cursors

`UseDefaultCursors` shows `Cursors.No` when the effect is `None` and `Cursors.Arrow` otherwise. The cursor is set through `Mouse.OverrideCursor`, which is restored to the value it had before the drag when the drag ends (extra feature: `Mouse.OverrideCursor` is visible to application code during a drag). Dedicated copy, move and link cursors are not available yet.

## Text drag and drop

`TextBox` and `RichTextBox` follow `TextEditorDragDrop`:

- Pressing inside the selection keeps the selection; moving the pointer out of the drag rectangle (`SystemParameters.MinimumHorizontalDragDistance` and `MinimumVerticalDragDistance`) starts a drag with `Copy` (and `Move` when the control is not read-only). Releasing without moving places the caret. The `DataObject.Copying` event is raised with `IsDragDrop` set and can cancel the drag.
- A `TextBox` drags `UnicodeText`. A `RichTextBox` drags what its clipboard copy produces (text, XAML package, XAML, RTF, HTML).
- `AllowDrop` is true by default for both. Editable, enabled controls accept data that holds text (a `RichTextBox` also accepts the formatted formats). `DataObject.Pasting` is raised with `IsDragDrop` set.
- While a drag is over the control, a drop caret shows the insertion point. Dropping on the selection that is being dragged only places the caret.
- Ctrl while dropping selects `Copy`; otherwise the data is moved. A move inside one control is one undo unit. A move to another control removes the text from the source after the drop; each control has its own undo history.

Not implemented: scrolling of the text while a drag is over its edge.

## Other applications

### Wayland

When the compositor offers `wl_data_device_manager`, drags to and from other applications (and between the windows of this application) go through the compositor:

- Drop target: `wl_data_device` enter, motion, leave and drop events of a surface of a window are turned into `NativeDropTarget` calls, which raise the same `DragEnter`, `DragOver`, `DragLeave` and `Drop` events as an in-process drag. The data is read lazily through the pipe of the `wl_data_offer` when a handler asks for a format. The MIME types are mapped with `ClipboardMimeMap`; `text/uri-list` is the `FileDrop` format (a list of paths). The accepted format and the actions (copy and move) are reported with `accept` and `set_actions`; after a drop that was taken the offer is finished with `finish`.
- Drag source: `DoDragDrop` calls `wl_data_device.start_drag` with the serial of the last pointer button press and the surface of the window, a `wl_data_source` that offers the formats of the data (and the private packet that other RPF applications read), and the actions from the allowed effects. The `action` event of the compositor drives `GiveFeedback`; `QueryContinueDrag` is raised with each change and can cancel the drag; `dnd_finished` completes `DoDragDrop` with the action the destination took; `cancelled` cancels it. The compositor shows the cursor and the drag icon (no icon surface is set), and handles Escape.
- Link and scroll effects have no Wayland action, and are not offered.
- The `INativeDragDropBackend` contract in `RPF.Platform` is what a Windows or macOS backend has to implement; `NativeDragDropHost` and `NativeDropTarget` (namespace `RPF.Presentation`, additive RPF API) connect a backend to the events. A backend that does not implement it keeps the in-process drag.

### Windows and macOS

Not implemented. A drag in these applications works inside the process only.

## Differences from WPF

- `DragDropEffects` validation messages are not localized.
- The standard drag cursors are the arrow and the no-drop cursor.
- The cursor is shown through `Mouse.OverrideCursor`.
- A drag on Wayland runs through the compositor even between the windows of this application; QueryContinueDrag does not see key states or the pointer position there.
