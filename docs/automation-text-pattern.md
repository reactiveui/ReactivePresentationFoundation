# UI Automation text pattern of text controls

Verified on Linux. Not verified on Windows or macOS.

`TextBox`, `RichTextBox`, `PasswordBox`, `TextBlock` and the flow document viewers expose `ITextProvider` through their automation peers. The pattern is
one adaptor over a flat string: a range is a pair of offsets into the text of the control, and each control gives the adaptor a small surface
(`src/RPF.PresentationFramework/Automation/Internal/IFlowTextSurface.cs`) for its selection, geometry, lines and formatting.

| Control | Surface | Text | Offsets |
| --- | --- | --- | --- |
| `TextBox` | `TextBoxTextSurface` | `Text` | characters of `Text` |
| `RichTextBox` | `RichTextBoxTextSurface` | plain text of the document without the paragraph end that closes it (paragraphs end with `\r\n`) | the UTF-16 offsets of `TextPointer` |
| `FlowDocumentScrollViewer` | `RichTextBoxTextSurface` over the host of the viewer | as `RichTextBox` | as `RichTextBox` |
| `FlowDocumentPageViewer`, `DocumentViewer` over a flow document | `DocumentTextSurface` | as `RichTextBox` | as `RichTextBox` |
| `TextBlock` | `TextBlockTextSurface` | the text of the content | as `RichTextBox` |
| `PasswordBox` | `PasswordTextSurface` | `PasswordChar` once for each character of the password | characters |

The range code shares the unit movement with the fixed document adaptor (`TextStopMovement`, `FixedTextBoundaries`, `FixedTextContainer.IsWordStart`).

## What works

* `ITextProvider`: `DocumentRange`, `SupportedTextSelection` (`Single`, `None` for a `TextBlock`), `GetSelection`, `GetVisibleRanges`, `RangeFromPoint`, `RangeFromChild`.
* `ITextRangeProvider`: `Clone`, `Compare`, `CompareEndpoints`, `ExpandToEnclosingUnit`, `FindText`, `FindAttribute`, `GetAttributeValue`, `GetBoundingRectangles`,
  `GetEnclosingElement`, `GetText`, `Move`, `MoveEndpointByUnit`, `MoveEndpointByRange`, `Select`, `ScrollIntoView`, `GetChildren`; `AddToSelection` and
  `RemoveFromSelection` throw `InvalidOperationException` as in WPF.
* Units: character (a surrogate pair, a combining sequence and `\r\n` are one character), format (a stretch of text with one formatting source), word, line (a visual
  line of the layout; a control without a valid layout falls back to paragraphs), paragraph (ends at a line break), page and document (both the whole text).
* Attributes, with `TextPattern.MixedAttributeValue` for a range with different values and `AutomationElement.NotSupportedValue` for an attribute that WPF does not answer
  (for example tabs): animation style, background colour, bullet style, capitalisation, culture, font name, font size (points), font weight (OpenType), foreground colour,
  horizontal alignment, first line indentation, leading and trailing indentation, hidden, italic, read-only, subscript, superscript, the four margins, outline styles,
  overline, strikethrough and underline colour and style, and flow direction. The value comes from the text properties of the element that holds the text (the `Run`, or the
  control itself for a `TextBox`, a `TextBlock` and a `PasswordBox`). A range of several runs gives the value when all runs agree.
* Events: `TextPatternOnTextChanged` is raised when `TextBoxBase.OnTextChanged` or the password changes, `TextPatternOnTextSelectionChanged` when `TextBoxBase.OnSelectionChanged`
  or the selection of a `PasswordBox` changes. They are raised for the peer that already exists (the controls call `PeekAutomationPeer`). The text pattern of a `TextBlock` and of a
  `FlowDocument` that a paginated viewer shows raises `TextPatternOnTextChanged` as soon as the pattern was asked for: it follows `TextBlock` text changes and `FlowDocument.Changed`,
  holds its peer weakly and stops when the peer is gone. A document that a rich text box shows reports through that box, so the pattern does not raise a second event.
* `ActiveTextPositionChanged`: `TextAutomationPeer.RaiseActiveTextPositionChangedEvent` and `ContentTextAutomationPeer.RaiseActiveTextPositionChangedEvent` hand a client an
  `ActiveTextPositionChangedEventArgs` with the range between the two positions, as WPF does: a missing position stands for the start or the end of the text, and two missing
  positions, or a position of another text container, give no range, which stands for the whole text. The peer observers get the plain event as before.
