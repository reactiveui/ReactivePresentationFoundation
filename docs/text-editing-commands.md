# Text editing commands

`TextBox`, `RichTextBox` and `PasswordBox` handle the editing commands of WPF, so that an Edit menu or a formatting toolbar bound with `Command=` enables and disables, and the keys of the commands run the commands. The handlers live in internal types: `TextEditorCommands` registers class command bindings and class input bindings, and each control gives it an editing surface (`ITextEditSurface`) with the operations the control already has: move the caret, extend the selection, delete, insert, undo. A key press and a command execution run the same code. No public API is added.

The registration follows `TextEditor.RegisterCommandHandlers` of WPF 11.0.0: the text boxes register on `TextBoxBase` (the movement, selection, typing, undo and clipboard commands), the formatting commands on `RichTextBox` only, and the password box registers its own set on `PasswordBox`.

## Commands per control

| Command | TextBox | RichTextBox | PasswordBox | Enabled when |
|---|---|---|---|---|
| `ApplicationCommands.SelectAll` | yes | yes | yes | the control is enabled |
| `EditingCommands.MoveRight/LeftByCharacter`, `ByWord` | yes | yes | yes (a word is the whole password) | enabled, and not read-only unless `IsReadOnlyCaretVisible` |
| `EditingCommands.MoveDown/UpByLine`, `ByParagraph` | yes | yes | yes, with no effect (one line) | as above |
| `EditingCommands.MoveDown/UpByPage`, `SelectDown/UpByPage` | yes, scrolls | yes, scrolls | yes, with no effect | as above; the viewport scrolls by its height and the caret moves by the lines of a page in the same column (the start or end of the text when it cannot move that far) |
| `EditingCommands.MoveToLineStart/End`, `MoveToDocumentStart/End` | yes | yes | yes | as above |
| `EditingCommands.SelectRight/LeftByCharacter`, `ByWord`, `SelectDown/UpByLine`, `ByParagraph`, `ByPage`, `SelectToLineStart/End`, `SelectToDocumentStart/End` | yes | yes | yes | the control is enabled |
| `EditingCommands.Delete`, `Backspace`, `DeleteNextWord`, `DeletePreviousWord` | yes | yes | yes | always, as in WPF; running does nothing in a read-only control |
| `EditingCommands.EnterParagraphBreak`, `EnterLineBreak` | yes | yes (the line break enters a `LineBreak` element) | no | enabled, not read-only and `AcceptsReturn`; otherwise the key goes on to other handlers. In an empty list item the paragraph break ends the list or outdents the item |
| `EditingCommands.TabForward`, `TabBackward` | yes (enter a tab) | yes (indent or outdent at a paragraph start or with a selection, otherwise enter a tab) | no | `AcceptsTab`; otherwise the key moves the focus |
| `EditingCommands.ToggleInsert` | yes | yes | no (disabled) | enabled; switches overtype, and does nothing in a read-only control |
| `ApplicationCommands.Undo`, `Redo` | yes | yes | no | the undo stack (redo stack) is not empty and `IsUndoEnabled`; running does nothing in a read-only control |
| `ApplicationCommands.Cut`, `Copy`, `Paste` | yes | yes | paste only | as before: selection, read-only state, clipboard |
| `EditingCommands.ToggleBold`, `ToggleItalic`, `ToggleUnderline` | no | yes | no | always, as in WPF; running does nothing in a read-only control |
| `EditingCommands.IncreaseFontSize`, `DecreaseFontSize` | no | yes | no | as above; one point per step on each run of the selection, between one point and 1638 |
| `EditingCommands.AlignLeft`, `AlignCenter`, `AlignRight`, `AlignJustify` | no | yes | no | as above |
| `EditingCommands.ToggleBullets`, `ToggleNumbering`, `ToggleSubscript`, `ToggleSuperscript` | no | yes | no | always, as in WPF; running does nothing in a read-only control |
| `EditingCommands.IncreaseIndentation`, `DecreaseIndentation` | no | yes | no | enabled, not read-only and `AcceptsTab`, as in WPF |
| `EditingCommands.CorrectSpellingError`, `IgnoreSpellingError` | yes | yes | no | handled by the spell checking, unchanged |

