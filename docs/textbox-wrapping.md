# TextBox wrapping

`System.Windows.Controls.TextBox.TextWrapping` controls how editable text is split into visual lines. Its default is `TextWrapping.NoWrap`.

| Value | Behavior |
| --- | --- |
| `NoWrap` | Only explicit line breaks create another line. Text can extend beyond the content viewport and is clipped when drawn. |
| `Wrap` | Uses whitespace boundaries where available, and can split a long word at a Unicode text-element boundary. A text element wider than the viewport can still overflow. |
| `WrapWithOverflow` | Wraps at whitespace boundaries and allows an unbroken word to exceed the viewport width. |

Wrapping keeps whitespace in the editable line slices; it does not trim or rewrite `Text`. Trailing whitespace can extend beyond the viewport. An unconstrained, infinite width does not introduce soft wraps.

## Example

```csharp
using System.Windows;
using System.Windows.Controls;

var editor = new TextBox
{
    Text = "Write a message here. Long messages wrap as the editor narrows.",
    TextWrapping = TextWrapping.Wrap,
    Padding = new Thickness(6),
};
```

Place the editor in a parent that supplies a finite layout width. Use `WrapWithOverflow` when long identifiers should remain intact, or `NoWrap` for a single visual row per explicit line. Wrapping itself does not insert newline characters or enable entry of newlines; configure `AcceptsReturn` separately when users should be able to enter them.

## Property identity and layout

`TextBox.TextWrappingProperty` adds an owner to `TextBlock.TextWrappingProperty`, so both fields refer to the same dependency property. The shared validation accepts only `NoWrap`, `Wrap`, and `WrapWithOverflow`; an undefined enum value is rejected. TextBox supplies its own metadata: the default is `NoWrap`, and changes affect measurement. Sharing the property does not mean TextBox uses TextBlock's display-line implementation: editable lines must preserve their source ranges.

Measurement uses the available width minus the left and right padding and border. Rendering uses the arranged width with the same subtraction. Finite content widths are clamped to zero. Keyboard and pointer layout use that arranged content width once the editor has been arranged, including when it is zero because the control is zero-width or its chrome consumes all available width. Under `Wrap`, non-whitespace text can therefore occupy one text element per visual line even at zero content width; the drawing clip can hide those lines horizontally.

Before the first arrangement, keyboard and pointer input use an unconstrained width. This fallback does not apply to an editor that has actually been arranged at zero content width. A prior measurement alone does not establish the input viewport.

## Visual lines and source positions

A soft wrap is a display boundary, not a character in `Text`. Each visual line retains its original UTF-16 start offset and length, plus whether it ends an explicit paragraph. `CaretIndex`, `SelectionStart`, `SelectionLength`, and `SelectedText` continue to refer to the original string. Wrap boundaries follow Unicode text elements so the wrapper does not split a surrogate pair or combining sequence.

Explicit paragraphs are separated by `\n`; a `\r` immediately before a paragraph's end is omitted from its displayed slice, including a trailing `\r` at the end of the string. These characters remain in the source and count toward offsets. Empty paragraphs and a final newline retain an empty visual line. A paragraph whose final whitespace has already produced a line does not receive an additional empty soft-wrapped line.

At a soft boundary, the end of one visual line and the start of the next share one source offset. The caret tracks which visual position is active, called its affinity. Clicking the end of the preceding line or pressing `End` on it keeps the caret on that line. Horizontal navigation can move between those two visual positions without changing `CaretIndex` before advancing through the text.

`Home` and `End` move to the current visual line's start and end. `Control+Home` and `Control+End` move to the document's start and end. Up and Down move to the adjacent visual line using the current UTF-16 column, clamped to the target line and adjusted to a text-element boundary. This is column-based navigation rather than preservation of a horizontal pixel coordinate. Landing at a soft line end preserves that line's end affinity.

Pointer input chooses a visual row and a text-element boundary using measured prefix widths, then converts the result back to a source offset. Selection rendering intersects the source selection with each visual line and draws a rectangle for each nonempty intersection. A selection can span several visual lines without adding any characters to `SelectedText`.

## Scope and verification

The implementation uses `TextServices` measurement and the framework's drawing commands. It does not establish complete text-engine, IME, or native WPF rendering fidelity. A custom `TextServices.Measurer` that reenters editor layout can alter shared layout state; this behavior is a known limitation.

Repository tests cover shared property validation, source-offset mapping, selection drawing, soft-boundary caret affinity, arranged zero content widths, and input before arrangement. Additional published fixture checks exercise overflow whitespace, visual Home/End and vertical navigation, trailing carriage returns, and infinite measurement. The final frozen actor1642 passes 26 focused cases with no failures or skips on actual .NET 10.0.13. Raw selected-member metadata equals official WPF 10.0.13, rejects all 107 contract-leaf mutations, and the genuine-reference caller passes. Complete changed-method coverage is 262/264 executable lines (99.24%) and 155/158 branches (98.10%), passing the 98% gate while retaining defensive and reentrant gaps. See the [accepted validation dossier](validation/textbox-wrapping-2026-10-17/README.md) for receipts and retained earlier attempts. Coverage review must retain the complete four-file production scope (`TextBlock.cs`, `TextBox.cs`, `TextBoxLineLayout.cs`, and `TextBoxVisualLine.cs`), including initializers and new files, with the source-derived branch fallback retained rather than clipping the denominator.
