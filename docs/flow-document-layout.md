# Flow document layout

This page describes what the flow layout of `RichTextBox` lays out, rendering and hit testing included, where each algorithm comes from, and where RPF deviates from WPF. The hosts that show a `FlowDocument` (`RichTextBox`, `FlowDocumentScrollViewer`, `FlowDocumentPageViewer`, `FlowDocumentReader` and the `FlowDocumentPaginator`) all lay out through the `RichTextBox` engine, so they share the behaviour below.

Verified on Linux. Not verified on Windows or macOS.

## What is laid out

The document is laid out as a tree of boxes (`FlowBlockBox`, internal). Each box has a border box, a margin, a border, a padding, a background and a border brush, and the boxes appear in painting order. The line layout of the paragraphs (shaping, wrapping, alignment, justification, text effects, inline UI containers) is the existing one and did not change; the block layout places paragraphs into it.

| Element | Laid out | Notes |
|---|---|---|
| `Paragraph` | yes | box model, `LineHeight`, `LineStackingStrategy`, `TextAlignment`, `TextIndent`, `FlowDirection` |
| `Section` | yes | container box; margins of its first and last child collapse through it when it has no border or padding on that side |
| `List`, `ListItem` | yes | indent, markers, nesting, right to left |
| `Table`, `TableColumn`, `TableRowGroup`, `TableRow`, `TableCell` | yes | column widths, `CellSpacing`, `ColumnSpan`, `RowSpan`, padding, borders, backgrounds |
| `BlockUIContainer` | yes | the element is measured at the available width and placed at the left edge at its desired size |
| `Floater`, `Figure` | yes | anchored in the paragraph that holds them; text flows beside them; their content is part of the text of the document (see "Floaters and figures") |
| `FlowDocument` page and column properties, `Paragraph.Keep*`, `Block.Break*` | in the paginator | the paged viewers and `FlowDocumentPaginator` use them (see "Pages and columns"); the scroll viewer and `RichTextBox` lay the document out in one column |

The text of lists and tables is now part of the text of the document (`FlowDocument.GetSegments`): the paragraphs of the items and cells follow each other in document order, each ended by a paragraph break, so `TextRange.Text`, `GetCharacterRect`, hit testing and editing see them. `FlowDocument.CloneBlock` (used by the editor for its document copy and for undo) now copies lists, tables and block containers, and keeps the box model properties of blocks; before, putting a `Table` into a `RichTextBox` threw `NotSupportedException`. A `BlockUIContainer` has no text offset in RPF (WPF gives it one embedded object position).

## Box model

Source: `MS/Internal/PtsHost/MbpInfo.cs` (managed upstream code), ported in `FlowBlockMetrics`.

* A block box is margin, border, padding, content. Auto sides (`NaN`) resolve as in `MbpInfo.ResolveAutoMargin`/`ResolveAutoPadding`: a paragraph, table or list gets `0, line height, 0, line height` as margin (a paragraph inside a `ListItem`, `TableCell` or anchored block gets none), a list gets a left padding that fits its widest marker (below). The Aero2 theme sets the margin of `Paragraph` and `List` and the padding of `List` to auto, so themed paragraphs are one line apart, as in WPF.
* The line height of an element is its `LineHeight`, or 1.4 times its font size when that is `NaN`. WPF uses the line spacing of the font; RPF's line layout uses the 1.4 ratio throughout, and the block layout uses the same value so that margins and lines agree.
* Margin collapsing (CSS like, as the PTS host does it): the bottom margin of a block and the top margin of the next collapse to the larger of the two. The top margin of a container collapses with the top margin of its first child when the container has no border and padding on top, and likewise at the bottom. Cells do not collapse margins with their content. The space above the first block of the document is suppressed, as `ContainerParagraph` of the PTS host does when PTS passes `fSuppressTopSpace` for the top of a page, and the bottom margin of the last block is not part of the height of the document, because a pending margin only becomes space when another block follows it. Whether the native PTS engine sets `fSuppressTopSpace` for the first page of a document could not be verified (the engine is not in the sources), so this is a decision: it keeps `RichTextBox` text at the top edge, where it has been.
* Sides are physical. A margin is mirrored when the parent flows right to left, border and padding when the element itself does (as `MbpInfo.MirrorMargin`/`MirrorBP` are used).
* Background and border: `TextElement.Background` of a block, list item, table, row group, row and cell fills the border box; `BorderBrush` and `BorderThickness` are drawn as four edges. Text backgrounds of runs and spans are still drawn per glyph; the background of a block is no longer drawn behind its glyphs.
* `LineHeight` with `LineStackingStrategy.BlockLineHeight` gives every line exactly that height; with `MaxHeight` it is a minimum.
* `FlowDirection.RightToLeft` on a paragraph flips `TextAlignment.Left` and `Right`, so text starts at the right edge. The lines are not mirrored: the order of the characters inside a line is the one the shaper reports (full bidi reordering of mixed runs is not part of this change), and the first line indent stays on the left.