Gestures are the ones of WPF. The commands carry their own gestures; the class input bindings add the ones that the commands do not carry: `Shift+Backspace` (Backspace), `Alt+Backspace` (Undo), `Ctrl+Insert` (Copy), `Shift+Delete` (Cut), `Shift+Insert` (Paste), `Ctrl+]` and `Ctrl+[` (font size), `Ctrl+Shift+L` and `Ctrl+Shift+N` (bullets, numbering), `Ctrl+T` and `Ctrl+Shift+T` (indentation). The rich text box also keeps `Ctrl+Shift+Z` for Redo, which WPF does not have (additive).

Movement without extension collapses a selection the way WPF does: by character to the edge it moves towards, by line and paragraph to the end it moves away from first. Word movement uses a word breaker adapted from `SelectionWordBreaker` (letters and digits, punctuation, blanks, line breaks, kana and ideographs one by one, apostrophes inside words); it does not use the Windows string type tables.

## Selection and caret properties

| Property | Effect |
|---|---|
| `TextBoxBase.IsInactiveSelectionHighlightEnabled` | the selection is drawn while `IsSelectionActive`, and without focus only when this is set |
| `TextBoxBase.SelectionTextBrush` | the selected text of a `TextBox` is drawn in this brush, also in lines that mix text directions; a `RichTextBox` draws it when the brush was set |
| `TextBoxBase.SelectionBrush`, `SelectionOpacity` | `TextBox` and `RichTextBox` draw the selection with them; the rich text box keeps its built-in highlight while both have their defaults |
| `TextBoxBase.CaretBrush` | the caret of `TextBox` and `RichTextBox` |
| `TextBoxBase.IsReadOnlyCaretVisible` | a read-only control draws its caret, and its caret movement commands run, only when this is set |
| `TextBoxBase.AutoWordSelection` | dragging with the pointer extends the selection by whole words (the pointer stays exact inside the word where the drag started; Ctrl+Shift switches it off). `TextBox` now selects by dragging as well |
| `FlowDocumentScrollViewer.IsSelectionEnabled` | `false` collapses the selection, makes `Selection` null, disables the selection and editing commands of the composed text editor and stops pointer selection |

## Lists and indentation

The commands change the block tree of the document of a `RichTextBox` in one undo unit and keep the selection; the text does not change. They follow `TextEditorLists` and `TextRangeEditLists` of WPF 11.0.0:

- `ToggleBullets` and `ToggleNumbering` turn the paragraphs of the selection into the items of a new `List` (`Disc` and `Decimal`). Toggling the same kind on list items takes the paragraphs out of the list again (the list is split around them); the other kind switches the marker style of the whole list. RPF additionally merges a new list, and a list whose marker style changes, with the list right before or after it when the marker styles are the same, which WPF does only after a paste.
- `IncreaseIndentation` on a list item nests it, with the items of the selection, in a sublist of the item before it (the first item cannot be nested); `DecreaseIndentation` moves it out of the sublist, or out of the list. On paragraphs that are no list items the first line indent changes first (0, then 20), then the leading margin by 20 pixels, and a selection of several paragraphs changes the leading margin of each. The margin does not go below zero.
- Tab and Shift+Tab indent and outdent when `AcceptsTab` is set and the caret is at the start of a paragraph or text is selected; otherwise they enter a tab. Enter in an empty list item outdents it, and takes it out of the list at the first level. Backspace at the start of a list item removes its marker (the paragraph joins the previous item as a continuation, or becomes a plain paragraph for the first item); at the start of an indented paragraph or of a later block of a list item it outdents.
- The commands are available as in WPF: bullets and numbering always, indentation when the control is enabled, editable and accepts tabs; running does nothing in a read-only control.

## Character commands

