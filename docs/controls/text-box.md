# TextBox

[Docs](../README.md) > [Controls](README.md) > TextBox

**In one line:** A `TextBox` lets the user type and edit plain text, such as a name.

Use it for names, search words and notes.

## Show a text box

```xml
<TextBox x:Name="NameBox" />
```

## Read and set the text

```csharp
string name = NameBox.Text;
NameBox.Text = "Alex";
NameBox.Clear();
```

Bind `Text` to keep it equal to your data.

```xml
<TextBox Text="{Binding Name, UpdateSourceTrigger=PropertyChanged, Delay=300}" />
```

> [!WARNING]
> **Watch out: late updates.** Without `UpdateSourceTrigger=PropertyChanged`, your data updates only when the box loses focus.

`Delay` waits that many milliseconds after the last key. See [data binding](../data/data-binding.md).

## Limit what the user types

```xml
<TextBox x:Name="CodeBox" MaxLength="10" CharacterCasing="Upper" />
```

`MaxLength` limits typing and pasting. Zero means no limit.

To allow digits only, handle `PreviewTextInput` in C#. This event is raised before the box accepts typed text. Set `Handled` to stop the text.

> [!IMPORTANT]
> **Limit: some settings need C#.** The portable XAML compiler does not accept `MinLines`, `MaxLines`, `SpellCheck.IsEnabled` or `PreviewTextInput` yet.

```csharp
using System.Linq;
using System.Windows.Input;

public MainWindow()
{
    InitializeComponent();
    CodeBox.PreviewTextInput += OnDigitsOnly;
}

private static void OnDigitsOnly(object sender, TextCompositionEventArgs e) =>
    e.Handled = !e.Text.All(char.IsAsciiDigit);
```

> [!WARNING]
> **Watch out: pasting skips the check.** `PreviewTextInput` does not see pasted text. Check the value again before you use it.

> [!TIP]
> Blocking keys is rarely the best way to check input. **Accept the text and show an error** through [validation](../data/validation.md).

## Allow several lines

`AcceptsReturn` lets Enter start a new line. `MinLines` and `MaxLines` set the height in lines.

```xml
<TextBox x:Name="NotesBox"
         AcceptsReturn="True"
         TextWrapping="Wrap"
         VerticalScrollBarVisibility="Auto" />
```

```csharp
NotesBox.MinLines = 3;
NotesBox.MaxLines = 6;
```

> [!WARNING]
> **Watch out: line counts can be ignored.** With the default theme, `MinLines` and `MaxLines` do not change the height. Set `MinHeight` or `Height` instead.

`AcceptsTab` lets Tab type a tab character.

## Select text

The [caret](../documents/rich-text-editing.md) marks where typing goes.

![A text box holding "Hello world" with "world" selected, labeled with SelectionStart, SelectionLength and CaretIndex.](../images/controls/text-box-selection-and-caret.jpg)

```csharp
NameBox.Focus();
NameBox.Select(0, 4);          // start, length
string picked = NameBox.SelectedText;
NameBox.SelectAll();
NameBox.CaretIndex = NameBox.Text.Length;
```

`SelectionChanged` is raised when the selection or caret moves.

## Undo and redo

The box records edits, so Ctrl+Z works without extra code.

```csharp
if (NameBox.CanUndo)
{
    NameBox.Undo();
}

using (NameBox.DeclareChangeBlock())
{
    NameBox.Text = "Title";
    NameBox.AppendText(": draft");
}
```

Edits inside a change block undo as one step. `IsUndoEnabled` turns undo off. `UndoLimit` caps the history.

## Check spelling

Turn spell check on in C#. Set the language of the box to choose the dictionary.

```csharp
using System.Windows.Markup;

SpellCheck.SetIsEnabled(NotesBox, true);
NotesBox.Language = XmlLanguage.GetLanguage("en-US");
```

Misspelled words get a red underline. The right-click menu offers suggestions. `GetSpellingError(index)` returns the error at a character position.

