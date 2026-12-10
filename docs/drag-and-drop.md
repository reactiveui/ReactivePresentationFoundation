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
- Drag source: `DoDragDrop` calls the system `DoDragDrop` with a managed `IDataObject` over the dragged data and a managed `IDropSource`. The data is rendered into global memory when a target asks (`GetData`): text is offered as `CF_UNICODETEXT`, `CF_TEXT` and `CF_OEMTEXT`, a file list as `CF_HDROP`, HTML with the `CF_HTML` header, `Rich Text Format` and `Xaml` with a terminator, a bitmap as `CF_DIB` (a BMP file loses its file header, other encodings are decoded to 32-bit pixels), other formats by their registered name. `SetData` follows WPF 11: it answers `DV_E_FORMATETC` for a missing format description and `E_POINTER` for a missing medium, stores any format as global memory (and offers it again) only while the data object is in the drag loop of the shell, that is once the drag image was given to the shell (RPF marks the data object with `InShellDragLoop` at that point, as WPF does), or for the formats of the drag helper (`DragContext`, `DragImageBits`, `DragSourceHelperFlags`, `DragWindow`, `DropDescription`, `InShellDragLoop`, `IsShowingLayered`, `IsShowingText`, `UsingDefaultDragImage`); any other call answers `E_NOTIMPL`. The managed `IDataObject.SetData` of a `DataObject` (the `System.Runtime.InteropServices.ComTypes` interface) follows the same rule and raises the `E_NOTIMPL` failure outside the drag loop. The managed `SetData` members of the wrapped system data object of a drop (the `System.Windows.IDataObject` ones, on `NativeDropDataObject`) hand the value to the data object of the source of the drag through `INativeDropData.SetData` (on Windows `OleDropData.SetData`, which writes global memory with `IDataObject::SetData`): text is sent as UTF-8, byte arrays and readable streams as they are, integers and `DragDropEffects` as 32-bit values (the effect formats `Performed DropEffect`, `Paste Succeeded` and `Logical Performed DropEffect`), other values are not forwarded, and a source that takes no data (every other platform, and a drop whose data object refuses the write) leaves the drag unchanged. The code of WPF 11 for this (System.Private.Windows.Core) was not available to compare, so the accepted values and the silent refusal are RPF choices that are not verified against WPF. `GetDataHere` and advise connections are not supported (they answer `E_NOTIMPL` or `OLE_E_ADVISENOTSUPPORTED`). The medium is chosen from what the target asks for: `TYMED_ISTREAM` is answered by a hand-written `IStream` (read, seek, stat, clone and `CopyTo`), `FileContents` is answered by file index (`lindex`) as a stream or global memory, `CF_ENHMETAFILE` as `TYMED_ENHMF` and `CF_METAFILEPICT` as `TYMED_MFPICT`.
- `IDropSource` follows WPF's `OleDragSource`: `QueryContinueDrag` raises the preview and bubbling `QueryContinueDrag` events with the escape flag and the key states and returns `S_OK`, `DRAGDROP_S_DROP` or `DRAGDROP_S_CANCEL`; `GiveFeedback` raises the `GiveFeedback` events and returns `DRAGDROP_S_USEDEFAULTCURSORS` unless a handler handled the event, so the system shows the standard cursors (they are not set through `Mouse.OverrideCursor`). The result of `DoDragDrop` maps back to `DragDropEffects`; `DRAGDROP_S_CANCEL` returns `None`. When the system cannot start the drag the drag runs inside the process.
- The system `DoDragDrop` runs its own modal loop; the framework's nested dispatcher frame is not pushed, because the drag has ended when `DoDragDrop` returns.

Optimized moves: when a target such as Explorer moves the data itself it reports `Performed DropEffect` (and `Paste Succeeded`) with `IDataObject::SetData` on the data object of the source. WPF 11 answers `E_NOTIMPL` to that unless the drag runs with a drag image (the drag loop marker), and does not use the value for the result of `DoDragDrop`; RPF does the same, so a source that sets no drag image sees the move reported by the result of the drag only (`DoDragDrop` returns `Move` and the source deletes its data, whether or not the target already did), and nothing is stored from the call. With a drag image the value is stored and offered again but is not used for the result. Targets treat `E_NOTIMPL` as "the source must do the delete".

Streams: a seekable `Stream` is rendered from its start (WPF saves a stream to global memory from position 0) and its position is restored; a stream that cannot seek is read from where it is. The stream is read when a target asks, as in WPF: a record for a stream is a placeholder that the managed data object renders in `GetData` (`DragRecordRenderers` and the `renderers` of `INativeDragDropBackend.BeginDrag`, an additive default interface method), so changes to the stream before the target asks are seen and a stream that is not asked for is never read; `FileContents` and `FileContents#N` streams are lazy in the same way. Backends that cannot answer on demand (macOS, Wayland, and the clipboard) get the records rendered when the drag starts, as before. Medium types: text, bitmaps and the other formats are offered as `TYMED_HGLOBAL`, `FileContents` by index as `TYMED_ISTREAM` and `TYMED_HGLOBAL`, `CF_ENHMETAFILE` as `TYMED_ENHMF` and `CF_METAFILEPICT` as `TYMED_MFPICT`; `GetDataHere` is not supported.