- `ToggleSubscript` and `ToggleSuperscript` set `Typography.Variants` on the selected runs (or on the typing that follows); `Typography.Variants` is now accepted by `TextRange.ApplyPropertyValue`. The shaping of RPF does not take the `subs` and `sups` features in a rich text box, so the text is drawn at two thirds of the font size with the baseline kept for superscript and lowered by the difference for subscript. WPF takes the glyphs of the font feature and draws nothing different without it; the fallback scale and shift are an RPF addition.
- `IncreaseFontSize` and `DecreaseFontSize` change each run of the selection by one point on its own, between one point and 1638, in one undo unit; with no selection they change the size of the typing that follows.
- `EnterLineBreak` (Shift+Enter) replaces the selection with a `LineBreak` element, which ends the line and not the paragraph; `EnterParagraphBreak` splits the paragraph.
- `SelectionTextBrush` is applied in a `RichTextBox` when it was set (locally, by a style or by a theme); the selected text is then drawn in it. With the default value the selected text keeps its own color, as the highlight of a rich text box is translucent. WPF draws the selected text of a rich text box in `SystemColors.HighlightTextBrush`; the property is read in WPF by the text box only, so this is additive.
- `ApplyFontSize`, `ApplyFontFamily`, `ApplyForeground`, `ApplyBackground` and the other internal commands of WPF are not public and not registered.

## Lists and typing in structures

- `RemoveListMarkers` (Ctrl+Shift+R) is registered in `RichTextBox` as an internal command of WPF; it turns the list items of the selection into paragraphs.
- Bullets, numbering and indentation work in the paragraphs of table cells, floaters and figures.
- Typing, paste, Delete, Backspace and Enter inside a table cell, a list item or a section change the text in place and keep the table, the list and the other cells (one undo unit); a range that crosses cells is handled as a cell range (see below). Paragraph breaks at the ends of a cell add a paragraph to the cell.
- The caret rests at the end of a paragraph and at the start of the next one as two stops, as in WPF. The editor offsets already differ there (the paragraph break takes two characters), and `RichTextBox.CaretPosition`, the selection endpoints and `GetPositionFromPoint` now resolve the offset at the end of a paragraph, and in front of a line break, to the insertion position at the end of the last run of that paragraph (`TextPointer.FromCaretOffset`: the forward insertion search is used unless it leaves the offset, then the backward one); before, the position moved into the next paragraph, so Delete at the end of a paragraph and Backspace at the start of one did nothing, and typing at the end of a paragraph after the caret was set by the position went into the next paragraph. Left, Right, Home, End, Up, Down, Shift+Right, Shift+Left, Enter, typing, Delete and Backspace now work across the boundary of paragraphs, list items and cells (RichTextBoxParagraphBoundaryCaretTests). The caret does not carry a `LogicalDirection` of its own: the pointers it hands out have forward gravity.
- Delete at the end of the last paragraph of a table cell, and Backspace at the start of the first paragraph of a cell, do not delete: they move the caret to the start of the next cell or the end of the previous one, and remove an empty paragraph that the caret leaves in front of or behind the table, as `TextEditorTyping.HandleDeleteWhenStructuralBoundaryIsCrossed` does. A `BlockUIContainer` boundary (`IsBlockUIContainerBoundaryCrossed`) is not handled that way yet.
- In a cell range selection the text of the selected cells is drawn in `SelectionTextBrush` when that brush was set.
- `FlowDirection` of the selection and of a caret is applied as a paragraph property and read back by `TextRange.GetPropertyValue`.

## Table commands

