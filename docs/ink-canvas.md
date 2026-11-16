# InkCanvas

Behaviour ported from dotnet/wpf v11.0.0 `InkCanvas.cs`, `MS/Internal/Ink/ClipboardProcessor.cs` and `System/Windows/Ink/Events.cs`.

## What works

- Class defaults: clipping and focus on, no focus visual, default style with the window background, no flick or tap or touch feedback, and the 350 by 250 minimum size while the width or height is automatic.
- Selection: `Select` switches to the select mode and silently drops strokes that are not in `Strokes` and elements that are not descendants; handlers of `SelectionChanging` can replace the selection and the result is validated; replacing `Strokes` clears the selected strokes and keeps the selected elements.
- Clipboard: `CopySelection`, `CutSelection`, `Paste`, `CanPaste` and `PreferredPasteFormats` use the clipboard backend. Copy writes the strokes in the Ink Serialized Format (a `MemoryStream` under `StrokeCollection.InkSerializedFormat`, see ink-serialized-format.md), so another process can paste them, and writes the selected elements as XAML. Paste tries `PreferredPasteFormats` in order (default: ink serialized format only) and reads ink, text (a wrapping `TextBox`) and XAML (an `InkCanvas` is taken apart into strokes and children). Pasted content is selected only in the select mode and is placed with its top left corner at the point.
- Commands: Cut (Shift+Delete), Copy (Ctrl+Insert), Paste (Shift+Insert), Delete, SelectAll (Ctrl+A, select mode only) and the internal Deselect (Escape).
- Events: `InkCanvasStrokeCollectedEventArgs` and `InkCanvasGestureEventArgs` carry their routed event and invoke typed handlers; the protected `OnSelection*` raisers reject null.
- Cursor: a handled cursor query is answered only when `ForceCursor` is set.
- Gesture flow follows WPF: a stroke recognised as no gesture is collected, a gesture handler that throws still adds the stroke.
- Thread affinity: the public members that verify access in WPF do so.

## What does not

- XAML copy: `XamlWriter.Save` leaves out the children of a panel and an `InkCanvas`, and writes `InkCanvas` properties that cannot be read back, so the wrapper `InkCanvas` element is assembled as text around the `XamlWriter.Save` output of each cloned element. Elements that `XamlWriter.Save` cannot write, or that the loader cannot read back, stop the XAML copy. The XAML holds no strokes; they travel as ink serialized format. `CutSelection` removes the selected elements.
- Mouse input only: the stylus and touch plug-in model, `DynamicRenderer`, the editing coordinator and the inverted tip are not implemented, so `ActiveEditingMode` follows `EditingMode`.
- The visual tree is not WPF's (no template with an `AdornerDecorator`), the selection adorner is drawn by an overlay.
- `GestureRecognizer` reports unavailable on every platform (WPF: Windows only, with the Tablet PC components); `GetEnabledGestures` and `SetEnabledGestures` do not throw when it is unavailable.

Verified on Linux. Not verified on Windows or macOS.
