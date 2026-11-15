# InkCanvas

Behaviour ported from dotnet/wpf v11.0.0 `InkCanvas.cs`, `MS/Internal/Ink/ClipboardProcessor.cs` and `System/Windows/Ink/Events.cs`.

## What works

- Class defaults: clipping and focus on, no focus visual, default style with the window background, no flick or tap or touch feedback, and the 350 by 250 minimum size while the width or height is automatic.
- Selection: `Select` switches to the select mode and silently drops strokes that are not in `Strokes` and elements that are not descendants; handlers of `SelectionChanging` can replace the selection and the result is validated; replacing `Strokes` clears the selected strokes and keeps the selected elements.
- Clipboard: `CopySelection`, `CutSelection`, `Paste`, `CanPaste` and `PreferredPasteFormats` use the clipboard backend. Copy writes ink serialized format; RPF cannot write that format yet (`StrokeCollection.Save` throws), so the strokes are also kept in the process under a private format and can be pasted back by the process that copied them, not by another process. Paste tries `PreferredPasteFormats` in order (default: ink serialized format only) and reads ink, text (a wrapping `TextBox`) and XAML (an `InkCanvas` is taken apart into strokes and children). Pasted content is selected only in the select mode and is placed with its top left corner at the point.
- Commands: Cut (Shift+Delete), Copy (Ctrl+Insert), Paste (Shift+Insert), Delete, SelectAll (Ctrl+A, select mode only) and the internal Deselect (Escape).
- Events: `InkCanvasStrokeCollectedEventArgs` and `InkCanvasGestureEventArgs` carry their routed event and invoke typed handlers; the protected `OnSelection*` raisers reject null.
- Cursor: a handled cursor query is answered only when `ForceCursor` is set.
- Gesture flow follows WPF: a stroke recognised as no gesture is collected, a gesture handler that throws still adds the stroke.
- Thread affinity: the public members that verify access in WPF do so.

## What does not

- Selected elements are not copied: RPF has no object graph serializer (`XamlWriter.Save(object)`), so XAML is pasted but never copied and `CutSelection` leaves selected elements alone.
- Mouse input only: the stylus and touch plug-in model, `DynamicRenderer`, the editing coordinator and the inverted tip are not implemented, so `ActiveEditingMode` follows `EditingMode`.
- The visual tree is not WPF's (no template with an `AdornerDecorator`), the selection adorner is drawn by an overlay.
- `GestureRecognizer` reports unavailable on every platform (WPF: Windows only, with the Tablet PC components); `GetEnabledGestures` and `SetEnabledGestures` do not throw when it is unavailable.

Verified on Linux. Not verified on Windows or macOS.