## Lists

Source: `MS/Internal/PtsHost/ListMarkerSourceInfo.cs` (marker strings and default padding, managed upstream code), `MS/Internal/Text/MarkerProperties.cs` (marker offset).

* `ListItem` boxes inside the `List` box; the indent is the padding of the list (auto: the width of the widest marker plus one and a half lines, rounded up to whole lines). A list without markers (`MarkerStyle` `None`) gets the same automatic padding, as in WPF.
* The margin, border and padding of `List` and `ListItem`, horizontal and vertical, are applied only by the box model: the line layout inside a paragraph knows no list insets. They apply to nonempty content, wrapped lines, nested lists and right insets alike, and the bottom inset of a final list adds to the scroll extent without moving the caret.
* Markers: `Decimal`, `LowerLatin`, `UpperLatin` (`a`, `b`, ..., `z`, `aa`, ...), `LowerRoman`, `UpperRoman` (1 to 3999) end in a period and count from `StartIndex`; `Disc`, `Circle`, `Square` and `Box` are shapes, `None` draws nothing. The marker stands on the first line of the first paragraph of the item, its end is `MarkerOffset` (auto: half a line) before the start of that line; right to left lists put it after the line.
* Deviation: WPF draws symbol markers with glyphs of the Wingdings font. RPF draws a filled ellipse (disc), an outlined ellipse (circle), a filled rectangle (square) and an outlined rectangle (box) of 0.4 times the font size, centered in a space of 0.5 times the font size, because Wingdings is not available on every platform.
* Markers are not text: they have no text offset, are not selectable and not hit-testable.

## Tables

Source: `MS/Internal/PtsHost/TableParaClient.cs` (`ValidateCalculatedColumns`, `ValidateTableWidths`, the managed autofit of the PTS host), ported in `FlowTableColumns`; `MS/Internal/PtsTable/RowSpanVector.cs` for the grid, in `FlowTableGrid`; `CellParaClient.cs` for the cell geometry. The row and cell positioning and the row height rules come from the documented behaviour ("Table Overview") and from the geometry in those classes, not from a port of the native PTS row formatter.

* Column widths: pixel columns are fixed; automatic columns have no content based limits in WPF either (`ValidateAuto(1, 10e5)`), so they share the available width equally; star columns are treated as percentages of the table exactly as the upstream code does (all star columns: proportional to their weights; mixed with automatic columns they get their weight in percent). A table is as wide as its columns when those are fixed and narrower than the available width.
* Cell geometry: half the `CellSpacing` at the edge of the table, the whole spacing between cells; a cell spans the width of its columns and the spacing between them; a row is as tall as its tallest single-row cell, and the last row of a `RowSpan` is stretched when a spanning cell is taller than its rows; spans are clipped at the row group.
* Painting order (Table Overview, "Table Background layers"): table, columns, row groups, rows, cells, each with its border.
* Right to left tables put the first column at the right edge and align the table to the right.
* Deviation: with no width limit (an unbounded measure) a table is laid out at 816 pixels; WPF always has a page width.
* Rows are not split across pages unless a row is taller than a page (see "Pages and columns"). Not done: selection and caret movement between cells beyond what the text offsets give (arrow keys move through the text of the cells in document order).

## Hit testing