* `GetChildren`, `RangeFromChild` and `GetEnclosingElement` use the elements of the text that have a peer (`Hyperlink`, `Table`, `TableCell`, a `UIElement` inside an
  `InlineUIContainer` or `BlockUIContainer`).
* Scroll pattern: `TextBox`, `RichTextBox`, `PasswordBox` (through the scroll viewer of the template) and `ItemsControl`, `ListBox`, `ListView`, `Selector`, `ComboBox`,
  `TabControl`, `TreeView`, `TreeViewItem` (through the scroll viewer that holds the items panel). The scroll peer reports its events through the peer of the control.

## Deviations from WPF

* `TextBlockAutomationPeer` exposes the text pattern (selection `None`, `GetSelection` throws). WPF does not give a text block a text pattern; this is additive.
* `PasswordBox`: the text is only the password character, so a range never reveals the password. The rectangles are those of the masked characters (see "Pages and the mask" below).
* The pages of `FlowDocumentPageViewer` and of `FlowDocumentReader` in a page mode have geometry (see "Pages and the mask" below). `FlowDocumentReader` has no text pattern of its own, as in WPF; the document peer below it does.
* `FlowDocumentScrollViewerAutomationPeer` exposes the pattern itself over the editor that hosts the (cloned) document, and is the enclosing element, as WPF.
* The bullet style is the marker style of the list that holds the text, and none outside a list. WPF reads the default marker style of the element, and so reports a filled
  round bullet for any text.
* Underline, strikethrough and overline also come from the elements that decorate the text (`Underline`, `Span` with `TextDecorations`), because RPF does not inherit
  `TextDecorations` down to the run.
* Word boundaries are those of `TextEditorWordBreaker`, the port of the word breaker of WPF (`SelectionWordBreaker`), for flow text and fixed text alike: an apostrophe inside a word does not end it, and a run of white space belongs to the word before it.
* An empty range has no bounding rectangles, as in WPF. The rectangles are clipped to the area of the control, not to the clips of every ancestor.

## Pages and the mask

A page of a flow document viewer is a canvas with one clipped rich text box for each column; each box lays out the whole document and shows the part of it that its column holds
(`HighlightRangeStart`, `HighlightRangeEnd`, `HighlightOffset`, as `Annotations/Anchoring/FlowPageText` reads them). For `FlowDocumentPageViewer` and `FlowDocumentReader` in a page
mode `DocumentTextSurface` therefore answers from the boxes of the pages that are shown (`FlowPageGeometry`):

* `GetBoundingRectangles` and the rectangle of a line come from the character rectangles of the box that holds the offset, moved to the coordinates of the viewer and then to the screen.
  Text of a page that is not shown has no rectangles.
* `RangeFromPoint` takes the box of the column under the point and its hit test; a point outside every column of the shown pages throws `ArgumentException`.
* The line unit is the visual line of the box (the last line of a column ends where the column ends); `GetVisibleRanges` is the range of text of the shown pages.
* `ScrollIntoView` goes to the page that holds the start of the range when no shown page holds it (`GoToPage`, for a reader through its page viewer); a range that is shown stays.

A `PasswordBox` answers from the mask: the rectangle of a stretch is the width of the mask characters in front of it and of the stretch, moved by the horizontal scroll offset, one line high;
`RangeFromPoint` uses the hit test of the box; `GetVisibleRanges` is the stretch of the mask that is inside the area of the mask. `ScrollIntoView` moves the mask only as far as the caret
allows, because the box always keeps its caret in view (a deviation: WPF scrolls the text box view freely).

The rectangles of a page follow the scale at which the viewer shows the page. The mask of a `PasswordBox` is only in part in view when the template of the box has a scroll viewer as content host (`PART_ContentHost`); without a template the box is as wide as its mask, and the whole mask is in view.

## Synchronized input

`UIElementAutomationPeer`, `ContentElementAutomationPeer` and `UIElement3DAutomationPeer` give the `SynchronizedInput` pattern, an adaptor over `StartListeningSynchronizedInput` and
`CancelSynchronizedInput` of `UIElement`, `ContentElement` and `UIElement3D`. `StartListening` throws `ArgumentException` for an input type that is not one of the six listed ones and
`InvalidOperationException` while another element listens. While the input manager listens, `RoutedEventRouteEntry` adds, for each element of the route of an event that the
listened input maps to, a handler before the class and instance handlers (the element had the opportunity) and one after them that also sees handled events (the element handled
the input); an element that is not the listening one adds the handler of its templated parent (`FrameworkElement`) or of its logical parent when that is not its visual parent.
`InputManager` discards a key, text or mouse button input of another type, ends after the awaited input and raises `InputReachedTarget` (the listening element handled it),
`InputReachedOtherElement` (it did not) or `InputDiscarded`; a key down ends after the text input that follows it, once input has been processed (at the background priority). RPF routes the left and right button events after the generic mouse down and up, so a mouse type also awaits its button event, and its end is reported at the background priority too (a deviation from WPF, where the button event is raised from within the generic one). Nothing is
added to the route while nobody listens.