Windows and macOS use the spelling service of the system first. Linux uses Hunspell dictionaries, which are word list files. Install the dictionary for your language. See [spell check](../documents/spell-check.md).

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Text` | The content. |
| `TextChanged` | Raised when the text changes. |
| `SelectionStart`, `SelectionLength`, `SelectedText` | The selection. |
| `CaretIndex` | The caret position. |
| `IsReadOnly` | The user can select and copy but not edit. |
| `TextWrapping`, `TextAlignment` | Line layout. |
| `Copy()`, `Cut()`, `Paste()` | Clipboard actions. |
| `LineCount`, `GetLineText(i)` | Read the lines as they are drawn. |
| `ScrollToEnd()`, `ScrollToLine(i)` | Scroll to a place. |

## Observe the text reactively

This example enables a button only when the box has text.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IDisposable text = NameBox.ObserveText()
    .Subscribe(value => SaveButton.IsEnabled = value.Length > 0);
Closed += (_, _) => text.Dispose();
```

This assumes a `Button` named `SaveButton`.

| Observable | Gives |
| --- | --- |
| `ObserveText()` | The text. |
| `ObserveTextChanged()` | The data of each `TextChanged` event. |
| `ObserveSelectionChanged()` | Each selection change. |
| `ObserveIsReadOnly()`, `ObserveMaxLength()` | Those properties. |

## Supply your own dictionaries

This applies to apps that use the [Portable backend](../getting-started/backends-and-platforms.md). Add a folder of Hunspell `.aff` and `.dic` files:

```csharp
using System.IO;
using RPF.Text;

SpellCheckDictionaries.AddSearchDirectory(Path.Combine(AppContext.BaseDirectory, "Dictionaries"));
```

A custom word list goes in `SpellCheck.CustomDictionaries`, as in WPF.

## Know the typing limits

- RPF does not yet show all [input method editor (IME)](../platform/text-input-and-ime.md) colors and underlines. It does not support all reconversion commands. Reconversion turns typed text back into IME choices.
- On Linux, RPF cannot always report the exact IME state.

## Go deeper

See the [reference row](../reference/system-windows-controls.md) for `TextBox`.

### How it works

`TextBox` keeps the text, a selection anchor and a caret position. The default template puts a `ScrollViewer` named `PART_ContentHost` inside a border. The box draws its own lines inside that host.

Each paragraph is laid out on its own and cached by its text. An edit lays out only the changed paragraph. Only the visible lines are drawn.

A typed character goes through these steps:

1. `PreviewKeyDown`, `KeyDown`, `PreviewTextInput` and `TextInput` run.
2. `CharacterCasing` and `MaxLength` are applied.
3. `Text` changes, so a `PropertyChanged` binding updates its source.
4. `TextChanged` is raised.
5. `SelectionChanged` is raised.

### The editing model

`CaretIndex` and selection positions count UTF-16 code units. They never split a text element, such as an emoji. A position inside one moves to its edge.

Setting `Text` from code resets the caret to 0 and clears undo history. Inside a change block, that assignment is one undo step instead.

`CharacterCasing` and `MaxLength` apply to typing and pasting only. They use the current culture. Code that sets `Text`, `SelectedText` or calls `AppendText` is not limited.

| Behavior | Rule |
| --- | --- |
| Undo | Stores the full text for each step. Typed characters merge into one step while the caret stays put. |
| `UndoLimit` | -1 means no limit. 0 turns recording off. |
| Change block | `TextChanged` and `SelectionChanged` wait until the outer block ends. |
| Overtype | The Insert key switches it. |
| Drag and drop | Dragging selected text moves it, or copies it from a read-only box. |
| Copy and paste | `DataObject` copying, setting-data and pasting events can cancel or change them. |

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `TextWrapping` | `TextWrapping` | `NoWrap` | Line breaking. |
| `AcceptsReturn`, `AcceptsTab` | `bool` | `false` | Enter and Tab type characters. |
| `IsReadOnly`, `IsReadOnlyCaretVisible` | `bool` | `false` | Blocks edits. Shows a caret anyway. |
| `MinLines`, `MaxLines` | `int` | 1, `int.MaxValue` | Line limits for a box without a template. |
| `IsUndoEnabled`, `UndoLimit` | `bool`, `int` | `true`, -1 | Undo history. |
| `AutoWordSelection` | `bool` | `false` | A drag selects whole words. |
| `CaretBrush` | `Brush` | `null` | `null` uses `Foreground`. |
| `SelectionBrush`, `SelectionTextBrush` | `Brush` | System highlight colors | Selection look. |
| `SelectionOpacity` | `double` | 0.4 | Selection strength. |
| `IsInactiveSelectionHighlightEnabled` | `bool` | `false` | Shows the selection without focus. |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | `ScrollBarVisibility` | `Hidden` | Scroll bars. |

