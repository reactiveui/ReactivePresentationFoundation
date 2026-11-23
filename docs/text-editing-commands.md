# Text editing commands

`TextBox`, `RichTextBox` and `PasswordBox` handle the editing commands of WPF, so that an Edit menu or a formatting toolbar bound with `Command=` enables and disables, and the keys of the commands run the commands. The handlers live in internal types: `TextEditorCommands` registers class command bindings and class input bindings, and each control gives it an editing surface (`ITextEditSurface`) with the operations the control already has: move the caret, extend the selection, delete, insert, undo. A key press and a command execution run the same code. No public API is added.

The registration follows `TextEditor.RegisterCommandHandlers` of WPF 11.0.0: the text boxes register on `TextBoxBase` (the movement, selection, typing, undo and clipboard commands), the formatting commands on `RichTextBox` only, and the password box registers its own set on `PasswordBox`.

## Commands per control

| Command | TextBox | RichTextBox | PasswordBox | Enabled when |
|---|---|---|---|---|
| `ApplicationCommands.SelectAll` | yes | yes | yes | the control is enabled |
| `EditingCommands.MoveRight/LeftByCharacter`, `ByWord` | yes | yes | yes (a word is the whole password) | enabled, and not read-only unless `IsReadOnlyCaretVisible` |
| `EditingCommands.MoveDown/UpByLine`, `ByParagraph`, `ByPage` | yes | yes | yes, with no effect (one line) | as above |
| `EditingCommands.MoveToLineStart/End`, `MoveToDocumentStart/End` | yes | yes | yes | as above |
| `EditingCommands.SelectRight/LeftByCharacter`, `ByWord`, `SelectDown/UpByLine`, `ByParagraph`, `ByPage`, `SelectToLineStart/End`, `SelectToDocumentStart/End` | yes | yes | yes | the control is enabled |
| `EditingCommands.Delete`, `Backspace`, `DeleteNextWord`, `DeletePreviousWord` | yes | yes | yes | always, as in WPF; running does nothing in a read-only control |
| `EditingCommands.EnterParagraphBreak`, `EnterLineBreak` | yes | yes | no | enabled, not read-only and `AcceptsReturn`; otherwise the key goes on to other handlers |
| `EditingCommands.TabForward`, `TabBackward` | yes (enter a tab) | yes (enter a tab) | no | `AcceptsTab`; otherwise the key moves the focus |
| `EditingCommands.ToggleInsert` | no (disabled) | no (disabled) | no (disabled) | never; overtype mode does not exist |
| `ApplicationCommands.Undo`, `Redo` | yes | yes | no | the undo stack (redo stack) is not empty and `IsUndoEnabled`; running does nothing in a read-only control |
| `ApplicationCommands.Cut`, `Copy`, `Paste` | yes | yes | paste only | as before: selection, read-only state, clipboard |
| `EditingCommands.ToggleBold`, `ToggleItalic`, `ToggleUnderline` | no | yes | no | always, as in WPF; running does nothing in a read-only control |
| `EditingCommands.IncreaseFontSize`, `DecreaseFontSize` | no | yes | no | as above; one point per step, when the selection has one size |
| `EditingCommands.AlignLeft`, `AlignCenter`, `AlignRight`, `AlignJustify` | no | yes | no | as above |
| `EditingCommands.ToggleBullets`, `ToggleNumbering`, `IncreaseIndentation`, `DecreaseIndentation`, `ToggleSubscript`, `ToggleSuperscript` | no | disabled | no | never; see below |
| `EditingCommands.CorrectSpellingError`, `IgnoreSpellingError` | yes | yes | no | handled by the spell checking, unchanged |

Gestures are the ones of WPF. The commands carry their own gestures; the class input bindings add the ones that the commands do not carry: `Shift+Backspace` (Backspace), `Alt+Backspace` (Undo), `Ctrl+Insert` (Copy), `Shift+Delete` (Cut), `Shift+Insert` (Paste), `Ctrl+]` and `Ctrl+[` (font size), `Ctrl+Shift+L` and `Ctrl+Shift+N` (bullets, numbering), `Ctrl+T` and `Ctrl+Shift+T` (indentation). The rich text box also keeps `Ctrl+Shift+Z` for Redo, which WPF does not have (additive).

Movement without extension collapses a selection the way WPF does: by character to the edge it moves towards, by line and paragraph to the end it moves away from first. Word movement uses a word breaker adapted from `SelectionWordBreaker` (letters and digits, punctuation, blanks, line breaks, kana and ideographs one by one, apostrophes inside words); it does not use the Windows string type tables.

## Selection and caret properties

| Property | Effect |
|---|---|
| `TextBoxBase.IsInactiveSelectionHighlightEnabled` | the selection is drawn while `IsSelectionActive`, and without focus only when this is set |
| `TextBoxBase.SelectionTextBrush` | the selected text of a `TextBox` is drawn in this brush (lines that mix text directions are not) |
| `TextBoxBase.SelectionBrush`, `SelectionOpacity` | `TextBox` and `RichTextBox` draw the selection with them; the rich text box keeps its built-in highlight while both have their defaults |
| `TextBoxBase.CaretBrush` | the caret of `TextBox` and `RichTextBox` |
| `TextBoxBase.IsReadOnlyCaretVisible` | a read-only control draws its caret, and its caret movement commands run, only when this is set |
| `TextBoxBase.AutoWordSelection` | dragging with the pointer extends the selection by whole words (the pointer stays exact inside the word where the drag started; Ctrl+Shift switches it off). `TextBox` now selects by dragging as well |
| `FlowDocumentScrollViewer.IsSelectionEnabled` | `false` collapses the selection, makes `Selection` null, disables the selection and editing commands of the composed text editor and stops pointer selection |

## Not implemented

- Lists and indentation (`ToggleBullets`, `ToggleNumbering`, `IncreaseIndentation`, `DecreaseIndentation`) and `ToggleSubscript`, `ToggleSuperscript`: the document model of RPF has no list editing and `Typography.Variants` is not a formatting property of the editor. The commands are registered and disabled, so a toolbar shows them disabled.
- `EnterLineBreak` enters a paragraph break in a `RichTextBox` (no `LineBreak` element is inserted); `TabForward` in a rich text box inserts a tab and does not indent paragraphs.
- Font size changes apply when the selection has one font size; WPF changes each run on its own.
- `ToggleInsert` (overtype), `ApplicationCommands.CorrectionList`, `CopyFormat` and `PasteFormat`, table commands.
- `ApplicationCommands.Delete` is not handled, as in WPF; `EditingCommands.Delete` is.
- Commands run without checking `IsKeyboardFocused` (WPF checks it for the break and tab commands), so a command source can drive a control that has no focus.
- Word movement and `AutoWordSelection` use the simplified word breaker above and not the re-entering heuristics of `TextSelection`.
- Page movement moves the caret by the number of lines that fit the viewport and does not scroll.
- `SelectionTextBrush` is not applied in a `RichTextBox`.

Verified on Linux. Not verified on Windows or macOS.