Serialized .NET objects are carried in the persistent object format of WPF 11 (see [clipboard formats](clipboard-formats.md)) as records of bytes in the dragged data, and read when a handler asks for a type. A .NET object that cannot be written for another process (not plain data, not serialized, JSON or a type that is written without `BinaryFormatter`) is a placeholder whose renderer raises `NotSupportedException` when a target asks: the managed data object answers `GetData` with the `COR_E_NOTSUPPORTED` result (`0x80131515`) and the object stays in the process. `DataObjectSerialization.IsUnsupported` and `Encode` (additive RPF API) tell and raise. A backend that cannot answer on demand drops such a record, as before. An object that implements `ISerializable` is such an object: it can only be written with `BinaryFormatter`, which the process switches turn off.

A drop target does not scroll the window while a drag is over its edge.

The shell formats:

- Virtual files: `FileGroupDescriptorW` (a count and 592-byte `FILEDESCRIPTORW` entries) with the contents as records `FileContents` (first file) and `FileContents#N` (file N, from 1); a `Stream` or `Stream[]` value of `FileContents` is stored in that way. A target asks `FileContents` by `lindex` as `TYMED_ISTREAM` or `TYMED_HGLOBAL`; the reader lists `FileContents#N` for the files that the descriptor names. Sources: `Shell IDList Array` (`CIDA`) is carried as bytes and delivered as a `MemoryStream`.
- Metafiles: `CF_ENHMETAFILE` is `EnhancedMetafile` (the bytes of the enhanced metafile) and `CF_METAFILEPICT` is `MetaFilePict`, encoded for the host as three little-endian 32-bit integers (mapping mode, width, height) followed by the metafile bits. Both are delivered to handlers as a `MemoryStream`.
- Bitmaps: a bitmap is offered as `CF_DIBV5` (32-bit bottom-up with channel masks and straight alpha), `CF_DIB`, `PNG` and the encoded bytes; the reader prefers `CF_DIBV5`, `PNG`, `CF_DIB`, `CF_BITMAP`. Dropped bitmaps are delivered as a `BitmapSource` (as in WPF) where earlier versions delivered bytes; this also changes the type on Wayland, where the dropped image is decoded in the same way.
- Shell drag image: the shell's `IDragSourceHelper::InitializeFromBitmap` is called on the source and `IDropTargetHelper` `DragEnter`, `DragOver`, `DragLeave` and `Drop` on each registered window, with the screen point and the effect the handlers chose. WPF has no public drag image API, so a source passes the image as an RPF-only additive record: a record named `RPF.DragImage` (four little-endian 32-bit integers width, height, offset X, offset Y, then width x height 32-bit premultiplied BGRA pixels). It is removed from the data before the drag and is never offered to targets; the other platforms drop it.

What was verified: the shell format layouts, the delivery of `FileContents` by index and of metafiles, the shell helper calls in order with a replaced helper, the layout of `FORMATETC` and `STGMEDIUM` for the pointer sizes of x86, x64 and arm64, the format and effect mapping, text, file, HTML, RTF, XAML and bitmap conversion, the managed `IDataObject`, `IEnumFORMATETC`, `IDropTarget` and `IDropSource` driven through their own function tables in-process with a replaced memory service, and the reference counting. The `OleInitialize`, `RegisterDragDrop`, `DoDragDrop` and `ReleaseStgMedium` calls and the GDI bitmap read were compiled for Windows but never run on Windows, so the interaction with Explorer and other applications is unverified.

### macOS

The content view is an `NSDraggingDestination` that feeds the native drop pipeline and `DoDragDrop` starts an `NSDraggingSession`; see [macOS host](macos-host.md). The macOS destination reports the key states through the same internal `INativeDropKeyStates.SetNativeKeyStates` that the Windows drop target uses, and the macOS source reports progress through `EffectChanged`.

## Differences from WPF

- `DragDropEffects` validation messages are not localized.
- The standard drag cursors are the arrow and the no-drop cursor.
- The cursor is shown through `Mouse.OverrideCursor`; a drag that Windows runs shows the system cursors.
- A drag on Wayland runs through the compositor even between the windows of this application; QueryContinueDrag does not see key states or the pointer position there.
- `INativeDragProgress` (`RPF.Presentation`, additive RPF API) has two members with default implementations, `QueryContinueDrag` and `GiveFeedback`, for drag loops that the operating system runs.

Verified on Linux. Not verified on Windows or macOS.
