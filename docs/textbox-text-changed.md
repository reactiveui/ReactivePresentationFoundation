# TextBox.TextChanged order

As in WPF, `TextBox` raises `TextChanged` after the caret and the selection are updated. A handler called for typed text,
pasted text, a deletion, a replaced `SelectedText`, `Clear`, `Undo` or `Redo` sees `SelectionStart` and `SelectionLength`
behind the edit. `SelectionChanged` follows `TextChanged`, as before.

A change of the `Text` property that is not an edit (a direct assignment, a binding) raises the event at once, after the caret
and the anchor are clamped to the new text.

Verified on Linux. Not verified on Windows or macOS.
