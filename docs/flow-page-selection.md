# Text selection in paginated flow viewers

`FlowDocumentPageViewer`, the page modes of `FlowDocumentReader` (Page and TwoPage) and a `FlowDocument` that a `DocumentViewer` shows select, copy and find text, as `FlowDocumentScrollViewer` does.

## What works

* **One selection for the document.** `FlowDocumentPageViewer.Selection` is the live selection of the document: the same `TextSelection` object each time, and the one every page view of the document draws. Code that changes it (`Select`, the find tool bar, annotations, the UI Automation text pattern) changes what the pages show. `Selection` is null while no flow document is shown.
* **Drawing.** Each column of a page is a clipped view of the laid out document. The column views draw the part of the shared selection that lies in their range with `SelectionBrush` and `SelectionOpacity`. The selection is drawn while the viewer has keyboard focus, and without it when `IsInactiveSelectionHighlightEnabled` is true; `IsSelectionActive` follows the focus. The viewer shows no caret. A change of the selection draws again only the columns whose range holds the old or the new selection.
* **Mouse.** A press puts the anchor, a drag selects across columns, paragraphs and the shown pages (the mouse is captured, so the drag goes on outside the viewer and selects to the nearest column), a double click selects a word, a triple click a paragraph (a drag after them extends by words or paragraphs), and Shift+click extends from the anchor. A press on a hyperlink starts no selection.
* **Keyboard.** The shared editing commands run on the selection: Shift with the arrow keys, Home, End, Page Up and Page Down, Ctrl+Shift with the arrows (word and paragraph), Ctrl+Shift+Home and End, and Ctrl+A. The caret movement commands do nothing, as in a read-only box without a caret. The page of the moving end is brought into view when it is not shown.
* **Copy.** `ApplicationCommands.Copy` is enabled with a selection and writes the formats that a `RichTextBox` writes (plain text, rich text, XAML).
* **Find.** The find tool bar selects its match through the same selection and brings its page into view; the `DocumentViewer` find tool bar does the same for a flow document.
* **Annotations and automation.** `AnnotationHelper.CreateHighlightForSelection` and the other selection commands read the shared selection. The text pattern (`GetSelection`, `Select`) of a page viewer, of a reader in a page mode and of a `DocumentViewer` that shows a flow document uses it.
* **Reader.** `FlowDocumentReader.Selection` is the selection of the visible viewer in every viewing mode, and a change of the viewing mode keeps the selected range. The reader passes `SelectionBrush`, `SelectionOpacity` and `IsInactiveSelectionHighlightEnabled` to the viewers it composes.
* **Printing.** The selection is hidden while a page viewer prints.

## What does not work

* A drag past the edge does not turn the page. WPF turns no page either in `FlowDocumentPageViewer`; it scrolls only a scroll viewer that holds the pages, and the `DocumentViewer` of RPF does not scroll while dragging a selection.
* The caret is not shown and the caret movement commands are disabled. WPF shows no caret in these viewers unless `IsReadOnlyCaretVisible` is set on a text box, which the viewers do not have.
* `FlowDocumentPageViewer` has no `IsSelectionEnabled` property, as in WPF.
* The selection brush of a `DocumentViewer` is the system highlight at the default opacity; `DocumentViewer` has no selection brush properties.

Verified on Linux. Not verified on Windows or macOS.
