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
- **Paged documents.** The pages of `FlowDocumentPageViewer` and `FlowDocumentReader` (page and two page mode) hold one rich text box for each column, so the pointer
  reaches their text elements as in the scroll viewer. A route skips a visual that is no element (the container of a page), as WPF does, so
  clicks and requests for navigation reach the viewer. A viewer with no template gives its default page view the paginator before measuring it.
- **Fixed pages.** The pages of a `DocumentViewer` that shows a `FixedDocument` are reached: a `Hyperlink` in a `TextBlock` on a `FixedPage` hovers, clicks (`RequestNavigate`) and shows the hand cursor, and a `Path` or `Glyphs` with `FixedPage.NavigateUri` navigates on click. The miss was the shadow `DockPanel` of the viewer template, which lies over the scroll viewer: RPF let every element without children under the point take it, while in WPF a panel takes a point only where it draws its background (`Panel.HitsOwnBounds` is now `Background is not null`). The route of a press or release now names the deepest enabled element under the pointer (or the element below the viewer that holds the mouse), as WPF's mouse device does, so the handlers of the pseudo hyperlinks (`Path`, `Glyphs`, `Canvas`, `FixedPage`) run on the element and bubble to the viewer. A test that relied on an empty panel taking the pointer (`RemovingTheHostLeavesTheContentAndTheHost`) now gives its panel a transparent background.
- **Rich text box.** The press and release of a link of a rich text box go through the routed events only; a press that a `Hyperlink` holds (it has captured the mouse) starts no selection. The older click path of a rich text box without a view is gone, as WPF shows no document without `PART_ContentHost`.
- **Capture within.** `IsMouseCaptureWithin` is published on the content parents, the host and the visual ancestors of an element that holds the mouse.
- **Layout.** After a layout pass that ran work, the mouse device hit tests the last pointer position once (queued at input priority, one for many
  passes, only while the pointer is over an element of a window), so content that moves or appears under a still pointer takes the mouse over state.

## What does not work

- `RichTextBoxView.HostedElements` is empty, and `GetRectangles` returns one rectangle for each line of the element from the cluster layout.
- `IsStylusCaptureWithin` is not published for content elements; the stylus path has no capture code to share.

Verified on Linux. Not verified on Windows or macOS.