`GetCharacterRect`, `HitTestPosition` and the content hit tests work on the shared glyph list. Glyph lines of cells at the same height are distinguished by their horizontal position (`FindLineOrdinal` compares the vertical, then the horizontal distance). A click below the document ends at the end of the text.

## Pages and columns

Source: `MS/Internal/documents/FlowDocumentPaginator.cs` (`ComputePageSize`), `FlowDocument.ComputePageMargin`, `MS/Internal/PtsHost/PtsHelper.cs` (`CalculateColumnCount`, `GetColumnMetrics`, `CalculatePageMarginAdjustment`), `SectionVisual.DrawColumnRules`. The native PTS page formatter is not ported; the breaking rules below reproduce its documented results ("Flow Document Overview", "Paragraph.KeepTogether", "Block.BreakPageBefore" and the property pages of `FlowDocument`).

How the paginator works: the document is laid out once in the width of one column, cut into horizontal bands of at most the height of the content area of a page, and the bands are put on pages, as many next to each other as there are columns. A page shows each band as a clipped view of the whole laid out document moved up so that the band is at the top of the column. There is no copy of the text per page: positions, hit tests, highlights and the formatting of tables, lists and block containers are those of the document. Each column view holds its own editor with its own copy of the document, so a page costs one layout of the whole document for every column it shows.

* Page size: `PageWidth` and `PageHeight` when set; otherwise the size the viewer offers (`DocumentPaginator.PageSize`), limited by `MinPageWidth`, `MaxPageWidth`, `MinPageHeight` and `MaxPageHeight` (the minimum wins). `PageSize` of the paginator keeps the value the viewer assigned.
* Page padding: `PagePadding`; an automatic side is one line high (the line height of the document, or 1.4 times its font size). The content box of a `DocumentPage` is the page without its padding.
* Columns: the number of columns is `(int)((content width + gap) / (column width + gap))`, at least one and at most 999; the column width is `ColumnWidth`, or 20 times the font size when it is automatic, the gap is `ColumnGap`, or one line when it is automatic. With `IsColumnWidthFlexible` (the default) the width that is left over is shared by the columns; without it the columns keep their width and the left over width is taken off the right of the page, as `CalculatePageMarginAdjustment` does. A rule of `ColumnRuleWidth` in `ColumnRuleBrush` is drawn in the middle of every gap, over the whole height of the content area.
* With an automatic column width a wide page holds several columns, as in WPF: a page of 816 pixels with automatic padding of a document with a font of 10 pixels holds three columns. Set `ColumnWidth` to a width wider than the page to get one column.
* Text flows down the first column, then the next one, then the next page (columns are not balanced, as in WPF).
* Breaks: `Block.BreakPageBefore` starts a page and `Block.BreakColumnBefore` a column. A break before the first block of a column has no effect.
* Keeps: `Paragraph.KeepTogether` keeps the lines of a paragraph on one page unless the paragraph is taller than the room of a page, `KeepWithNext` keeps the last line of a paragraph on the page of the next block, `MinOrphanLines` is the least number of lines left at the end of a page and `MinWidowLines` the least number of lines carried to the next page. When the rules cannot be met, the page is cut where the content ends.
* Table rows are units: a row that does not fit moves to the next page whole. A row taller than a page is cut at the last line boundary of its cells that fits. A multi-cell row cut like this reports the text range of the part above the cut as everything up to the last line above it, which is exact only for single cell rows. A `BlockUIContainer` is a unit that is never split.
* Floaters and figures: a page break does not fall inside the vertical range of a floater or figure; the anchor line moves to the next page with it.

Deviations and limits:

* `FlowDocumentPageViewer` and the page modes of `FlowDocumentReader` do not set the page size of the paginator from the size they have (`DocumentPageView` does not reflow), so they show the default page of 816 by 1056 pixels unless the document sets its own size. This was not changed.
* A `BlockUIContainer` takes its room in the pages but its element is not drawn on them: the pages lay out a stand-in that measures the element, because one element can belong to only one visual tree.
* The pages are laid out for one band each, with the whole document: this is slower than formatting one page at a time for large documents.
* The page break after the last line of a paragraph cannot separate a paragraph from its bottom padding or border: a paragraph with border and padding draws its top edge on the page of its first line and its bottom edge on the page of its last line.
* Verified on Linux. Not verified on Windows or macOS.

