# Edit rich text

[Docs](../README.md) > [Documents](README.md) > Edit rich text

**In one line:** `RichTextBox` lets the user edit text with formatting, such as bold, colors, lists and tables.

## Add an editor

```xml
<StackPanel>
  <StackPanel Orientation="Horizontal">
    <Button Content="Bold" Command="EditingCommands.ToggleBold" CommandTarget="{Binding ElementName=Editor}" />
    <Button Content="Bullets" Command="EditingCommands.ToggleBullets" CommandTarget="{Binding ElementName=Editor}" />
    <Button Content="Undo" Command="ApplicationCommands.Undo" CommandTarget="{Binding ElementName=Editor}" />
  </StackPanel>
  <RichTextBox x:Name="Editor" Height="200" VerticalScrollBarVisibility="Auto">
    <FlowDocument>
      <Paragraph>Type your notes here.</Paragraph>
    </FlowDocument>
  </RichTextBox>
</StackPanel>
```

Each button asks the editor to run a command. `{Binding ElementName=Editor}` points each button at the editor. Keyboard shortcuts such as Ctrl+B and Ctrl+Z work without extra code.

`RichTextBox` is the built-in WPF editor for basic formatting. It is not a full word processor.

> [!TIP]
> **Use `TextBox` for plain text.** See [TextBox](../controls/text-box.md).

## Read and write the content

`Editor.Document` is a [flow document](README.md). The editor shows and changes that document.

> [!NOTE]
> **There is no plain `Text` property.** Read and write its text through `Document`.

> [!WARNING]
> **Watch out: a document can belong to only one `RichTextBox`.** Setting `Document` to one that another editor holds throws `ArgumentException`.

## Read and change the selection

`Editor.Selection` is the text the user has highlighted. It is a `TextSelection`, which is a kind of `TextRange`. A `TextRange` is a start and end position in a document.

```csharp
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

var selection = Editor.Selection;
selection.ApplyPropertyValue(TextElement.ForegroundProperty, Brushes.DarkRed);
selection.ApplyPropertyValue(TextElement.FontSizeProperty, 18.0);
```

`ApplyPropertyValue` takes a dependency property. If nothing is selected, the formatting applies to the next text the user types.

To turn bold on and off:

```csharp
var current = Editor.Selection.GetPropertyValue(TextElement.FontWeightProperty);
var next = current is FontWeight weight && weight == FontWeights.Bold ? FontWeights.Normal : FontWeights.Bold;
Editor.Selection.ApplyPropertyValue(TextElement.FontWeightProperty, next);
```

> [!WARNING]
> **Watch out: mixed formatting has no single value.** `GetPropertyValue` returns `DependencyProperty.UnsetValue` then. Check the type before you cast.

## Work with positions

A `TextPointer` is a position in a document. `ContentStart` and `ContentEnd` mark the whole document.

![A line of text with a Start TextPointer before the word quick and an End TextPointer after the word brown. The TextRange covers the text between them.](../images/documents/text-pointers-and-text-range.jpg)

```csharp
var whole = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
var plainText = whole.Text;

Editor.CaretPosition = Editor.Document.ContentEnd;
Editor.CaretPosition.InsertTextInRun(" Signed.");
```

The caret is the blinking cursor that shows where typing goes. `GetPositionAtOffset` counts symbols, not only characters. The start and end of an element each count as a symbol.

## Watch for changes

This example marks the document as changed when the user edits it.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

var changes = Editor.ObserveTextChanged()
    .Subscribe(_ => isDirty = true);

