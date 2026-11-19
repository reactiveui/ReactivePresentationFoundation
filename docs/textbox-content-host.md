# TextBox content host

`System.Windows.Controls.TextBox` can show its text inside its control template, as in WPF.

## Behavior

- When the applied template has a part named `PART_ContentHost`, the text box looks at its type:
  - a `ScrollViewer` receives the text view as its `Content`,
  - a `Decorator` receives it as its `Child`,
  - any other element means no view is hosted.
- With a hosted view the text box draws no background, border, text, selection or caret itself. The template provides the chrome, and the view (an internal element) draws the lines, the selection and the caret in its own coordinate space. The view measures to the widest line plus one pixel for the caret, and to the height of the lines.
- The template is applied during measure, so a template on a text box takes effect without a call to `ApplyTemplate`.
- With a `ScrollViewer` host, `HorizontalOffset`, `VerticalOffset`, `ScrollToHorizontalOffset`, `ScrollToVerticalOffset`, `ScrollToHome`, `LineUp` and the other scroll methods read and drive that scroll viewer. `ViewportWidth` and `ViewportHeight` are its viewport. The host receives the scroll bar visibilities of the text box (`HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility`) as current values, and is made non-focusable.
- Pointer input, `GetCharacterIndexFromPoint`, `GetRectFromCharacterIndex`, `GetFirstVisibleLineIndex` and the caret work in the coordinates of the view, converted from and to the coordinates of the text box.
- Removing or replacing the template drops the view, and the text box draws and measures itself again.
- A text box without a template, or with a template that has no content host part, behaves exactly as before.

## Deviations from WPF

- RPF keeps drawing text in the control when a template has no `PART_ContentHost`. WPF shows no text in that case. `DatePickerTextBox` relies on this: its template is an overlay for the watermark.
- `MinLines` and `MaxLines` are not applied to a text box that hosts its view.
- Padding is not applied to a hosted view; a template that wants padding adds it around the host.
- The text view is not an `IScrollInfo`: the hosting `ScrollViewer` scrolls it as ordinary content, so the caret is not scrolled into view while typing.
- Scroll bar visibilities are copied to a hosting `ScrollViewer` with `SetCurrentValue`, so a template that binds them itself keeps its binding.

## RichTextBox

`System.Windows.Controls.RichTextBox` shows its document inside `PART_ContentHost` in the same way, and the Aero2 theme style gives it that part. The differences:

- The view (`RichTextBoxView`, an internal element) implements `IScrollInfo`, as the render scope of WPF does. The scroll viewer of the host has `CanContentScroll` set, measures the view with the size of its viewport and scrolls it by calling `SetVerticalOffset` and the other members. The document therefore wraps at the width of the viewport, whatever the scroll bar visibility. The offsets stay in the rich text box: `HorizontalOffset`, `VerticalOffset`, `ExtentWidth`, `ExtentHeight`, `ViewportWidth` and `ViewportHeight` of the rich text box report those of the view.
- The view draws the text, the selection, the carets and the drag-and-drop caret, and it holds the embedded visuals of the document as its children. Layout, hit testing (`HitTestPosition`, `GetPositionFromPoint`), `GetCharacterRect`, pointer input and the pointer geometry of text pointers convert between the coordinates of the rich text box and of the view.
- The scroll bars are those of the scroll viewer of the template. The rich text box no longer draws gutters, and a press on a scroll bar is handled by the scroll bar.
- A rich text box without a template, or with a template that has no `PART_ContentHost` of a scroll viewer or a decorator, shows no document and measures to its template.
- Not done: input method composition is not shown by the rich text box (it was not before either); there is no `FlowDocumentView`, the view lays out the document itself.

Verified on Linux. Not verified on Windows or macOS.
