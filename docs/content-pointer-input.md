# Pointer input for content elements

A pointer over text reaches the content elements of the text, as in WPF: the inline under the pointer, its parents up to the text host, and
the visual elements above the host.

## What works

- **Hit testing.** `UIElement.InputHitTest` asks an enabled `IContentHost` under the point for the content at the point
  (`IContentHost.InputHitTest`, with the point translated to the host). `TextBlock` answers with the innermost inline (a `Run` inside a
  `Hyperlink`, for example), and the view of a `RichTextBox` (`RichTextBoxView`, which now implements `IContentHost`) answers with the text
  element of the cluster under the point. `FlowDocumentScrollViewer` shows its document in a `RichTextBox`, so it works the same way. A host
  with no current layout cannot answer: the hit test completes the layout (`UpdateLayout`) once and asks again, as WPF runs layout before input.
  A disabled host is not asked, and returns itself.
- **Mouse over state.** `Mouse.DirectlyOver` is the content element under the pointer. `IsMouseDirectlyOver` is set on it and `IsMouseOver` on it
  and on every element above it: the content parents (inline, span, hyperlink), then the text host and its visual ancestors. `MouseEnter` is
  raised outermost first and `MouseLeave` deepest first, each on the element it is about.
- **Capture.** While a content element holds the mouse (a pressed `Hyperlink`) mouse events go to it, and the pointer is over it only while
  the pointer is inside it, so a release away from a link does not click it. Ending a capture asks the elements under the pointer again
  (`MouseDevice.Synchronize`, which was empty), so the content under a stationary pointer takes its mouse over state.
- **Removal.** Removing the content under the pointer from a `TextBlock`, or the host from the visual tree, raises `MouseLeave` on what is no
  longer in the tree and moves the pointer to the element found again at its last position.
- **Leaving the window.** `WindowPointerRouter.PointerLeft(root)` (an RPF addition, called by the platform window when the pointer leaves, is cancelled, the window deactivates or the pointer is over
  nothing that takes pointer input) ends the mouse over state of the elements of the window and raises `MouseLeave` on them.
- **Routed events.** Mouse button, move and wheel events are raised with the content element as the source and route up through its parents
  into the host and the visual tree. `Hyperlink` clicks through a real press and release (`Click`, `RequestNavigate`, `Command`). In a
  `RichTextBox` the click needs a read-only box or the Control key, as in WPF (`Hyperlink.IsEditable`).
- **Cursor.** `QueryCursor` is raised on the content element, so `FrameworkContentElement.Cursor` and `ForceCursor` are honoured, including
  the hand cursor of the Aero2 `Hyperlink` style. A change of `Cursor` or `ForceCursor` of the content under the pointer updates the cursor
  (the properties of `FrameworkContentElement` now have the changed callback of `FrameworkElement`). `WindowCursorRouter.UpdateCursor` has an
  overload with the pointer position that finds the content under the pointer.
- **Platform windows.** `WindowInputDispatcher` makes a text host the pointer target when the pointer is over content and no focusable or
  button ancestor takes the input, so hovering a link in plain text works; wheel turns over text have the content as their source.

## What does not work

- `FlowDocumentPageViewer`, `FlowDocumentReader` and `DocumentPageView` show pages the paginator draws; those pages are not content hosts yet, so
  the pointer reaches the viewer and not the text elements of a page.
- `RichTextBoxView.HostedElements` is empty, and `GetRectangles` returns one rectangle for each line of the element from the cluster layout.
- The mouse device does not re-hit-test on its own when layout moves content under a still pointer: it re-tests after a capture ends, after
  a text host loses an inline and after a visual parent changes, and otherwise on the next pointer message.
- A `RichTextBox` that has no template (so no view) keeps its older click path for hyperlinks, which does not route events to the link.
- `IsMouseCaptureWithin` is not published for the ancestors of a content element that holds the mouse.

Verified on Linux. Not verified on Windows or macOS.