// When the view closes:
changes.Dispose();
```

`Editor.ObserveSelectionChanged()` reports a new selection. Use it to update toolbar buttons.

## Use editing commands

`EditingCommands` holds the standard editor actions. Common ones are:

| Command | Action |
|---|---|
| `ToggleBold`, `ToggleItalic`, `ToggleUnderline` | Change character style |
| `IncreaseFontSize`, `DecreaseFontSize` | Change size |
| `AlignLeft`, `AlignCenter`, `AlignRight`, `AlignJustify` | Align paragraphs |
| `ToggleBullets`, `ToggleNumbering` | Start or stop a list |
| `IncreaseIndentation`, `DecreaseIndentation` | Move paragraphs or list items |
| `EnterParagraphBreak`, `EnterLineBreak` | Add a new paragraph or line |

## Undo and group changes

`Editor.Undo()` and `Editor.Redo()` step through changes. `CanUndo` and `CanRedo` say whether there is anything to do.

Group several changes so one undo reverses them all:

```csharp
using (Editor.DeclareChangeBlock())
{
    Editor.Selection.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
    Editor.Selection.ApplyPropertyValue(TextElement.ForegroundProperty, Brushes.Navy);
}
```

`UndoLimit` caps the number of steps. `IsUndoEnabled` turns undo off. `ClearUndo()` forgets the history.

## Save and load

`TextRange.Save` and `TextRange.Load` write and read a stream. A `DataFormats` value picks the format.

RTF (Rich Text Format) is an older file format for formatted text. Use it to exchange text with word processors. For files that only your app reads, use `XamlPackage`.

| Format | Keeps | Notes |
|---|---|---|
| `DataFormats.XamlPackage` | Formatting and images | Best choice for your own app |
| `DataFormats.Xaml` | Formatting | Readable text, no image files |
| `DataFormats.Rtf` | Most formatting | Opens in many word processors |
| `DataFormats.Html` | A simple subset | An RPF extra: WPF cannot save or load it here |
| `DataFormats.Text`, `UnicodeText` | Words only | Formatting is lost |

```csharp
using System.IO;
using System.Windows;
using System.Windows.Documents;

await using var buffer = new MemoryStream();
new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd)
    .Save(buffer, DataFormats.XamlPackage);
await File.WriteAllBytesAsync(path, buffer.ToArray());
```

Load it again:

```csharp
var bytes = await File.ReadAllBytesAsync(path);
await using var input = new MemoryStream(bytes);
new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd)
    .Load(input, DataFormats.XamlPackage);