## Floaters and figures

Source: `MS/Internal/PtsHost/FloaterParagraph.cs`, `FigureParagraph.cs`, `FigureHelper.cs` (widths, heights, column metrics, limits by anchor) and `Section.cs`; the wrapping of text around the areas is the result the Microsoft documentation ("Figure and Floater Overview") describes, not a port of the native engine.

* A `Floater` or `Figure` is anchored in the paragraph that holds it. Its blocks are laid out inside it with its margin, border and padding (automatic sides are half a line, as `MbpInfo` does), its content is part of the text of the document at the place of the anchor (`FlowDocument.PlainText`, `TextRange`, `GetCharacterRect` and the symbol offsets agree), and a copy of the document keeps floaters and figures.
* The block is placed at the top of the line of its anchor, or at the top of the next line when the line already holds text. Lines beside it are shorter and start after it; lines below it use the whole width again. The following paragraphs flow around it while it extends below the paragraph that holds it. Lines that find no room beside the block move below it.
* `Floater`: `Width` includes border and padding and not the margin; an automatic width shrinks to the width of the content (as PTS does, by formatting twice), and a width larger than the column is cut to the column. `HorizontalAlignment` left, right and center place it in the column (the Aero2 theme gives a floater the alignment right unless it says otherwise, as the default style of WPF does); stretch makes it as wide as the column, so text starts below it. Text flows on both sides of a floater; when both sides have room (a centered floater) the wider side is used, and the right side when they are equally wide. That choice is a decision: the native engine is not in the sources.
* `Block.ClearFloaters`: a paragraph that clears the left side starts below the floaters and figures that are on the left (or center or stretch); likewise for the right side and for both.
* `Figure`: `Width` and `Height` are `FigureLength`s: pixels, auto, and shares of the content area, of a column or of the page, as `FigureHelper` computes them, limited so that figure and margins fit the area the anchor refers to. `HorizontalAnchor` (page, content and column, each left, center and right) places the figure in that area; page anchors may reach into the margin of the page. `HorizontalOffset` and `VerticalOffset` move it. `WrapDirection` decides on which sides text may flow; with `None` the text starts below the figure.
* Documents that are not shown in pages are laid out as one column and one page of the width of the view and 1056 pixels height, so page and content lengths refer to the width of the view. In the paginator they refer to the page and columns that are shown.
* Not done: vertical anchors other than `ParagraphTop` and `ContentTop` place the figure at the line of its anchor (the vertical anchors refer to the content area or page that holds the anchor, which is known only after pagination); `CanDelayPlacement` has no effect; a figure wider than a column on a page with several columns is cut at the column; a `BlockUIContainer` inside a floater or figure is not attached; text editing in a document with floaters turns their content into ordinary paragraphs; the hit test and caret navigation by lines treat the lines of a floater like any other lines, but moving up and down by line does not leave the floater in a predictable way; a floater or figure is not split across pages (it moves to the next page with its anchor).
* Verified on Linux. Not verified on Windows or macOS.

## Not implemented

* `IsHyphenationEnabled` of the document and of a block hyphenates words in `RichTextBox`: a word that does not fit is broken at a pattern hyphenation opportunity (7 to 80 letters, the culture of the `Language` of the element) and the line ends with a hyphen that is drawn but not part of the text. It needs patterns, which the application registers with `RPF.Text.HyphenationPatterns.Register` (no patterns ship with RPF). `IsOptimalParagraphEnabled` makes `RichTextBox` plan the lines of a paragraph with total-fit breaking (Knuth and Plass, see text-formatter-lines.md) when the paragraph has no floaters or figures; lines of paragraphs with floaters, figures or an unlimited width are broken greedily. Neither property is used by the paginator or by `FlowDocumentPageViewer` and the page modes of `FlowDocumentReader`, which have their own line layout.
* The page and column properties are not used by the scroll viewer and `RichTextBox`, which lay the document out in one column.