## Patterns of the automation peers

The table lists the patterns in which the effective `GetPattern` set of the peer (following `base.GetPattern`) of WPF 11.0.0 differs from the one of RPF before this change, and what RPF has now.
All other peers have the same set. Every element peer lists `SynchronizedInput` as WPF does (`RadioButtonAutomationPeer` falls back to the base for it only). The peers of the ribbon call the base in the same places as in WPF; that was read in their sources and is not covered by a test of this change.

| Peer | Pattern | WPF | RPF before | RPF now |
| --- | --- | --- | --- | --- |
| `TextBoxAutomationPeer` | Text | yes | no | yes |
| `TextBoxAutomationPeer` | Scroll | yes | no | yes (template scroll viewer) |
| `RichTextBoxAutomationPeer` | Text | yes | no | yes |
| `RichTextBoxAutomationPeer` | Scroll | yes | no | yes (template scroll viewer) |
| `PasswordBoxAutomationPeer` | Text | yes | no | yes (masked) |
| `PasswordBoxAutomationPeer` | Scroll | yes | no | yes (template scroll viewer) |
| `TextBlockAutomationPeer` | Text | no | no | yes (additive) |
| `DocumentAutomationPeer` (flow document) | Text | yes | no | yes |
| `DocumentViewerBaseAutomationPeer`, `FlowDocumentPageViewerAutomationPeer` | Text | yes | fixed documents only | yes |
| `FlowDocumentScrollViewerAutomationPeer` | Text | yes | no | yes |
| `ItemsControlAutomationPeer` and `SelectorAutomationPeer`, `ListBoxAutomationPeer`, `ListViewAutomationPeer`, `TabControlAutomationPeer`, `TreeViewAutomationPeer`, `TreeViewItemAutomationPeer`, `ComboBoxAutomationPeer` | Scroll | yes | no | yes |
| `RibbonApplicationMenuAutomationPeer`, `RibbonComboBoxAutomationPeer`, `RibbonContextMenuAutomationPeer`, `RibbonControlGroupAutomationPeer`, `RibbonGalleryAutomationPeer`, `RibbonGalleryCategoryAutomationPeer`, `RibbonMenuButtonAutomationPeer`, `RibbonMenuItemAutomationPeer`, `RibbonQuickAccessToolBarAutomationPeer`, `RibbonSplitButtonAutomationPeer`, `RibbonTabAutomationPeer`, `RibbonTabHeaderItemsControlAutomationPeer` | Scroll | yes | no | yes where the peer derives from `ItemsControlAutomationPeer` |
| `DataGridAutomationPeer`, `DataGridColumnHeadersPresenterAutomationPeer` | Scroll | yes | no | no (the data grid is not part of this change) |
| `DocumentViewerAutomationPeer` | Scroll | yes | no | yes (scroll viewer of the viewer template) |
| `GroupItemAutomationPeer` | ExpandCollapse | yes (through the expander of the template) | no | yes (the expander of the template, found among the elements the template created) |
| `MenuAutomationPeer` | ItemContainer | no | yes | yes (extra) |
| `WindowAutomationPeer`, `NavigationWindowAutomationPeer` | Window, Transform | no (the native window provides them) | yes | yes (extra) |

The peers `RibbonMenuItemDataAutomationPeer`, `InRibbonGalleryAutomationPeer`, `ItemsControlItemAutomationPeer`, `ItemsControlWrapperAutomationPeer`, `HwndHostAutomationPeer` and
`PopupRootAutomationPeer` are internal classes of WPF that RPF does not have as classes. `RadioButtonAutomationPeer` and `RibbonRadioButtonAutomationPeer` list `SelectionItem` only in WPF
and in RPF.

## Not done

* `Scroll` for `DataGrid` and `DataGridColumnHeadersPresenter` (the data grid is not part of this change).
* `TextElementAutomationPeer` for every `TextElement`: WPF creates peers only for `Hyperlink`, `Table`, `TableCell` and the documents, and RPF matches that.
