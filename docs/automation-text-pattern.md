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
  or the selection of a `PasswordBox` changes. They are raised for the peer that already exists (the controls call `PeekAutomationPeer`).
* `GetChildren`, `RangeFromChild` and `GetEnclosingElement` use the elements of the text that have a peer (`Hyperlink`, `Table`, `TableCell`, a `UIElement` inside an
  `InlineUIContainer` or `BlockUIContainer`).
* Scroll pattern: `TextBox`, `RichTextBox`, `PasswordBox` (through the scroll viewer of the template) and `ItemsControl`, `ListBox`, `ListView`, `Selector`, `ComboBox`,
  `TabControl`, `TreeView`, `TreeViewItem` (through the scroll viewer that holds the items panel). The scroll peer reports its events through the peer of the control.

## Deviations from WPF

* `TextBlockAutomationPeer` exposes the text pattern (selection `None`, `GetSelection` throws). WPF does not give a text block a text pattern; this is additive.
* `PasswordBox`: the text is only the password character, so a range never reveals the password. The control has no geometry, so a range has no bounding rectangles and
  `RangeFromPoint` throws `ArgumentException`.
* The page viewers (`FlowDocumentPageViewer`, `FlowDocumentReader` in a page mode) have no geometry for the pattern: `GetBoundingRectangles` is empty, `RangeFromPoint`
  throws `ArgumentException`, the visible range is the empty range at the start, `ScrollIntoView` does nothing and the line unit is the paragraph. Selecting, text,
  units, attributes and search work. `FlowDocumentReader` has no text pattern of its own, as in WPF; the document peer below it does.
* `FlowDocumentScrollViewerAutomationPeer` exposes the pattern itself over the editor that hosts the (cloned) document, and is the enclosing element, as WPF.
* The bullet style is the marker style of the list that holds the text, and none outside a list. WPF reads the default marker style of the element, and so reports a filled
  round bullet for any text.
* Underline, strikethrough and overline also come from the elements that decorate the text (`Underline`, `Span` with `TextDecorations`), because RPF does not inherit
  `TextDecorations` down to the run.
* Word boundaries are those of `FixedTextContainer.IsWordStart` (a word is a stretch of one character class followed by white space), not the word breaker of WPF.
* The events are not raised for a change of the content of a `FlowDocument` or `TextBlock` that no `TextBoxBase` shows; WPF raises them from the text container.
* An empty range has no bounding rectangles, as in WPF. The rectangles are clipped to the area of the control, not to the clips of every ancestor.
* `ActiveTextPositionChanged` still raises the event without a range.

## Patterns of the automation peers

`SynchronizedInput` is not implemented on any peer (see "Not done"); WPF lists it on every element and control peer. The table lists the other patterns in which the effective
`GetPattern` set of the peer (following `base.GetPattern`) of WPF 11.0.0 differs from the one of RPF before this change, and what RPF has now. All other peers have the same set.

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
| `DocumentViewerAutomationPeer` | Scroll | yes | no | no |
| `GroupItemAutomationPeer` | ExpandCollapse | yes (through the expander of the template) | no | no |
| `MenuAutomationPeer` | ItemContainer | no | yes | yes (extra) |
| `WindowAutomationPeer`, `NavigationWindowAutomationPeer` | Window, Transform | no (the native window provides them) | yes | yes (extra) |

The peers `RibbonMenuItemDataAutomationPeer`, `InRibbonGalleryAutomationPeer`, `ItemsControlItemAutomationPeer`, `ItemsControlWrapperAutomationPeer`, `HwndHostAutomationPeer` and
`PopupRootAutomationPeer` are internal classes of WPF that RPF does not have as classes. `RadioButtonAutomationPeer` and `RibbonRadioButtonAutomationPeer` list `SelectionItem` only in WPF
and in RPF.

## Not done

* The `SynchronizedInput` pattern (`UIElementAutomationPeer`, `ContentElementAutomationPeer`, `UIElement3DAutomationPeer` and the input manager hooks `StartListeningSynchronizedInput`
  and `CancelSynchronizedInput`, with `InputReachedTarget`, `InputReachedOtherElement` and `InputDiscarded`): it needs hooks in the event route and the input manager.
* Geometry of the pattern for the page viewers and the password box.
* `Scroll` for `DocumentViewer`, `DataGrid` and `DataGridColumnHeadersPresenter`, and `ExpandCollapse` for `GroupItem`.
* `TextElementAutomationPeer` for every `TextElement`: WPF creates peers only for `Hyperlink`, `Table`, `TableCell` and the documents, and RPF matches that.
