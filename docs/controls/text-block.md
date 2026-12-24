# TextBlock

[Docs](../README.md) > [Controls](README.md) > TextBlock

**In one line:** A `TextBlock` shows text that the user reads but does not edit.

It is the best practice in WPF for showing plain text. Use a [Label](label.md) only to give another control a shortcut key.

## Show text

```xml
<TextBlock x:Name="Greeting" Text="Hello" FontSize="24" />
```

```csharp
Greeting.Text = "Good morning";
```

![The same sentence in three boxes of equal width. NoWrap cuts it off, Wrap uses two lines, and CharacterEllipsis ends it with three dots.](../images/controls/text-block-wrapping-and-trimming.jpg)

> [!IMPORTANT]
> **Limit: no selection or copying.** The user cannot select or copy text in a `TextBlock`. Use a read-only [TextBox](text-box.md) for that.

## Wrap long text

Text stays on one line by default. Set `TextWrapping` to move long text onto new lines.

```xml
<TextBlock TextWrapping="Wrap" Text="A long sentence that needs more than one line." />
```

## Cut off text that does not fit

`TextTrimming` adds "..." where the text is cut.

> [!IMPORTANT]
> **Limit: set `TextTrimming` in C#.** The portable XAML compiler does not accept `TextTrimming` yet.

```xml
<TextBlock x:Name="FileName" Width="120" Text="A very long file name.txt" />
```

```csharp
FileName.TextTrimming = TextTrimming.CharacterEllipsis;
```

## Mix styles in one paragraph

A `TextBlock` can hold [inlines](../documents/flow-documents.md), such as `Bold`, `Italic` or `Run`.

```xml
<TextBlock TextWrapping="Wrap">
    Press <Bold>Save</Bold> to keep your work.
    <LineBreak />
    <Run Foreground="Red" Text="Unsaved changes are lost." />
</TextBlock>
```

You can also put a [Hyperlink](hyperlink.md) among the inlines.

## Change inlines in code

```csharp
using System.Windows.Documents;

Greeting.Inlines.Clear();
Greeting.Inlines.Add(new Run("Total: "));
Greeting.Inlines.Add(new Bold(new Run("42")));
```

## Look up the properties you use most

| Property | What it does |
| --- | --- |
| `Text` | The plain text. |
| `Inlines` | The styled pieces of text. |
| `TextWrapping` | `NoWrap` (default), `Wrap` or `WrapWithOverflow`. |
| `TextTrimming` | `None`, `CharacterEllipsis` or `WordEllipsis`. |
| `TextAlignment` | Left, right, center or justify. |
| `FontSize`, `FontFamily`, `FontWeight` | The type style. |
| `Foreground` | The text color. |
| `Padding` | Space inside the edges. |
| `LineHeight` | The height of each line. |

## Observe the text reactively

This example copies the text to the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable text = Greeting.ObserveText()
    .Subscribe(value => Title = value);
Closed += (_, _) => text.Dispose();
```

## Find the text under a point

`GetPositionFromPoint` finds the [text position](../documents/rich-text-editing.md) under a point. Set `snapToText` to `true` to get the nearest position when the point is beside the text.

```csharp
using System.Windows.Documents;
using System.Windows.Input;

private void OnMouseDown(object sender, MouseButtonEventArgs e)
{
    TextPointer? position = Greeting.GetPositionFromPoint(e.GetPosition(Greeting), snapToText: true);
    Title = position?.GetTextInRun(LogicalDirection.Forward) ?? "No text";
}
```

`ContentStart` and `ContentEnd` mark the two ends of the text. See [flow documents](../documents/flow-documents.md) for the text classes.

## Go deeper

See the [reference row](../reference/system-windows-controls.md) for `TextBlock`.

### How it works

`TextBlock` lays out its own lines. It splits the text at line breaks, wraps each paragraph, and draws the runs. It does not use a child control for each run.

Setting `Text` gives the block one plain run. Once you use `Inlines`, `Text` is built from them. A `LineBreak` becomes `Environment.NewLine`, so it is `\r\n` on Windows and `\n` elsewhere.

The block keeps its last two layouts. It reuses them when the width, fonts and content are the same. It does not keep layouts with trimming or embedded elements.

With trimming on, lines that do not fit the height are dropped. The last visible line ends in `…`. The first line always stays.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `Text` | `string` | empty | Plain content. |
| `TextWrapping` | `TextWrapping` | `NoWrap` | Line breaking. |
| `TextTrimming` | `TextTrimming` | `None` | Cut-off mark. |
| `TextAlignment` | `TextAlignment` | `Left` | Line alignment. |
| `Padding` | `Thickness` | 0 | Inner space. |
| `LineHeight` | `double` | `NaN` | Fixed line height. |
| `LineStackingStrategy` | `LineStackingStrategy` | `MaxHeight` | Whether `LineHeight` is a floor or exact. |
| `IsHyphenationEnabled` | `bool` | `false` | Breaks words with a hyphen. |
| `TextDecorations`, `TextEffects` | collections | none | Underlines and effects. |
| `BaselineOffset` | `double` | `NaN` | Distance to the first baseline. |

`Font...`, `Foreground` and `Background` are attached properties that children inherit. With `LineStackingStrategy` set to `MaxHeight`, a tall glyph can make a line taller than `LineHeight`.

`GetPositionFromPoint`, `ContentStart`, `ContentEnd` and the `IContentHost` members give access to the text.

### Accessibility

The automation peer reports the `Text` control type and the `Text` pattern.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| An undefined `TextWrapping` value | `ArgumentException`. |
| A child of the wrong type added in XAML or code | `ArgumentException`. |
| Changing content during measure or arrange | `InvalidOperationException`. |
| Calling measure from inside layout in a way that never settles | `InvalidOperationException`. |
| `Text` set to `null` | Becomes the empty string. |

### Performance

Wrapping measures the line from its start for every character. Long wrapped paragraphs cost much more than short ones. Split very long text into several blocks, or use a [TextBox](text-box.md) with wrapping.

### Extend or replace it

`IsHyphenationEnabled` does nothing until you register patterns. Call `RPF.Text.HyphenationPatterns.Register(culture, stream)` with a TeX-style pattern file. Registration is safe from any thread. Text of a more specific culture uses the patterns of its parent culture.

### Differences from WPF

- RPF hyphenates only the languages you register. WPF uses Windows.
- With wrapping on, a line breaks only at white space or embedded elements. It does not break after a hyphen or between CJK characters.
- `Wrap` splits a long word between characters. `WrapWithOverflow` lets it run past the edge.

### Source

- `src/RPF.PresentationFramework/TextBlock.cs` and its `TextBlock.*.cs` files
- `src/RPF.PresentationCore/Hyphenation/HyphenationPatterns.cs`

## See also

- [TextBox](text-box.md)
- [Label](label.md)
