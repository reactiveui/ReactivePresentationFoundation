# macOS host: size limits, edge resize, input language, drag and drop

The Cocoa host lives in `src/RPF.Platform/Platforms/macos`. This page covers four services it provides next to the window, clipboard, dialog and text input services. None of the Cocoa code runs on the machines these changes were written on: it compiles against the macOS binding reference (`Microsoft.macOS`), and every part that needs no operating system is a plain type under `Platforms/macos-keys` with unit tests in `tests/RPF.Platform.Tests` that run on Linux.

## Size limits

`Window.MinWidth`, `MinHeight`, `MaxWidth` and `MaxHeight` reach the host through `INativeWindowSizeConstraintsBackend`, as they do on Windows and Wayland: when the window is created and whenever one of them changes. The host sets `NSWindow.MinSize` and `MaxSize`. These limit the whole frame including the title bar, which matches WPF where the limits are outer sizes. `MacSizeLimits` converts the values: no minimum for negative, NaN or infinite values, no maximum for infinity (AppKit's default of `float.MaxValue`), and a maximum below the minimum is raised to the minimum. A window that is outside new limits is resized at once, keeping its top left corner; a zoomed or minimised window is left alone.

## Edge resize of windows without a border

`MacWindowStyle` decides the style mask. A window with `WindowStyle.None` is borderless and gets `NSWindowStyleMaskResizable` when `ResizeMode` is `CanResize` or `CanResizeWithGrip`, so AppKit resizes it natively at its edges. `ResizeMode.NoResize` and `CanMinimize` clear the resizable mask for every window, titled or not; only `NoResize` also clears the miniaturizable mask.

AppKit's own edge zone is a few points wide and cannot be configured, and AppKit has no call that starts a resize. For `WindowChrome.ResizeBorderThickness` the framework therefore hit tests the chrome itself (as it does on Windows and Wayland) and the host implements `INativeWindowEdgeResizeBackend`: `BeginResize` records the grabbed edge or corner and the pointer position, the following left-drag events move the edges (`MacEdgeResize` computes the frame, honouring the size limits and keeping the opposite edge fixed) and the button release ends the drag. While the drag runs the pointer events do not reach the content.

## Input language

The host implements `INativeInputLanguageBackend`, so `InputLanguageManager` gets a source on macOS:

- `CurrentInputLanguage` reads `TISCopyCurrentKeyboardInputSource` and `kTISPropertyInputSourceLanguages`.
- `AvailableInputLanguages` lists the enabled, selectable keyboard input sources (`TISCreateInputSourceList` without installed-only sources, category `kTISCategoryKeyboardInputSource`).
- Setting `CurrentInputLanguage` selects the first enabled source of exactly that culture, else of the same language, with `TISSelectInputSource`; it keeps the current source when none matches.
- `InputLanguageChanged` follows the distributed notifications `kTISNotifySelectedKeyboardInputSourceChanged` and `kTISNotifyEnabledKeyboardInputSourcesChanged`, which are observed only while the manager listens.

`MacInputLanguages` maps language tags to cultures: the first tag the system knows decides (`en` becomes `en-US`, `zh-Hans` becomes a Chinese culture, `pt_BR` is read as `pt-BR`), shorter tags are tried when the whole tag is unknown, and the list holds each culture once in the order of the sources. A host that runs with invariant globalization knows no cultures other than the invariant one and reports the culture of the process.

## Drop target

The content view is the `NSDraggingDestination`. It registers `public.file-url`, `public.utf8-plain-text`, `public.html`, `public.rtf`, `public.tiff` and `public.png`, and the private packet type the clipboard uses, so a drag between host windows keeps every format. `draggingEntered:`, `draggingUpdated:`, `draggingExited:`, `prepareForDragOperation:` and `performDragOperation:` feed the same native drop pipeline as the Wayland backend (`INativeDragDropBackend`, `NativeDropTarget`):

- The formats are `FileDrop` (paths separated by line feeds, from the file URLs), `UnicodeText`, `HTML Format`, `Rich Text Format` and `Bitmap` (PNG; TIFF is converted), read from the drag pasteboard when asked for. A packet of the host, when present, replaces them.
- `NSDragOperation` maps to `DragDropEffects` (copy, move, link; the generic operation allows copy and move; delete counts as move), and the answer of the window becomes one operation the source allows, move before copy before link, the generic operation when the source offers nothing else.
- The modifier keys and mouse buttons are read with each callback and handed to the window (`INativeDropKeyStates`), because the keyboard state of the window is not updated while a drag runs. Shift, Control and Option become `ShiftKey`, `ControlKey` and `AltKey`; the Command key has no counterpart. AppKit already narrows the source operation mask with the modifier keys.

## Drag source

`DoDragDrop` runs `beginDraggingSessionWithItems:event:source:` with the press that started it. The pasteboard holds one item with the data of the framework data object (text, HTML, rich text, PNG bitmaps, other formats under their own name, and the private packet with every record), and one file URL item for each file, so Finder and other applications accept dropped files. `MacDraggingSource` answers `draggingSession:sourceOperationMaskForDraggingContext:` with the allowed effects, raises `QueryContinueDrag` and `GiveFeedback` from `draggingSession:movedToPoint:`, and completes `DoDragDrop` from `draggingSession:endedAtPoint:operation:` with the effect of the operation, or with no effect when the operation is none.

What has no equivalent:

- AppKit owns the cursor and the drag image during a drag; the cursor set in a `GiveFeedback` handler is ignored. The effect passed to `GiveFeedback` is the set of allowed effects, since AppKit does not tell the source what the destination would do.
- A drag session cannot be stopped from the source. When `QueryContinueDrag` answers cancel, the source offers no operation from then on, so destinations refuse the drop, and the drag ends as cancelled when the user releases the button.
- The image that follows the pointer is the icon of the file or a generic document image, not a rendering of the dragged element.

## Dock tile and dock menu

The taskbar item of a window is drawn on the dock tile and the jump list is the dock menu: see [shell integration](shell-integration.md). The pure rules (bar geometry, stripes, badge text, menu layout and the rejection of items) are plain types under `Platforms/macos-keys` with tests in `tests/RPF.Platform.Tests`; the Cocoa part (`MacDockTileView`, `MacDockTileController`, `MacApplicationDelegate`, `MacDockMenuBuilder`) was never run on a Mac.

## Not verified

The Cocoa parts were never run: they compile against the macOS reference only, and which AppKit events arrive during a drag session, the behaviour of borderless windows with the resizable mask, the edge zone width and the timing of the input source notifications are as documented by Apple and not observed.

Verified on Linux. Not verified on Windows or macOS.