```

The stream is in memory, so file access does not block the UI thread. `CanSave(format)` and `CanLoad(format)` say whether a format works.

## Let users click links

> [!WARNING]
> **Watch out: links in an editor do not respond by default.** Set `IsDocumentEnabled="True"`. While the editor is not read-only, the user must also hold Ctrl. See [Format text inline](inline-text-formatting.md).

## Limits

- XAML loading creates only a fixed list of framework types. It rejects your own `clr-namespace` types.
- RTF does not keep every table setting, such as row borders and vertical cell alignment.
- RTF loading keeps PNG, JPEG and bitmap pictures. It drops Windows metafile pictures (`.wmf` and `.emf`), which some word processors use.
- HTML support is a subset. `Load` rejects style sheets, but paste ignores them. Only embedded PNG and JPEG images are kept.
- [Input method editor (IME)](../platform/text-input-and-ime.md) text, clipboard transfer between apps, and drag and drop can behave differently from WPF.
- On Linux with [Wayland](../platform/linux.md), the clipboard needs a visible, focused window. Copied data does not stay after your app exits.

## Go deeper

The types are [`RichTextBox`](../reference/system-windows-controls.md), [`TextPointer` and `TextRange`](../reference/system-windows-documents.md).

### How it works

A document is one sequence of symbols. Each character is one symbol. Each element start, element end and embedded control is one symbol too.

| Member | What it counts |
|---|---|
| `GetPositionAtOffset`, `GetOffsetToPosition` | Symbols |
| `GetTextInRun`, `GetTextRunLength` | Characters next to the position |
| `GetNextContextPosition` | Jumps over a whole text run or one other symbol |
| `GetNextInsertionPosition` | Places where the caret can go |

- A `TextPointer` moves with its content when the document changes.
- `LogicalDirection` says which side the pointer stays with when text is inserted at it.
- The document holds pointers weakly, so an unused pointer can be collected.
- `TextRange.Load` parses the whole stream first. A parse error leaves the old content in place.

### The undo stack

`RichTextBox` keeps one undo stack and one redo stack. Each entry is a copy of the blocks plus the selection.

- One edit makes one entry. Edits inside one change block make one entry together.
- A new edit clears the redo stack.
- Setting `Document` clears both stacks.
- `UndoLimit` is `-1` by default, which means no limit. `0` records nothing. A higher number drops the oldest entries.

### What each format keeps

| Format | `Save` writes | `Load` accepts |
|---|---|---|
| `Text`, `UnicodeText` | UTF-8 text | A byte order mark selects the encoding, otherwise UTF-8 |
| `Xaml` | Elements and formatting, no images | A fixed list of document elements in the WPF namespace |
| `XamlPackage` | XAML and images in a ZIP package | The same elements, plus packaged images |
| `Rtf` | Text, styles, lists, tables, links and images | The same, with the limits below |
| `Html` | A simple subset | Strict: only `meta` elements in the head |

XAML loading creates no objects from type names. It rejects directives, such as `x:Name`, and attached properties other than `Typography`. Links must be relative, `http`, `https` or `mailto`.

Copy puts plain text, RTF, XAML and HTML on the clipboard. It adds `XamlPackage` when the selection has images, and a bitmap for one selected image. Paste tries `XamlPackage`, XAML, RTF, HTML, then plain text.

### Exceptions and edge cases

| Exception | When |
|---|---|
| `ArgumentException` | Unknown format name, unreadable or unwritable stream, or a pointer from another document |
| `FormatException` | Bad input, or input over a limit |
| `NotSupportedException` | An element or feature the format cannot hold |
| `InvalidOperationException` | `Undo` or `Redo` inside a change block, or `EndChange` without `BeginChange` |

| Limit | Value |
|---|---|
| Size of a loaded stream or package | 32 MiB |
| XAML, RTF and HTML nesting depth | 128 |
| RTF tokens | 2,000,000 |
| RTF table depth and list levels | 16 and 8 |
| Parts in a XAML package | 1024 |

`Undo` returns `false` when the editor is read-only or the stack is empty.

> [!WARNING]
> **Watch out: gradient text breaks RTF.** Saving or copying text with a non-solid brush throws `NotSupportedException`. XAML output drops such a brush.

### Threading

Use the editor, its document and its pointers only on the thread that created them.

### Performance

- Each undo entry copies document content. Large documents cost more memory. Set `UndoLimit` to cap it.
- An edit that names the changed blocks lets the next undo entry share the other blocks.
- Wrap many edits in `DeclareChangeBlock` to get one entry and one `TextChanged` event.
- `Save` and `Load` hold the whole payload in memory. They are synchronous.

### Differences from WPF

- `Html` is an extra format in `TextRange.Save`, `Load`, copy and paste.
- Paste reads HTML from other apps leniently. Unknown elements and attributes are ignored.
### Source

- `src/RPF.PresentationFramework/RichTextBox.cs`
- `src/RPF.PresentationFramework/Documents/TextPointer.cs`
- `src/RPF.PresentationFramework/Documents/TextContainer.cs`
- `src/RPF.PresentationFramework/Documents/TextSymbolSnapshot.cs`
- `src/RPF.PresentationFramework/Documents/RichDocumentFormats.cs`
- `src/RPF.PresentationFramework/Documents/RichXamlCodec.cs`, `RichRtfCodec.cs`, `RichHtmlCodec.cs`, `RichXamlPackageCodec.cs`

## See also

- [Spell check](spell-check.md)
- [Find text in a document](text-search-and-find.md)
- [Flow documents](flow-documents.md)
- [RichTextBox](../controls/rich-text-box.md)
- [Commands](../fundamentals/commands.md)
- [Clipboard](../platform/clipboard.md)
- [Drag and drop](../platform/drag-and-drop.md)
