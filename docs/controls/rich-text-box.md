# RichTextBox

[Docs](../README.md) > [Controls](README.md) > RichTextBox

**In one line:** a `RichTextBox` is an editor for formatted text, such as bold words, lists and pictures.

It is the built-in WPF control for this. For plain text, use a [TextBox](text-box.md). For editing program code, use a dedicated code editor control.

The content is a `FlowDocument`, a kind of [flow document](../documents/README.md). [Flow documents](../documents/flow-documents.md) explains how to build one.

## Show an editor

```xml
<RichTextBox x:Name="Editor" AcceptsTab="True">
    <FlowDocument>
        <Paragraph>Dear <Bold>Sam</Bold>,</Paragraph>
    </FlowDocument>
</RichTextBox>
```

The user can type, select, undo and paste without extra code.

![A RichTextBox holding a short letter with a bold name, an italic word, a violet word and a bulleted list of two items.](../images/controls/rich-text-box-formatting.jpg)

## Read the text

Use a [`TextRange`](../documents/rich-text-editing.md) from the start of the document to its end.

```csharp
using System.Windows.Documents;

var all = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
string plainText = all.Text;
```

## Add formatting buttons

`EditingCommands` holds commands for formatting. `CommandTarget` is the element the command acts on.

```xml
<Button Content="Bold"
        Command="EditingCommands.ToggleBold"
        CommandTarget="{Binding ElementName=Editor}" />
```

See [commands](../fundamentals/commands.md).

## Format the selection in code

```csharp
using System.Windows.Documents;
using System.Windows.Media;

Editor.Selection.ApplyPropertyValue(TextElement.ForegroundProperty, Brushes.Red);
```

## Save and load

`TextRange` reads and writes plain text, XAML, XAML packages and [RTF](../documents/rich-text-editing.md). RTF is an old format. Use it to exchange files with word processors. A XAML package keeps pictures and WPF formatting, so prefer it for files only your app reads.

```csharp
using System.IO;

var range = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
await using var file = File.Create("letter.rtf");
range.Save(file, DataFormats.Rtf);
```

Call `Load` on a `TextRange` to read a file back. For a large file, read it into a `MemoryStream` without blocking the UI thread. Then call `Load` on the UI thread.

## Check spelling

Turn spell check on in C#.

> [!IMPORTANT]
> **Limit: set `SpellCheck.IsEnabled` in C#.** The portable XAML compiler does not accept it yet.

```csharp
SpellCheck.SetIsEnabled(Editor, true);
```

`GetSpellingError(position)` returns the error at a position. See [spell check](../documents/spell-check.md).

## Make links inside the editor work

> [!WARNING]
> **Watch out: links and controls ignore clicks.** Set `IsDocumentEnabled` so that [hyperlinks](hyperlink.md) and controls inside the document respond to the mouse.

```xml
<RichTextBox IsDocumentEnabled="True" />
```

## Members you use most

| Member | What it does |
| --- | --- |
| `Document` | The `FlowDocument` being edited. |
| `Selection` | The selected range. |
| `CaretPosition` | Where typing goes. |
| `TextChanged`, `SelectionChanged` | Raised on edits and selection moves. |
| `IsReadOnly` | Stops editing. |
| `GetPositionFromPoint(point, snapToText)` | Finds the position under a point. |
| `GetSpellingError(position)` | Returns the spelling error at a position. |
| `Undo()`, `Redo()` | Step through the history. |

## Observe the editor reactively

This example marks the window title after each edit.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IDisposable edits = Editor.ObserveTextChanged()
    .Subscribe(_ => Title = "Letter (edited)");
Closed += (_, _) => edits.Dispose();
```

`ObserveSelectionChanged()` and `ObserveIsDocumentEnabled()` work the same way.

> [!IMPORTANT]
> **Limit: some input method editor features are missing.** RPF does not yet show all colors and underlines of an [IME](../platform/text-input-and-ime.md). It does not support every reconversion command, which turns typed text back into IME choices.

## Go deeper

See the [`RichTextBox` reference row](../reference/system-windows-controls.md).

### How it works

`RichTextBox` derives from `TextBoxBase`. A new one holds a `FlowDocument` with one empty paragraph.

The template part `PART_ContentHost` must be a `ScrollViewer` or a `Decorator`. RPF puts its own view inside it, which draws the document. With a `ScrollViewer`, RPF makes it not focusable and lets the view do the scrolling.

A change block, made with `BeginChange` and `EndChange`, delays the events. At the end, `TextChanged` fires once with all the changes. Then `SelectionChanged` fires.

For undo, RPF keeps snapshots of the document. Setting `Document` clears the history.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `IsDocumentEnabled` | `bool` | `false` |
| `IsReadOnly` | `bool` | `false` |
| `IsReadOnlyCaretVisible` | `bool` | `false` |
| `AcceptsReturn` | `bool` | `true` |
| `AcceptsTab` | `bool` | `false` |
| `AutoWordSelection` | `bool` | `false` |
| `IsUndoEnabled` | `bool` | `true` |
| `UndoLimit` | `int` | `-1`, no limit |
| `SelectionOpacity` | `double` | `0.4` |
| `IsInactiveSelectionHighlightEnabled` | `bool` | `false` |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | `ScrollBarVisibility` | `Hidden` |

`AppendText` adds text at the end and keeps your selection.

#### Clipboard events

Copy raises `DataObject` setting and copying events. Paste raises the pasting event first. Set `CancelCommand()` there to block it.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentNullException` | `Document` or `CaretPosition` is set to `null`. |
| `ArgumentException` | The `Document` already belongs to another `RichTextBox`. |
| `ArgumentException` | `CaretPosition` belongs to another document. |
| `ArgumentException` | `UndoLimit` is below -1. |
| `InvalidOperationException` | Undo or redo inside a change block. |

`Undo` does nothing while `IsReadOnly` is `true`. Without `AcceptsReturn` or `AcceptsTab`, typed line breaks or tabs are removed.

### Threading

Use the editor, and its document, on the thread that created them.

### Performance

The mouse wheel moves three lines per step. Holding Shift scrolls sideways. A large document costs layout and undo memory. Turn `IsUndoEnabled` off for text you only load and show.

### Extend or replace it

`EditingCommands` drive editing. Added gestures include Ctrl+] and Ctrl+[ for font size. Ctrl+Shift+L makes bullets and Ctrl+Shift+N makes numbers. Ctrl+Shift+Z redoes.

Ctrl+Insert copies, Shift+Delete cuts, Shift+Insert pastes and Alt+Backspace undoes. UI Automation gets a `RichTextBoxAutomationPeer`.

### Source

- `src/RPF.PresentationFramework/RichTextBox.cs` and the other `RichTextBox.*.cs` files
- `src/RPF.PresentationFramework/TextBoxBase.cs`
- `src/RPF.PresentationFramework/TextEditorCommands.cs`

## See also

- [Rich text editing](../documents/rich-text-editing.md)
- [Document viewers](document-viewers.md) to read a document without editing.
