# System.Windows.Documents and Annotations

[Docs](../README.md) > [API reference](README.md) > System.Windows.Documents and Annotations

`System.Windows.Documents` holds the types for formatted text, fixed pages, adorners and printing support. `System.Windows.Annotations` holds notes that readers add to documents. Start with the [documents section](../documents/README.md). For naming patterns, see [member conventions](member-conventions.md).



## Flow document content

These types make up a [flow document](../documents/README.md) from [blocks and inlines](../documents/flow-documents.md). See [flow documents](../documents/flow-documents.md) and [inline text formatting](../documents/inline-text-formatting.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FlowDocument` | class | Holds a whole flow document. | `Blocks`, `FontFamily`, `PageWidth`, `ColumnWidth`, `PagePadding`, `ContentStart`, `ContentEnd` |
| `TextElement` | class | Is the base of every piece of document content. | `FontSize`, `FontWeight`, `Foreground`, `Background`, `ContentStart`, `ContentEnd`, `TextEffects` (effects on the text), `RefreshOwnPresentation` (protected override point) |
| `Block` | class | Is the base of blocks. | `Margin`, `Padding`, `TextAlignment`, `LineHeight`, `LineStackingStrategy`, `BorderThickness`, `BreakPageBefore`, `BreakColumnBefore`, `ClearFloaters` (moves below floating boxes), `NextBlock`, `PreviousBlock`, `SiblingBlocks` |
| `Paragraph` | class | Holds one paragraph of inlines. | `Inlines`, `TextIndent`, `KeepTogether`, `KeepWithNext`, `MinOrphanLines` and `MinWidowLines` (fewest lines left at the bottom and top of a page) |
| `Section` | class | Groups blocks together. | `Blocks`, `HasTrailingParagraphBreakOnPaste` (keeps the last paragraph break when pasted) |
| `BlockUIContainer` | class | Puts a control between paragraphs. | `Child` |
| `Inline` | class | Is the base of inlines. | `TextDecorations`, `BaselineAlignment`, `FlowDirection`, `NextInline`, `PreviousInline`, `SiblingInlines` |
| `Run` | class | Holds plain text. | `Text` |
| `Span` | class | Groups inlines so you can format them together. | `Inlines` |
| `Bold` | class | Shows its inlines in bold. | `Inlines` |
| `Italic` | class | Shows its inlines in italics. | `Inlines` |
| `Underline` | class | Underlines its inlines. | `Inlines` |
| `Hyperlink` | class | Makes a clickable link. | `NavigateUri`, `Command`, `CommandParameter`, `CommandTarget`, `Click`, `RequestNavigate`, `DoClick`, `BaseUri` (protected: resolves relative links) |
| `LineBreak` | class | Starts a new line. | Constructor |
| `InlineUIContainer` | class | Puts a control inside a line. | `Child` |
| `AnchoredBlock` | class | Is the base of boxes that text flows around. | `Blocks`, `Margin`, `Padding`, `BorderBrush`, `BorderThickness`, `LineStackingStrategy` |
| `Figure` | class | Places a box at a chosen spot on the page. | `HorizontalAnchor`, `VerticalAnchor`, `HorizontalOffset`, `VerticalOffset`, `Width`, `Height`, `WrapDirection`, `CanDelayPlacement` (the box may move to a later page) |
| `Floater` | class | Floats a box beside the text. | `HorizontalAlignment`, `Width` |
| `Typography` | class | Turns OpenType font features on and off. | `Capitals`, `Fraction`, `Kerning`, `StylisticSet1`, `NumeralStyle` |

<details>
<summary><code>FlowDocument</code> members: content and text</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Blocks` | property | `BlockCollection`, get only | The blocks of the document. |
| `ContentStart`, `ContentEnd` | property | `TextPointer`, get only | The first and last positions. |
| `Revision` | property | `long`, get only | A number that goes up when content changes. |
| `Changed` | event | `EventHandler?` | Raised after content or formatting changes. |
| `FontFamily`, `FontSize`, `FontStretch`, `FontStyle`, `FontWeight` | property | `FontFamily`: `FontFamily`<br>`FontSize`: `double`<br>`FontStretch`: `FontStretch`<br>`FontStyle`: `FontStyle`<br>`FontWeight`: `FontWeight` | Default font for the content. The values come from the text properties of `TextElement`. |
| `Foreground`, `Background` | property | `Foreground`: `Brush`<br>`Background`: `Brush?` | Text and page color. |
| `TextEffects` | property | `TextEffectCollection` | Effects applied to the text. |
| `TextAlignment` | property | `TextAlignment` | Default alignment. |
| `FlowDirection` | property | `FlowDirection` | Text direction. |
| `Typography` | property | `Typography`, get only | OpenType features that the content inherits. |

</details>

<details>
<summary><code>TextElement</code>, <code>FontFamily</code> and text effect members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextElement.Foreground` | property | `Brush` | Text color. The default is `Brushes.Black`. |
| `TextElement.ContentStart`, `ContentEnd`, `ElementStart`, `ElementEnd` | property | `TextPointer`, get only | The positions at the edges. `ContentStart`, `ContentEnd`, `ElementStart` and `ElementEnd` throw `InvalidOperationException` when the element's host cannot hold text positions, and `InvalidCastException` when you read them while the element is still being inserted. |
| `FontFamily` | constructor | `(Uri baseUri, string familyName)` | The `FontFamily` constructor throws `ArgumentException` when the base URI is relative. |
| `TextEffect` | constructor | `(Transform, Brush, Geometry, int positionStart, int positionCount)` | The `TextEffect` constructor throws `ArgumentOutOfRangeException` when `positionCount` is negative. |
| `TextEffect.Foreground` | property | `Brush` | Color of the affected text. The default is `null`. |
| `TextEffectCollection.Insert` | method | `void (int index, TextEffect value)` | `Insert` throws `ArgumentException` when the effect is `null`, or when `IList.Insert` gets another type. |

</details>

<details>
<summary><code>Block</code> members: spacing, borders and breaks</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Margin` | property | `Thickness` | Space outside the block. The default is `0` on each side. |
| `Padding` | property | `Thickness` | Space inside the block's border. The default is `0` on each side. |
| `BorderBrush` | property | `Brush?` | Border color. The default is `null`. |
| `BorderThickness` | property | `Thickness` | Border width. The default is `0` on each side. |
| `LineHeight` | property | `double` | Height of each line. The default is `double.NaN`, which means automatic. |
| `LineStackingStrategy` | property | `LineStackingStrategy` | How line height is worked out. The default is `MaxHeight`. |
| `BreakPageBefore` | property | `bool` | Starts the block on a new page. The default is `false`. |
| `BreakColumnBefore` | property | `bool` | Starts the block in a new column. The default is `false`. |
| `ClearFloaters` | property | `WrapDirection` | Moves the block below floating boxes. The default is `None`. |

</details>

<details>
<summary><code>Paragraph</code>, <code>Inline</code>, <code>Hyperlink</code> and <code>InlineUIContainer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Paragraph.TextIndent` | property | `double` | Indent of the first line. The default is `0`. |
| `Paragraph.KeepTogether` | property | `bool` | Keeps the paragraph on one page. The default is `false`. |
| `Paragraph.KeepWithNext` | property | `bool` | Keeps it with the next block. The default is `false`. |
| `Span` | constructor | `()`<br>`(Inline childInline)`<br>`(Inline childInline, TextPointer insertionPosition)`<br>`(TextPointer start, TextPointer end)` | The `Span` constructor that takes `start` and `end` throws `ArgumentException` unless both are in the same paragraph, in that order. |
| `Inline.BaselineAlignment` | property | `BaselineAlignment` | Vertical position in the line. The default is `Baseline`. |
| `Hyperlink.NavigateUri` | property | `Uri?` | Where the link goes. The default is `null`. |
| `Hyperlink.TargetName` | property | `string` | Name of the frame or window to open in. The default is an empty string. |
| `InlineUIContainer.Child` | property | `UIElement?` | The control in the line. Setting `Child` throws `InvalidOperationException` when the control already has a parent or another inline owner. |

</details>

<details>
<summary><code>AnchoredBlock</code>, <code>Figure</code> and <code>Floater</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AnchoredBlock.Margin` | property | `Thickness` | Space outside the box. The default is `0` on each side. |
| `AnchoredBlock.Padding` | property | `Thickness` | Space inside the box's border. The default is `0` on each side. |
| `AnchoredBlock.BorderBrush` | property | `Brush?` | Border color. The default is `null`. |
| `AnchoredBlock.BorderThickness` | property | `Thickness` | Border width. The default is `0` on each side. |
| `AnchoredBlock.LineHeight` | property | `double` | Height of each line. The default is `double.NaN`, which means automatic. |
| `AnchoredBlock.LineStackingStrategy` | property | `LineStackingStrategy` | How line height is worked out. The default is `BlockLineHeight`. |
| `Figure.HorizontalAnchor` | property | `FigureHorizontalAnchor` | What the box lines up with across. The default is `ContentLeft`. |
| `Figure.VerticalAnchor` | property | `FigureVerticalAnchor` | What it lines up with down. The default is `ContentTop`. |
| `Figure.HorizontalOffset` | property | `double` | Shift across from the anchor. The default is `0`. |
| `Figure.VerticalOffset` | property | `double` | Shift down from the anchor. The default is `0`. |
| `Figure.WrapDirection` | property | `WrapDirection` | Which sides text flows on. The default is `Both`. |
| `Figure.CanDelayPlacement` | property | `bool` | The box may move to a later page. The default is `true`. |
| `Floater.HorizontalAlignment` | property | `HorizontalAlignment` | Which side the box floats on. The default is `Left`. |

</details>

<details>
<summary><code>FlowDocument</code> members: pages and columns</summary>

Sizes are in device-independent units. `NaN` means "let the viewer choose".

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PageWidth`, `PageHeight` | property | `double` | Page size. Default `NaN`. |
| `MinPageWidth`, `MinPageHeight` | property | `double` | Smallest page. Default `0`. |
| `MaxPageWidth`, `MaxPageHeight` | property | `double` | Largest page. Default infinity. |
| `PagePadding` | property | `Thickness` | Space inside the page edge. Default `NaN` on each side. |
| `ColumnWidth` | property | `double` | Preferred column width. Default `NaN`. |
| `ColumnGap` | property | `double` | Space between columns. Default `NaN`. |
| `ColumnRuleWidth` | property | `double` | Width of the line between columns. Default `0`. |
| `ColumnRuleBrush` | property | `Brush?` | Color of that line. Default `null`. |
| `IsColumnWidthFlexible` | property | `bool` | Columns may grow to fill the page. Default `true`. |
| `IsHyphenationEnabled` | property | `bool` | Splits long words. Default `false`. |
| `IsOptimalParagraphEnabled` | property | `bool` | Balances line breaks over a whole paragraph. Default `false`. |
| `LineHeight` | property | `double` | Height of each line. |
| `LineStackingStrategy` | property | `LineStackingStrategy` | How line height is worked out. |
| `SetDpi` | method | `void (DpiScale newDpiScale)` | Updates layout for a new screen scale. |

</details>

<details>
<summary><code>Typography</code> members: letters and ligatures</summary>

Each value is also an attached property with `Get...` and `Set...` methods. A ligature is two letters drawn as one. Fonts decide which features they have.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StandardLigatures`, `ContextualLigatures`, `DiscretionaryLigatures`, `HistoricalLigatures` | property | `bool` | Turns that kind of ligature on. The default is `true` for `StandardLigatures` and `ContextualLigatures`, and `false` for `DiscretionaryLigatures` and `HistoricalLigatures`. |
| `ContextualAlternates` | property | `bool` | Picks letter shapes from their neighbors. The default is `true`. |
| `StylisticAlternates`, `StandardSwashes`, `ContextualSwashes`, `AnnotationAlternates` | property | `int` | The number of an alternate shape to use. The default is `0`. |
| `HistoricalForms` | property | `bool` | Old letter shapes. The default is `false`. |
| `CaseSensitiveForms` | property | `bool` | Punctuation that fits capitals. The default is `false`. |
| `CapitalSpacing` | property | `bool` | Extra space between capitals. The default is `false`. |
| `Capitals` | property | `FontCapitals` | Small capitals and similar. The default is `Normal`. |
| `Kerning` | property | `bool` | Adjusts space between letter pairs. The default is `true`. |

</details>

<details>
<summary><code>Typography</code> members: numbers and positions</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Fraction` | property | `FontFraction` | How fractions are drawn. The default is `Normal`. |
| `NumeralStyle`, `NumeralAlignment` | property | `NumeralStyle`: `FontNumeralStyle`<br>`NumeralAlignment`: `FontNumeralAlignment` | Old style or lining digits, and their widths. The default of both is `Normal`. |
| `SlashedZero` | property | `bool` | A zero with a slash. The default is `false`. |
| `Variants` | property | `FontVariants` | Superscript, subscript and similar. The default is `Normal`. |
| `MathematicalGreek` | property | `bool` | Greek letters for math. The default is `false`. |

</details>

<details>
<summary><code>Typography</code> members: East Asian text and stylistic sets</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `EastAsianLanguage`, `EastAsianWidths` | property | `EastAsianLanguage`: `FontEastAsianLanguage`<br>`EastAsianWidths`: `FontEastAsianWidths` | Which East Asian shapes and widths to use. The default of both is `Normal`. |
| `EastAsianExpertForms` | property | `bool` | Expert Japanese shapes. The default is `false`. |
| `StylisticSet1`, `StylisticSet2`, `StylisticSet3`, `StylisticSet4`, `StylisticSet5`, `StylisticSet6`, `StylisticSet7`, `StylisticSet8`, `StylisticSet9`, `StylisticSet10` | property | `bool` | Turns a set of the font's alternate shapes on. The default is `false`. |
| `StylisticSet11`, `StylisticSet12`, `StylisticSet13`, `StylisticSet14`, `StylisticSet15`, `StylisticSet16`, `StylisticSet17`, `StylisticSet18`, `StylisticSet19`, `StylisticSet20` | property | `bool` | The other ten sets. The default is `false`. |

</details>

See [Hyperlink](../controls/hyperlink.md) for links.

## Lists and tables

These types build bulleted lists and tables. See [tables and lists](../documents/tables-and-lists.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `List` | class | Holds a bulleted or numbered list. | `ListItems`, `MarkerStyle`, `StartIndex`, `MarkerOffset` |
| `ListItem` | class | Holds one entry of a list. | `Blocks`, `List`, `NextListItem`, `PreviousListItem`, `SiblingListItems`, `LineStackingStrategy` |
| `Table` | class | Holds rows and columns of blocks. | `Columns`, `RowGroups`, `CellSpacing` |
| `TableColumn` | class | Sets the width of a column. | `Width`, `Background` |
| `TableRowGroup` | class | Groups rows, such as a header group. | `Rows` |
| `TableRow` | class | Holds one row. | `Cells` |
| `TableCell` | class | Holds one cell. | `Blocks`, `ColumnSpan`, `RowSpan`, `BorderBrush`, `LineStackingStrategy` |

<details>
<summary><code>List</code> and <code>ListItem</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `List.MarkerStyle` | property | `TextMarkerStyle` | Bullet or number style. The default is `Disc`. |
| `List.MarkerOffset` | property | `double` | Gap between marker and text. The default is `double.NaN`, which means automatic. |
| `List.StartIndex` | property | `int` | First number of a numbered list. The default is `1`. |
| `ListItem.Margin` | property | `Thickness` | Space outside the item. The default is `0` on each side. |
| `ListItem.Padding` | property | `Thickness` | Space inside the item's border. The default is `0` on each side. |
| `ListItem.BorderBrush` | property | `Brush?` | Border color. The default is `null`. |
| `ListItem.BorderThickness` | property | `Thickness` | Border width. The default is `0` on each side. |

</details>

<details>
<summary><code>Table</code>, <code>TableColumn</code> and <code>TableCell</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Table.CellSpacing` | property | `double` | Space between cells. The default is `2`. |
| `TableColumn.Background` | property | `Brush?` | Column color. The default is `null`. |
| `TableCell.ColumnSpan` | property | `int` | Columns the cell covers. The default is `1`. |
| `TableCell.RowSpan` | property | `int` | Rows the cell covers. The default is `1`. |
| `TableCell.Padding` | property | `Thickness` | Space inside the cell's border. The default is `0` on each side. |
| `TableCell.BorderBrush` | property | `Brush?` | Border color. The default is `null`. |
| `TableCell.BorderThickness` | property | `Thickness` | Border width. The default is `0` on each side. |

</details>

## Collections of content

Each collection holds the children of one kind of element. All of them have `Add`, `Remove`, `Clear`, `Count` and an indexer.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextElementCollection<TextElementType>` | class | Is the base of the block, inline and list item collections. | `InsertBefore`, `InsertAfter`, `FirstElement`, `LastElement`, `AddRange`, indexer; a derived collection can override `InsertItem`, `RemoveItem`, `SetItem` and `ClearItems`, and reach the list with `Items` (all protected) |
| `BlockCollection` | class | Holds blocks. | `FirstBlock`, `LastBlock` |
| `InlineCollection` | class | Holds inlines. You can also add a plain string. | `FirstInline`, `LastInline`, `Add` |
| `ListItemCollection` | class | Holds list items. | `FirstListItem`, `LastListItem` |
| `TableColumnCollection` | class | Holds table columns. | `Insert`, `RemoveRange`, `TrimToSize`, `Capacity` (room before it grows), indexer |
| `TableRowGroupCollection` | class | Holds row groups. | `Insert`, `RemoveRange`, `TrimToSize`, `Capacity`, indexer |
| `TableRowCollection` | class | Holds rows. | `Insert`, `RemoveRange`, `TrimToSize`, `Capacity`, indexer |
| `TableCellCollection` | class | Holds cells. | `Insert`, `RemoveRange`, `TrimToSize`, `Capacity`, indexer |

<details>
<summary><code>TextElementCollection</code> members: add, insert and replace</summary>

An element can belong to one parent only. `Add`, `AddRange`, `InsertBefore` and `InsertAfter` throw `ArgumentOutOfRangeException` if an initialization callback removes items while the element goes in.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add` | method | `void (TextElementType item)` | `Add` throws `InvalidOperationException` when the element already has an owner, and `IList.Add` throws `ArgumentException` for another type. |
| `AddRange` | method | `void (IEnumerable range)` | `AddRange` throws `ArgumentException` for an item of another type, and `InvalidOperationException` for an owned element. |
| `Insert` | method | `void (int index, TextElementType item)` | `Insert` throws `ArgumentOutOfRangeException` for a bad index, and `InvalidOperationException` for an element that has an owner. `IList.Insert` throws `ArgumentException` for another type. |
| `InsertBefore` | method | `void (TextElementType nextSibling, TextElementType newItem)` | `InsertBefore` throws `InvalidOperationException` when the sibling is not in this collection, and `ArgumentException` when the new element is already in a tree. |
| `InsertAfter` | method | `void (TextElementType previousSibling, TextElementType newItem)` | `InsertAfter` throws `InvalidOperationException` when the sibling is not in this collection, and `ArgumentException` when the new element is already in a tree. |
| `RemoveAt` | method | `void (int index)` | `RemoveAt` throws `ArgumentOutOfRangeException` for a bad index. |
| `InsertItem` | method | `protected void (int index, TextElementType item)` | `InsertItem` throws `ArgumentOutOfRangeException` for a bad index, and `InvalidOperationException` for an owned element or a cycle. |
| `SetItem` | method | `protected void (int index, TextElementType item)` | `SetItem` throws `ArgumentOutOfRangeException` for a bad index and `InvalidOperationException` for an owned element. It throws `ArgumentException` if a removal handler gives the new element another parent first. |

</details>

## Positions, selection and editing

These types find and change text. See [rich text editing](../documents/rich-text-editing.md) and [finding text](../documents/text-search-and-find.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextPointer` | class | Marks one position in document content. | `GetPositionAtOffset`, `GetNextContextPosition`, `GetTextInRun`, `InsertTextInRun`, `GetCharacterRect`; all are in the block below |
| `TextPointerContext` | enum | Says what is next to a position. | Values: `None`, `Text`, `EmbeddedElement`, `ElementStart`, `ElementEnd` |
| `LogicalDirection` | enum | Says which way to look or move from a position. | Values: `Backward`, `Forward` |
| `TextRange` | class | Covers the content between two positions. | `Text`, `Start`, `End`, `IsEmpty`, `ApplyPropertyValue`, `ClearAllProperties` (removes local formatting), `Changed`, `Load`, `Save` |
| `TextSelection` | class | Is the range the user has selected. | `Text`, `Select` |
| `EditingCommands` | class | Gives ready-made commands for text editing. | `ToggleBold`, `ToggleItalic`, `AlignCenter`, `ToggleBullets`, `EnterParagraphBreak`; all are in the block below |
| `TextElementEditingBehaviorAttribute` | class | Tells the editor how to treat a custom text element. | `IsMergeable`, `IsTypographicOnly` |
| `FrameworkTextComposition` | class | Describes text being typed through an input method editor. | `CompositionOffset`, `CompositionLength`, `ResultOffset`, `ResultLength` |
| `FrameworkRichTextComposition` | class | Gives the same facts as document positions. | `CompositionStart`, `CompositionEnd`, `ResultStart`, `ResultEnd` |
| `TextEffectResolver` | class | Turns a range of text into places where a text effect can apply. | `Resolve` |
| `TextEffectTarget` | class | Switches one text effect on or off. | `Element`, `TextEffect`, `Enable`, `Disable`, `IsEnabled` |

<details>
<summary><code>TextPointer</code> members: where you are</summary>

A position from another document throws `ArgumentException`. A `null` position throws `ArgumentNullException`. An unknown direction throws `InvalidEnumArgumentException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DocumentStart`, `DocumentEnd` | property | `TextPointer`, get only | The first and last positions. |
| `Parent` | property | `DependencyObject`, get only | The element that holds the position. |
| `Paragraph` | property | `Paragraph?`, get only | The paragraph that holds it, or `null`. |
| `LogicalDirection` | property | `LogicalDirection`, get only | Which neighbor the position sticks to. |
| `HasValidLayout` | property | `bool`, get only | The position has layout on screen. |
| `IsInSameDocument` | method | `bool (TextPointer textPosition)` | Says whether two positions share a document. |
| `CompareTo` | method | `int (TextPointer position)` | Says which position comes first. `CompareTo` throws `ArgumentException` for a position in another document. |
| `GetOffsetToPosition` | method | `int (TextPointer position)` | The distance to another position, in symbols. `GetOffsetToPosition` throws `ArgumentException` for a position in another document. |
| `IsAtInsertionPosition` | property | `bool`, get only | A caret can stop here. |
| `IsAtLineStartPosition` | property | `bool`, get only | The position starts a visual line. |
| `GetInsertionPosition` | method | `TextPointer (LogicalDirection direction)` | The nearest caret position. `GetInsertionPosition` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetNextInsertionPosition` | method | `TextPointer? (LogicalDirection direction)` | The next caret position, or `null`. `GetNextInsertionPosition` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetPositionAtOffset` | method | `TextPointer? (int offset)`<br>`TextPointer? (int offset, LogicalDirection direction)` | A position some symbols away, or `null`. `GetPositionAtOffset` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetLineStartPosition` | method | `TextPointer? (int count)`<br>`TextPointer (int count, out int actualCount)` | The start of a line some lines away. It can also report how far it moved. |
| `GetPointerContext` | method | `TextPointerContext (LogicalDirection direction)` | What is next to the position. `GetPointerContext` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetNextContextPosition` | method | `TextPointer? (LogicalDirection direction)` | The next change in content, or `null`. `GetNextContextPosition` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetAdjacentElement` | method | `DependencyObject? (LogicalDirection direction)` | The element or object next to the position. `GetAdjacentElement` throws `InvalidEnumArgumentException` for an unknown direction. |

</details>

<details>
<summary><code>TextPointer</code> members: read and change text</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetTextInRun` | method | `string (LogicalDirection direction)`<br>`int (LogicalDirection direction, char[] textBuffer, int startIndex, int count)` | Reads the text next to the position. The buffer form throws `ArgumentException` for a bad range. `GetTextInRun` throws `InvalidEnumArgumentException` for an unknown direction. |
| `GetTextRunLength` | method | `int (LogicalDirection direction)` | The length of that text. `GetTextRunLength` throws `InvalidEnumArgumentException` for an unknown direction. |
| `InsertTextInRun` | method | `void (string textData)` | Inserts text. `InsertTextInRun` throws `ArgumentNullException` for `null`, `InvalidOperationException` where no text can go, and `ArgumentException` if a callback removes the content during the split. |
| `DeleteTextInRun` | method | `int (int count)` | Deletes text next to the position and returns the count. |
| `InsertLineBreak` | method | `TextPointer ()` | Splits the run and adds a line break. `InsertLineBreak` throws `InvalidOperationException` where no inline can go, and `ArgumentException` if a callback removes the content during the split. It throws `ArgumentOutOfRangeException` if a callback moves the new line break into other, longer content. |
| `InsertParagraphBreak` | method | `TextPointer ()` | Splits the paragraph. Throws `InvalidOperationException` inside a `Hyperlink` or other content that cannot split. `InsertParagraphBreak` throws `ArgumentException` if a callback removes the content during the split. |
| `GetCharacterRect` | method | `Rect (LogicalDirection direction)` | The caret rectangle next to the position. `GetCharacterRect` throws `InvalidEnumArgumentException` for an unknown direction. |

</details>

<details>
<summary><code>TextRange</code> and <code>TextEffectResolver</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextRange.ApplyPropertyValue` | method | `void (DependencyProperty formattingProperty, object? value)` | Formats the range. `ApplyPropertyValue` throws `ArgumentException` for a property that is not text formatting, or a bad value. |
| `TextRange.Text` | property | `string` | The plain text of the range. Setting `Text` throws `ArgumentException` if a change handler moves a `Run` out of its `TextBlock` during the edit. |
| `TextRange.ClearAllProperties` | method | `void ()` | Removes local formatting. `ClearAllProperties` throws `InvalidOperationException` when the range is not in a `FlowDocument`. |
| `TextRange.Contains` | method | `bool (TextPointer textPointer)` | Says whether a position is inside. `Contains` throws `ArgumentException` for a position in another document. |
| `TextRange.Load` | method | `void (Stream stream, string dataFormat)` | Replaces the range with the content of a stream. `Load` throws `ArgumentException` for an unsupported format or a stream it cannot read, and `FormatException` for content that is too large. |
| `TextRange.Save` | method | `void (Stream stream, string dataFormat)`<br>`void (Stream stream, string dataFormat, bool preserveTextElements)` | Writes the range to a stream. `Save` throws `ArgumentException` for an unsupported format or a stream it cannot write. |
| `TextEffectResolver.Resolve` | method | `static TextEffectTarget[] (TextPointer startPosition, TextPointer endPosition, TextEffect effect)` | `Resolve` throws `ArgumentException` when the positions are in different documents, or the start follows the end. |

</details>

<details>
<summary><code>EditingCommands</code> members: format text</summary>

Each member is a static `RoutedUICommand`. Text boxes handle the commands. Viewers handle the selection ones.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ToggleBold`, `ToggleItalic`, `ToggleUnderline`, `ToggleSubscript`, `ToggleSuperscript` | property | `static RoutedUICommand`, get only | Turns that style on or off. |
| `IncreaseFontSize`, `DecreaseFontSize` | property | `static RoutedUICommand`, get only | Changes the size. |
| `AlignLeft`, `AlignCenter`, `AlignRight`, `AlignJustify` | property | `static RoutedUICommand`, get only | Sets the paragraph alignment. |
| `ToggleBullets`, `ToggleNumbering` | property | `static RoutedUICommand`, get only | Turns a list on or off. |
| `IncreaseIndentation`, `DecreaseIndentation` | property | `static RoutedUICommand`, get only | Indents or outdents. |
| `CorrectSpellingError`, `IgnoreSpellingError` | property | `static RoutedUICommand`, get only | Acts on a misspelled word. |

</details>

<details>
<summary><code>EditingCommands</code> members: type and delete</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `EnterParagraphBreak` | property | `static RoutedUICommand`, get only | Starts a new paragraph. |
| `EnterLineBreak` | property | `static RoutedUICommand`, get only | Starts a new line. |
| `TabForward`, `TabBackward` | property | `static RoutedUICommand`, get only | Indents or outdents like the Tab key. |
| `Delete`, `Backspace` | property | `static RoutedUICommand`, get only | Removes the next or previous character. |
| `DeleteNextWord`, `DeletePreviousWord` | property | `static RoutedUICommand`, get only | Removes a word. |
| `ToggleInsert` | property | `static RoutedUICommand`, get only | Switches between inserting and overwriting. |

</details>

<details>
<summary><code>EditingCommands</code> members: move the caret</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MoveRightByCharacter`, `MoveLeftByCharacter` | property | `static RoutedUICommand`, get only | One character. |
| `MoveRightByWord`, `MoveLeftByWord` | property | `static RoutedUICommand`, get only | One word. |
| `MoveDownByLine`, `MoveUpByLine` | property | `static RoutedUICommand`, get only | One line. |
| `MoveDownByParagraph`, `MoveUpByParagraph` | property | `static RoutedUICommand`, get only | One paragraph. |
| `MoveDownByPage`, `MoveUpByPage` | property | `static RoutedUICommand`, get only | One page. |
| `MoveToLineStart`, `MoveToLineEnd` | property | `static RoutedUICommand`, get only | To the start or end of the line. |
| `MoveToDocumentStart`, `MoveToDocumentEnd` | property | `static RoutedUICommand`, get only | To the start or end of the document. |

</details>

<details>
<summary><code>EditingCommands</code> members: select while moving</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SelectRightByCharacter`, `SelectLeftByCharacter` | property | `static RoutedUICommand`, get only | One character. |
| `SelectRightByWord`, `SelectLeftByWord` | property | `static RoutedUICommand`, get only | One word. |
| `SelectDownByLine`, `SelectUpByLine` | property | `static RoutedUICommand`, get only | One line. |
| `SelectDownByParagraph`, `SelectUpByParagraph` | property | `static RoutedUICommand`, get only | One paragraph. |
| `SelectDownByPage`, `SelectUpByPage` | property | `static RoutedUICommand`, get only | One page. |
| `SelectToLineStart`, `SelectToLineEnd` | property | `static RoutedUICommand`, get only | To the start or end of the line. |
| `SelectToDocumentStart`, `SelectToDocumentEnd` | property | `static RoutedUICommand`, get only | To the start or end of the document. |

</details>

An input method editor is a tool for typing languages with many characters. See [text input](../platform/text-input-and-ime.md).

> [!NOTE]
> **Loading has a fixed list.** `TextRange.Load` accepts only some formats and framework types. See [save and load](../documents/serialization.md).

## Fixed documents

These types hold pages with exact layout. See [fixed documents and XPS](../documents/fixed-documents-and-xps.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `FixedDocumentSequence` | class | Shows several fixed documents as one. | `References`, `DocumentPaginator`, `PrintTicket` |
| `FixedDocument` | class | Holds a list of pages. | `Pages`, `DocumentPaginator`, `PrintTicket` |
| `FixedPage` | class | Is one page with elements at exact positions. | `Children`, `GetLeft`, `SetLeft`, `GetTop`, `SetTop`, `GetRight`, `SetRight`, `GetBottom`, `SetBottom`, `GetNavigateUri`, `SetNavigateUri` (over `LeftProperty`, `TopProperty`, `RightProperty`, `BottomProperty`, `NavigateUriProperty`), `ContentBox`, `BleedBox` |
| `PageContent` | class | Stands for one page and can load it when needed. | `Child`, `Source`, `GetPageRoot`, `GetPageRootAsync`, `GetPageRootAsyncCancel` (cancels that request), `LinkTargets` |
| `PageContentCollection` | class | Holds the pages of a document. | `Add`, `Count`, indexer `[int pageIndex]` |
| `DocumentReference` | class | Points to one document inside a sequence. | `Source`, `GetDocument`, `SetDocument` |
| `DocumentReferenceCollection` | class | Holds the references of a sequence. | `Add`, `Count`, `CollectionChanged`, indexer `[int index]` |
| `Glyphs` | class | Draws exact glyphs, which are the shapes of letters in a font. | `FontUri`, `UnicodeString`, `Indices`, `OriginX`, `OriginY`, `Fill`, `BidiLevel` (text direction level), `CaretStops` (hex list of caret positions), `DeviceFontName`, `IsSideways` (rotated letters), `StyleSimulations` (fake bold or italic), `ToGlyphRun` (builds the glyph run) |
| `LinkTarget` | class | Names a place on a page that links can jump to. | `Name` |
| `LinkTargetCollection` | class | Holds link targets. | `Add`, `Remove`, indexer `[int index]` |
| `GetPageRootCompletedEventArgs` | class | Holds the page loaded in the background. | `Result` |
| `GetPageRootCompletedEventHandler` | delegate | Handles `PageContent.GetPageRootCompleted`. | Takes the sender and a `GetPageRootCompletedEventArgs` |

<details>
<summary><code>FixedPage</code>, <code>PageContent</code> and <code>DocumentReference</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FixedPage.Background` | property | `Brush` | Page color. The default is `Brushes.White`. |
| `FixedPage.ContentBox` | property | `Rect` | Area that holds the content. The default is `Rect.Empty`. |
| `FixedPage.BleedBox` | property | `Rect` | Area that printing may bleed into. The default is `Rect.Empty`. |
| `FixedDocumentSequence.PrintTicket` | property | `object` | Print settings. The default is `null`. |
| `PageContent.Source` | property | `Uri` | Where to load the page from. The default is `null`. |
| `PageContent.Child` | property | `FixedPage` | The inline page. Setting `Child` a second time throws `InvalidOperationException`. |
| `PageContent.GetPageRoot` | method | `FixedPage (bool forceReload)` | `GetPageRoot` throws `NotSupportedException` for an unsupported source, and `ApplicationException` for content that is not a fixed page. `GetPageRoot` throws `FileFormatException` for a source outside the XPS package of the page. It throws `ArgumentException` for a pack URI with a badly formed package or part name. |
| `PageContent.GetPageRootAsync` | method | `void (bool forceReload)` | `GetPageRootAsync` reports `ApplicationException` in the completed event. An unsupported source throws `NotSupportedException` on the dispatcher. `GetPageRootAsync` also reports `FileFormatException` there, for a source outside the XPS package of the page. A pack URI with a badly formed package or part name throws `ArgumentException` there too. |
| `DocumentReference.Source` | property | `Uri` | Where to load the document from. The default is `null`. |
| `DocumentReference.GetDocument` | method | `FixedDocument? (bool forceReload)` | `GetDocument` throws `NotSupportedException` for an unsupported source, and `ApplicationException` for the wrong content type. `GetDocument` throws `FileFormatException` for a source outside the current XPS package. It throws `IOException` for a missing application resource, and `WebException` for a `.xaml` file it cannot open. It throws `ArgumentException` for a pack URI with a badly formed package or part name. |

</details>

<details>
<summary><code>Glyphs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UnicodeString` | property | `string` | The text to draw. The default is an empty string. |
| `Indices` | property | `string` | Which glyphs to use and where. The default is an empty string. |
| `CaretStops` | property | `string` | Hex list of caret positions. The default is an empty string. |
| `FontUri` | property | `Uri` | The font file. The default is `null`. |
| `FontRenderingEmSize` | property | `double` | Font size. The default is `0`. |
| `OriginX`, `OriginY` | property | `double` | Start of the baseline. The default of both is `double.NaN`, which means not set. |
| `Fill` | property | `Brush` | Text color. The default is `null`. |
| `DeviceFontName` | property | `string` | Printer font name. The default is `null`. |
| `BidiLevel` | property | `int` | Text direction level. The default is `0`. |
| `IsSideways` | property | `bool` | Rotates the letters. The default is `false`. |
| `StyleSimulations` | property | `StyleSimulations` | Fake bold or italic. The default is `None`. |
| `ToGlyphRun` | method | `GlyphRun ()` | `ToGlyphRun` throws `ArgumentException` when `UnicodeString` and `Indices` are both empty. |

</details>

> [!IMPORTANT]
> **Limit: page sources.** `Source` on `PageContent` and `DocumentReference` accepts `.xaml` files, HTTP(S) XAML and parts of registered packages. Other sources throw `NotSupportedException`.

## Adorners

An adorner is a drawing placed on top of an element, such as a resize handle. See [adorners](../controls/adorners.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Adorner` | class | Is the base of your adorner. | `AdornedElement`, `IsClipEnabled`, `GetDesiredTransform` |
| `AdornerLayer` | class | Is the transparent layer that holds adorners. | `GetAdornerLayer`, `Add`, `Remove`, `GetAdorners`, `Update`, `AdornerHitTest` (the topmost adorner at a point) |
| `AdornerDecorator` | class | Creates an adorner layer around its child. | `AdornerLayer`, `Child` |

## Viewer converter

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ZoomPercentageConverter` | class | Shows a zoom number as percent text in a viewer template. | `Convert`, `ConvertBack` |

## Document structure (`DocumentStructures`)

The namespace `System.Windows.Documents.DocumentStructures` describes the reading order of fixed pages. A story is one flow of text, such as an article, that can cross pages. A story fragment is the part of a story on one page. RPF uses story fragments to order the text on a fixed page.

Most apps never create these types.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StoryFragments` | class | Holds all the story fragments of a page. | `Add` |
| `StoryFragment` | class | Holds one piece of a story. | `StoryName`, `FragmentName`, `FragmentType`, `Add` |
| `StoryBreak` | class | Marks where a story starts or stops. | Constructor |
| `BlockElement` | class | Is the base of structure parts. | Constructor |
| `SemanticBasicElement` | class | Is the base of parts that describe meaning. | Base class |
| `NamedElement` | class | Refers to an element on the page by name. | `NameReference` |
| `SectionStructure` | class | Groups parts into a section. | `Add` |
| `ParagraphStructure` | class | Groups page elements into a paragraph. | `Add` |
| `FigureStructure` | class | Groups page elements into a figure. | `Add` |
| `ListStructure` | class | Describes a list. | `Add` |
| `ListItemStructure` | class | Describes one list entry. | `Marker`, `Add` |
| `TableStructure` | class | Describes a table. | `Add` |
| `TableRowGroupStructure` | class | Describes a group of table rows. | `Add` |
| `TableRowStructure` | class | Describes one table row. | `Add` |
| `TableCellStructure` | class | Describes one table cell. | `ColumnSpan`, `RowSpan`, `Add` |

> [!WARNING]
> **Watch out: you can add but not loop.** These classes look like collections. A `foreach` over them throws `NotSupportedException`.

## Saving documents (`Serialization`)

Serialization means turning objects into bytes so you can store them. The namespace `System.Windows.Documents.Serialization` is a plug-in system for writers that save documents in a file format. For ordinary files, see [save and load](../documents/serialization.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SerializerProvider` | class | Lists the installed writers and creates one. | `InstalledSerializers`, `CreateSerializerWriter`, `RegisterSerializer`, `UnregisterSerializer` |
| `SerializerDescriptor` | class | Describes one installed writer. | `DisplayName`, `DefaultFileExtension`, `ManufacturerName`, `ManufacturerWebsite`, `IsLoadable`, `AssemblyName`, `AssemblyPath`, `AssemblyVersion`, `FactoryInterfaceName`, `WinFXVersion` (the framework assembly version), `CreateFromFactoryInstance` |
| `ISerializerFactory` | interface | Is what a plug-in implements to create writers. | `CreateSerializerWriter`, `DisplayName`, `DefaultFileExtension`, `ManufacturerName`, `ManufacturerWebsite` |
| `SerializerWriter` | class | Writes visuals or documents. | `Write`, `WriteAsync`, `CancelAsync`, `CreateVisualsCollator`, and the events `WritingPrintTicketRequired`, `WritingProgressChanged`, `WritingCompleted`, `WritingCancelled` |
| `SerializerWriterCollator` | class | Writes many visuals into one output. | `BeginBatchWrite`, `Write`, `EndBatchWrite`, `Cancel` |
| `WritingPrintTicketRequiredEventArgs` | class | Asks you for print settings. | `CurrentPrintTicket`, `CurrentPrintTicketLevel`, `Sequence` |
| `WritingPrintTicketRequiredEventHandler` | delegate | Handles that request. | Takes the sender and the event arguments |
| `WritingProgressChangedEventArgs` | class | Reports how far writing has got. | `Number`, `WritingLevel`, `ProgressPercentage` |
| `WritingProgressChangedEventHandler` | delegate | Handles progress. | Takes the sender and the event arguments |
| `WritingProgressChangeLevel` | enum | Says which part progress is about. | Values: `None`, `FixedDocumentSequenceWritingProgress`, `FixedDocumentWritingProgress`, `FixedPageWritingProgress` |
| `WritingCompletedEventArgs` | class | Reports that writing finished. | `Error`, `Cancelled` |
| `WritingCompletedEventHandler` | delegate | Handles completion. | Takes the sender and a `WritingCompletedEventArgs` |
| `WritingCancelledEventArgs` | class | Reports that writing was canceled. | `Error` |
| `WritingCancelledEventHandler` | delegate | Handles cancellation. | Takes the sender and a `WritingCancelledEventArgs` |

<details>
<summary><code>SerializerProvider</code> and <code>SerializerDescriptor</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SerializerProvider.CreateSerializerWriter` | method | `SerializerWriter (SerializerDescriptor serializerDescriptor, Stream stream)` | `CreateSerializerWriter` throws `ArgumentException` when the writer is not installed or cannot load. |
| `SerializerDescriptor.CreateFromFactoryInstance` | method | `static SerializerDescriptor (ISerializerFactory factoryInstance)` | `CreateFromFactoryInstance` throws `ArgumentException` when a name, website or file extension of the factory is `null`. |

</details>

On Windows, RPF reads the list of installed writers from the registry. On other systems, it reads a settings file. The list can be empty.

## Annotations

An annotation is a note added to a document without changing it. These notes are rarely used in new apps. See [annotations](../documents/annotations.md) for a working example.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AnnotationService` | class | Connects a document viewer to a note store. | `Enable`, `Disable`, `IsEnabled`, `Store`, `GetService` (the service of a viewer), `CreateHighlightCommand`, `CreateTextStickyNoteCommand`, `CreateInkStickyNoteCommand`, `ClearHighlightsCommand`, `DeleteStickyNotesCommand`, `DeleteAnnotationsCommand` |
| `AnnotationHelper` | class | Creates and removes notes on the selected text. | `CreateHighlightForSelection`, `CreateTextStickyNoteForSelection`, `GetAnchorInfo` |
| `Annotation` | class | Is one note. | `Id`, `AnnotationType`, `Anchors`, `Cargos`, `Authors`, `CreationTime`, `LastModificationTime`, `AnchorChanged`, `CargoChanged`, `AuthorChanged` |
| `AnnotationResource` | class | Holds one anchor or content part of a note. | `Name`, `ContentLocators`, `Contents` |
| `ContentLocatorBase` | class | Is the base of the address types. | `Clone` |
| `ContentLocator` | class | Is the address of a place in a document. | `Parts`, `StartsWith` |
| `ContentLocatorGroup` | class | Groups several addresses. | `Locators` |
| `ContentLocatorPart` | class | Is one step of an address. | `PartType`, `NameValuePairs` |
| `IAnchorInfo` | interface | Says where a note is attached now. | `Annotation`, `Anchor`, `ResolvedAnchor` |
| `TextAnchor` | class | Is the text range a note points to. | `BoundingStart`, `BoundingEnd` |
| `AnnotationDocumentPaginator` | class | Draws notes onto pages when you print. | Constructor |
| `AnnotationAction` | enum | Says what changed. | Values: `Added`, `Removed`, `Modified` |
| `AnnotationAuthorChangedEventArgs` | class | Holds a change to the authors. | `Action`, `Annotation`, `Author` |
| `AnnotationAuthorChangedEventHandler` | delegate | Handles that change. | Takes the sender and the event arguments |
| `AnnotationResourceChangedEventArgs` | class | Holds a change to an anchor or content. | `Action`, `Annotation`, `Resource` |
| `AnnotationResourceChangedEventHandler` | delegate | Handles that change. | Takes the sender and the event arguments |

<details>
<summary><code>Annotation</code> and locator members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Annotation` | constructor | `(XmlQualifiedName annotationType)`<br>`(XmlQualifiedName annotationType, Guid id, DateTime creationTime, DateTime lastModificationTime)` | The `Annotation` constructor throws `ArgumentException` for an empty type name or ID, or a change time before the creation time. |
| `Annotation.ReadXml` | method | `void (XmlReader reader)` | `ReadXml` throws `XmlException` for unexpected XML, and `FormatException` for a type name that is not `prefix:name`. |
| `Annotation.WriteXml` | method | `void (XmlWriter writer)` | `WriteXml` throws `InvalidOperationException` when the note has no type. |
| `AnnotationResource` | constructor | `(Guid id)` | The `AnnotationResource` constructor throws `ArgumentException` for an empty ID. |
| `AnnotationResource.ReadXml` | method | `void (XmlReader reader)` | `ReadXml` of `AnnotationResource` throws `XmlException` for unexpected XML. |
| `ContentLocator.ReadXml` | method | `void (XmlReader reader)` | `ReadXml` of `ContentLocator` throws `XmlException` for unexpected XML. |
| `ContentLocatorGroup.ReadXml` | method | `void (XmlReader reader)` | `ReadXml` of `ContentLocatorGroup` throws `XmlException` for unexpected XML. |
| `ContentLocatorPart` | constructor | `(XmlQualifiedName partType)` | The `ContentLocatorPart` constructor throws `ArgumentException` for an empty type name or namespace. |
| `AnnotationAuthorChangedEventArgs` | constructor | `(Annotation, AnnotationAction, object author)` | The `AnnotationAuthorChangedEventArgs` constructor throws `InvalidEnumArgumentException` for an unknown action. |
| `AnnotationResourceChangedEventArgs` | constructor | `(Annotation, AnnotationAction, AnnotationResource)` | The `AnnotationResourceChangedEventArgs` constructor throws `InvalidEnumArgumentException` for an unknown action. |

</details>

<details>
<summary><code>AnnotationService</code> and <code>AnnotationHelper</code> members</summary>

Every `AnnotationHelper` method below needs an enabled service and a viewer with a document.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AnnotationService` | constructor | `(DocumentViewerBase viewer)` and other forms | The `AnnotationService` constructor throws `ArgumentException` when the root is not a framework element or framework content element. |
| `AnnotationService.Disable` | method | `void ()` | `Disable` throws `InvalidOperationException` when the service is not enabled. |
| `CreateHighlightForSelection` | method | `static Annotation (AnnotationService, string author, Brush highlightBrush)` | `CreateHighlightForSelection` throws `ArgumentException` for a disabled service or a brush that is not solid, and `InvalidOperationException` for no document or an empty selection. |
| `CreateTextStickyNoteForSelection` | method | `static Annotation (AnnotationService, string author)` | `CreateTextStickyNoteForSelection` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for no document or an empty selection. |
| `CreateInkStickyNoteForSelection` | method | `static Annotation (AnnotationService, string author)` | `CreateInkStickyNoteForSelection` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for no document or an empty selection. |
| `ClearHighlightsForSelection` | method | `static void (AnnotationService)` | `ClearHighlightsForSelection` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for no document or an empty selection. |
| `DeleteTextStickyNotesForSelection` | method | `static void (AnnotationService)` | `DeleteTextStickyNotesForSelection` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for no document or no text selection. |
| `DeleteInkStickyNotesForSelection` | method | `static void (AnnotationService)` | `DeleteInkStickyNotesForSelection` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for no document or no text selection. |
| `GetAnchorInfo` | method | `static IAnchorInfo? (AnnotationService, Annotation)` | `GetAnchorInfo` throws `ArgumentException` for a disabled service, and `InvalidOperationException` for a viewer with no document. |

</details>

### Storage (`Annotations.Storage`)

An annotation store is the place where notes are saved.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AnnotationStore` | class | Is the base of note stores. | `AddAnnotation`, `DeleteAnnotation`, `GetAnnotation` (one note by ID), `GetAnnotations`, `Flush`, `AutoFlush`, `StoreContentChanged`, `AnchorChanged`, `CargoChanged`, `AuthorChanged`, `IsDisposed` (protected) |
| `XmlStreamStore` | class | Saves notes as XML in a stream. | `IgnoredNamespaces`, `WellKnownNamespaces`, `GetWellKnownCompatibleNamespaces` |
| `StoreContentAction` | enum | Says how the store changed. | Values: `Added`, `Deleted` |
| `StoreContentChangedEventArgs` | class | Holds that change. | `Action`, `Annotation` |
| `StoreContentChangedEventHandler` | delegate | Handles that change. | Takes the sender and a `StoreContentChangedEventArgs` |

<details>
<summary><code>XmlStreamStore</code> constructors</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `XmlStreamStore` | constructor | `(Stream stream)`<br>`(Stream stream, IDictionary<Uri, IList<Uri>> knownNamespaces)` | The `XmlStreamStore` constructor throws `ArgumentException` for a stream that cannot seek or a repeated namespace, and `XmlException` for bad annotation XML. |

</details>