Line members such as `GetLineText`, `GetRectFromCharacterIndex` and `ScrollToLine` use the drawn lines.

### Keyboard and accessibility

| Keys | Effect |
| --- | --- |
| Arrows, Home, End, Page Up, Page Down | Move. Add Shift to select. |
| Ctrl with Left or Right | Move by word. |
| Ctrl with Home or End | Go to the start or end. |
| Ctrl+Backspace, Ctrl+Delete | Delete a word. |
| Alt+Backspace | Undo. |
| Ctrl+Insert, Shift+Delete, Shift+Insert | Copy, cut, paste. |

The shortcuts are the same on every system. RPF registers no separate macOS set. The automation peer reports the `Edit` control type and the `Value`, `Text` and `Scroll` patterns.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Negative `start` or `length` in `Select` | `ArgumentOutOfRangeException`. |
| Negative `MaxLength` | `ArgumentOutOfRangeException`. |
| `MinLines` or `MaxLines` below 1, or `UndoLimit` below -1 | `ArgumentException`. |
| A line or character index outside the text | `ArgumentOutOfRangeException`. |
| `NaN` scroll offset | `ArgumentOutOfRangeException`. |
| `EndChange` with no open block | `InvalidOperationException`. |
| `Undo` or `Redo` inside a change block | `InvalidOperationException`. |
| `Select` past the end | Stops at the end. |

`Select` raises `SelectionChanged` even when nothing moves.

> [!WARNING]
> **Watch out: undo stays after you turn it off.** Setting `IsUndoEnabled` to `false` keeps the old history. Code that calls `Undo()` can still restore it.

> [!WARNING]
> **Watch out: lowering the limit.** A smaller `UndoLimit` does not trim history that already exists.

### Threading

Editing methods such as `Select`, `Undo`, `Paste` and `AppendText` check the thread. Call them on the UI thread.

### Performance

Each keystroke builds a new string, and each undo step keeps a full copy of the text. For large text, set `UndoLimit` to a small number before the user starts typing.

### Extend or replace it

| Part | Type | Job |
| --- | --- | --- |
| `PART_ContentHost` | `ScrollViewer` or `Decorator` | Holds the drawn text. |

Without that part, the box draws its text itself. The template can use the `Focused`, `Unfocused`, `Normal`, `MouseOver`, `Disabled` and `ReadOnly` states.

Spell-check dictionary folders are searched in this order: the ones you add, then the system folders. Linux uses `~/.local/share/hunspell`, `XDG_DATA_DIRS` and `/usr/share/myspell`. macOS uses `Library/Spelling`.

### Differences from WPF

- Double-click and triple-click do not select a word or a paragraph.
- Shift with a click does not extend the selection.
- The caret does not blink.
- `MinLines` and `MaxLines` have no effect with the default template.
- Undo history is not cleared when `IsUndoEnabled` turns off.

### Source

- `src/RPF.PresentationFramework/TextBox.cs` and its `TextBox.*.cs` files
- `src/RPF.PresentationFramework/TextBoxBase.cs` and its `TextBoxBase.*.cs` files
- `src/RPF.PresentationFramework/TextEditorCommands.cs`
- `src/RPF.PresentationFramework/Spelling/`

## See also

- [Validation](../data/validation.md)
- [PasswordBox](password-box.md) for secrets.
- [RichTextBox](rich-text-box.md) for formatted text.
- [Text input and IME](../platform/text-input-and-ime.md)