- `InsertTable` (Ctrl+Alt+Shift+T), `InsertRows` (R), `InsertColumns` (C), `DeleteRows` (no gesture), `DeleteColumns` (D), `MergeCells` (M) and `SplitCell` (S) are internal in WPF; RPF registers them in `RichTextBox` with the same gestures (Ctrl+Alt+Shift+key) and each runs as one undo unit. They are reachable through `EditingCommands` only inside the assembly.
- Rows and columns are inserted after the selection; cells that cross the edge grow, and cells that start in deleted rows and reach below are re-created in the next row. This differs from WPF in its handling of spanned cells.
- A text range whose ends are in different cells of one table is a table cell range, found as WPF's `TextRangeEditTables.BuildTableRange` does (`TextRange.IsTableCellRange`, internal): the anchor and moving positions are normalised to insertion positions, the outermost cells whose boundary the range crosses give a rectangle between their rows and columns (row and column spans widen it), and only cells that start in a row of the rectangle and lie inside its columns are part of it. A moving position at the very start of a cell to the right of the anchor cell leaves that cell out, a moving position at the end of a row selects up to its last cell, and the content of one cell that Tab selects is no cell range. The range has one segment per row of the rectangle: `Start` and `End` are the start of the first and the end of the last segment, `Text`, `GetPropertyValue`, `ApplyPropertyValue` and `Contains` use the segments only, `Text` separates the cells of a row with a tab and ends the row with a paragraph break (this tab rule applies to any range that holds the whole of a cell paragraph that another cell follows), `Load` of markup does nothing, a `Text` assignment clears the cells and inserts the text into the first cell. The rectangle is drawn as cell highlights. Delete clears the cells, typed text clears the first cell and is inserted there in one undo unit (the other selected cells keep their content), Enter does nothing, Tab collapses to the first cell, paste does nothing. Copy writes the rectangle as a table. Cell placement follows WPF: a cell whose `ColumnSpan` does not fit before a column that a row span of an earlier row keeps moves behind that column. A `TextSelection` keeps its own anchor and caret offsets as start and end, and the cells of the rectangle follow the direction of the anchor; the editor text offsets of the document are unchanged. Not done: the cross-table expansion of `BuildTableRange` that snaps both ends to row boundaries when a range starts or ends outside a table.

## Overtype and page movement

- `ToggleInsert` (the Insert key) switches overtype in `TextBox` and `RichTextBox`; it is not available in `PasswordBox` and does nothing in a read-only control. A typed character replaces the next text element (a letter with its marks, or a surrogate pair), except at the end of a line, a paragraph or the text, and except for the tab character, as in WPF. WPF shows no other caret in overtype mode (it only starts a text services extension), and neither does RPF.
- The page commands scroll the viewport by its height and move the caret by the lines of a page in the same column; at the last or first page they move to the end or the start of the text, as WPF does.
- Word movement and word deletion cross a word of more than 64 steps one step at a time, as `TextPointerBase.MoveToNextWordBoundary` of WPF does. In a `PasswordBox` the text of the word breaker is the mask character, so a password is one word of up to 64 characters, as in WPF.

## Not implemented

- `ApplicationCommands.CorrectionList`. `CopyFormat` and `PasteFormat` are registered and disabled, as in WPF.
- Splitting a cell vertically (`SplitCell` splits horizontally only, as in WPF), undo of the resizing of columns (RPF has no interaction that resizes columns, so there is nothing to undo), and the cross-table expansion of cell ranges (a range that starts or ends outside a table is not snapped to row boundaries).
- The HTML writer writes tables (`table`, `tbody`, `tr`, `td` with `colspan`, `rowspan`, border, padding and alignment) and lists (`ul`, `ol` with `start`, `li`) of a whole-document copy and of a copied cell range; a copy of a partial range that starts or ends inside a table or list still writes its paragraphs as flat text in every format. The strict HTML reader does not read the tables and lists back.
- `BlockUIContainer` has no text offset (WPF gives it one embedded-object position), so the editor offsets, undo snapshots, clipboard and text patterns do not count it.
- `ApplicationCommands.Delete` is not handled, as in WPF; `EditingCommands.Delete` is.
- Commands run without checking `IsKeyboardFocused` (WPF checks it for the break and tab commands), so a command source can drive a control that has no focus.
- Word movement and `AutoWordSelection` use the simplified word breaker above and not the re-entering heuristics of `TextSelection`.
- `TextRange.Text = ""` on a range that holds only a `LineBreak` does not remove the line break, so Delete in front of a line break (and Delete of a selected line break) leaves it in place; the caret itself rests in front of the line break.
- A change of the flow direction of a selection splits the lists it crosses before and after the touched items, as `TextRangeEditLists.SplitListsForFlowDirectionChange` does. RPF changes a touched top-level item as a whole, with its sublists, where WPF unindents nested items first.

Verified on Linux. Not verified on Windows or macOS.
