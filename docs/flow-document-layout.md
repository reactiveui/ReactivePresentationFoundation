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
| `Floater`, `Figure` | no | not laid out; their text is not part of the text of the document |
| `FlowDocument` page and column properties, `Paragraph.Keep*`, `Block.Break*` | no | stored, never read; `FlowDocumentPaginator` still cuts at line boundaries |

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
* Not done: splitting rows across pages, selection and caret movement between cells beyond what the text offsets give (arrow keys move through the text of the cells in document order).

## Hit testing

`GetCharacterRect`, `HitTestPosition` and the content hit tests work on the shared glyph list. Glyph lines of cells at the same height are distinguished by their horizontal position (`FindLineOrdinal` compares the vertical, then the horizontal distance). A click below the document ends at the end of the text.

## Not implemented

* `Floater` and `Figure` layout, `Block.ClearFloaters`.
* `FlowDocument` page size, page padding, column and column rule properties in the paged viewers; `FlowDocumentPaginator` uses the page size of the viewer and cuts at line boundaries. `BreakPageBefore`, `BreakColumnBefore`, `KeepTogether`, `KeepWithNext`, `MinWidowLines`, `MinOrphanLines`.
* `IsOptimalParagraphEnabled` and `IsHyphenationEnabled` (stored only).
* Rows that are not split across pages; tables and lists are cut inside by the line based paginator.
