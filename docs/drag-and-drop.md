# Drag and drop

`DragDrop.DoDragDrop` runs a drag operation and returns when the data is dropped or the drag is cancelled, as in WPF. This page says what works where.

## What works

| Area | State |
| --- | --- |
| Drag inside the process, between the windows of the process | Works on every platform. No operating system service is involved. |
| Drag to or from other applications on Wayland | Implemented (protocol, backend and window wiring); not run against a real compositor. |
| Drag to or from other applications on Windows (OLE) | Implemented (drop target, drag source, data objects); compiled for Windows and tested through its own function tables on Linux; never run on Windows. |
| Drag to or from other applications on macOS (NSDragging) | Implemented (`NSDraggingDestination` and `NSDraggingSession`, see [macOS host](macos-host.md)); compiled against the macOS reference, never run on a Mac. |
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

### Windows (OLE)

`WindowsNativeWindowBackend` implements `INativeDragDropBackend` on top of the OLE drag and drop services (`OleInitialize`, `RegisterDragDrop`, `RevokeDragDrop`, `DoDragDrop`). The COM objects are written by hand for Native AOT: a native block holds the address of a static function table (`[UnmanagedCallersOnly]` functions) and a `GCHandle` of the managed object, with a reference count; system objects are called through their function tables. No built-in COM interop, no reflection and no `Marshal.GetObjectForIUnknown` is used. The code is in `src/RPF.Platform/Platforms/windows/DragDrop`.

- Apartment: OLE is initialized on the thread that registers the first window (the UI thread). The thread has to be a single-threaded apartment, as it has to be for WPF; on a multi-threaded apartment thread registration fails and the window keeps the in-process drag.
- Drop target: every top-level window with a native handle is registered. `DragEnter`, `DragOver`, `DragLeave` and `Drop` are fed to the same drop pipeline that Wayland feeds. The screen point is converted to the client area in device pixels (`ScreenToClient`), the `MK_*` key state is mapped to `DragDropKeyStates` (so Ctrl, Shift and Alt choose the default effect as in WPF; the window reports it to the drag events through the internal `INativeDropKeyStates`), the allowed `DROPEFFECT_*` flags are mapped to `DragDropEffects`, and the effect the handlers chose is written back. `RevokeDragDrop` runs when the window is closed or the backend is disposed.
- Dropped data: the system `IDataObject` is listed with `EnumFormatEtc` when the drag enters and each format is read when a handler asks for it (`GetData`, then `ReleaseStgMedium`). `TYMED_HGLOBAL`, `TYMED_ISTREAM` and (for bitmaps) `TYMED_GDI` are read. Mapping: `CF_UNICODETEXT` is `UnicodeText`, `CF_TEXT` is `Text` (system ANSI code page), `CF_OEMTEXT` is `OEMText` (OEM code page), `CF_HDROP` is `FileDrop` (the list of paths, decoded with the DROPFILES decoder shared with the clipboard), `CF_DIB`, `CF_DIBV5` and `CF_BITMAP` are `Bitmap` (delivered as the bytes of a BMP file; the clipboard backend delivers PNG), `HTML Format` is `HTML Format` (the fragment is extracted), `Rich Text Format` and `Xaml` lose their terminator, every other registered format is delivered with its name and raw bytes.
- Drag source: `DoDragDrop` calls the system `DoDragDrop` with a managed `IDataObject` over the dragged data and a managed `IDropSource`. The data is rendered into global memory when a target asks (`GetData`): text is offered as `CF_UNICODETEXT`, `CF_TEXT` and `CF_OEMTEXT`, a file list as `CF_HDROP`, HTML with the `CF_HTML` header, `Rich Text Format` and `Xaml` with a terminator, a bitmap as `CF_DIB` (a BMP file loses its file header, other encodings are decoded to 32-bit pixels), other formats by their registered name. `SetData` accepts the shell's private formats (the drag image, `Performed DropEffect` and the like) as global memory, keeps them and offers them again. `GetDataHere`, advise connections and `TYMED_ISTREAM` rendering are not supported (they answer `E_NOTIMPL` or `OLE_E_ADVISENOTSUPPORTED`).
- `IDropSource` follows WPF's `OleDragSource`: `QueryContinueDrag` raises the preview and bubbling `QueryContinueDrag` events with the escape flag and the key states and returns `S_OK`, `DRAGDROP_S_DROP` or `DRAGDROP_S_CANCEL`; `GiveFeedback` raises the `GiveFeedback` events and returns `DRAGDROP_S_USEDEFAULTCURSORS` unless a handler handled the event, so the system shows the standard cursors (they are not set through `Mouse.OverrideCursor`). The result of `DoDragDrop` maps back to `DragDropEffects`; `DRAGDROP_S_CANCEL` returns `None`. When the system cannot start the drag the drag runs inside the process.
- The system `DoDragDrop` runs its own modal loop; the framework's nested dispatcher frame is not pushed, because the drag has ended when `DoDragDrop` returns.

What was not done on Windows: the shell drag image (`IDragSourceHelper`/`IDropTargetHelper`), `FileGroupDescriptor` virtual files, `Shell IDList Array`, `CF_METAFILEPICT`, `CF_ENHMETAFILE`, serialized .NET objects (`PersistentObject`), bitmaps as `BitmapSource` values (the data is delivered as bytes), and the optimized-move protocol (`Performed DropEffect` is stored but not used for the result). A drop target does not scroll the window while a drag is over its edge.

What was verified: the layout of `FORMATETC` and `STGMEDIUM` for the pointer sizes of x86, x64 and arm64, the format and effect mapping, text, file, HTML, RTF, XAML and bitmap conversion, the managed `IDataObject`, `IEnumFORMATETC`, `IDropTarget` and `IDropSource` driven through their own function tables in-process with a replaced memory service, and the reference counting. The `OleInitialize`, `RegisterDragDrop`, `DoDragDrop` and `ReleaseStgMedium` calls and the GDI bitmap read were compiled for Windows but never run on Windows, so the interaction with Explorer and other applications is unverified.

### macOS

The content view is an `NSDraggingDestination` that feeds the native drop pipeline and `DoDragDrop` starts an `NSDraggingSession`; see [macOS host](macos-host.md). The macOS destination reports the key states through the same internal `INativeDropKeyStates.SetNativeKeyStates` that the Windows drop target uses, and the macOS source reports progress through `EffectChanged`.

## Differences from WPF

- `DragDropEffects` validation messages are not localized.
- The standard drag cursors are the arrow and the no-drop cursor.
- The cursor is shown through `Mouse.OverrideCursor`; a drag that Windows runs shows the system cursors.
- A drag on Wayland runs through the compositor even between the windows of this application; QueryContinueDrag does not see key states or the pointer position there.
- `INativeDragProgress` (`RPF.Presentation`, additive RPF API) has two members with default implementations, `QueryContinueDrag` and `GiveFeedback`, for drag loops that the operating system runs.

Verified on Linux. Not verified on Windows or macOS.
