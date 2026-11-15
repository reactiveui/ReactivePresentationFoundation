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
