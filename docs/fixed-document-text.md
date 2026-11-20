# Text of fixed documents

`DocumentViewer` selects, copies and finds the text of a `FixedDocument` or a `FixedDocumentSequence`. The text is that of the `Glyphs` elements of each page.

## What works

* `FixedPage.CreateFixedNode`, `GetElement` and `GetGlyphsElement` (internal, as in WPF) identify an element by its page index and the index path from the page: the index of each element in its parent, where the parent is the page, a `Canvas` or any other logical parent. `FixedNode` is ported from WPF.
* The fixed text container of a document is returned by its `IServiceProvider.GetService` for the internal `FixedTextContainer` type. It lists the `Glyphs` elements of each page in markup order (hidden and collapsed elements are left out, as is empty text), keeps the selection, and answers positions for points, rectangles for ranges, the text of a range and searches.
* Pressing the left mouse button on a page and moving selects text. The selected text is shown by a `HighlightVisual` adorner that `FixedPage.OnVisualParentChanged` adds to the adorner layer of the page when the page is first placed under a `PageContent` of a `FixedDocument`. The adorner needs an adorner layer above the page; the template of a `Window` has one. The adorner draws the selection brush behind the selected characters and draws them again in the selection text colour.
* `ApplicationCommands.SelectAll` selects the text of all pages. `ApplicationCommands.Copy` puts the selected text on the clipboard: runs on one line are joined by a space, lines and pages by a line break.
* `ApplicationCommands.Find` shows the find tool bar in the `PART_FindToolBarHost` of the template; F3 searches again and Escape closes it. The search honours the options of the tool bar (up, case, whole words, diacritics, kashida, alef hamza), starts after the selected match or at the edge of the pages in view, selects the match, and goes to its page when the page is not in view (the last step is not tested). It runs over the pages of a `FixedDocumentSequence` as one text.
* `FixedDocument` and `FixedPage` report the WPF messages for children and text they cannot take. `FixedPage.GetLeft`, `GetTop`, `GetRight` and `GetBottom` carry the `LengthConverter` and `AttachedPropertyBrowsableForChildren` attributes of WPF; `GetNavigateUri` carries the second.
* `DocumentAutomationPeer` has the class name `Document`. `DocumentPageViewAutomationPeer` takes its automation id from the name or the number of the page (`DocumentPage3`) and exposes no children.

## Differences from WPF

* WPF infers the reading order of a page from its layout (`FixedSOMPageConstructor`, about 6,000 lines with `FixedTextBuilder`, `FlowNode` and `FixedFlowMap`). RPF reads the `Glyphs` elements in markup order. A page whose markup order is not its reading order selects and copies in markup order.
* WPF models the text as an `ITextContainer` with `TextPointer`-like positions and a `FixedTextView` per page. RPF has a smaller internal model: a position is a page, a text run and a character offset.
* Selection with the keyboard, double and triple click, and drag selection outside the viewer (the mouse is not captured) are not implemented.

## What does not work

* The `RubberbandSelector` service and the selection of images and paths.
* The UI Automation text pattern of the document peer, and the children of the document peer.
* The `DocumentStructure` part of an XPS document, and `XpsValidatingLoader.DocumentMode` (the `InheritanceBehavior` of pages loaded from a package).
* Hit testing of the viewer for text on a rotated or skewed page is not tested.

Verified on Linux. Not verified on Windows or macOS.
