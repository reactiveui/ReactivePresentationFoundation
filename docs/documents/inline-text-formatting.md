# Format text inline

[Docs](../README.md) > [Documents](README.md) > Format text inline

**In one line:** mix bold words, links and colors inside one `TextBlock` or paragraph.

## Mix styles in a TextBlock

```xml
<TextBlock TextWrapping="Wrap">Your order is <Bold>ready</Bold>.<LineBreak />Pick it up <Italic>today</Italic> from the <Underline>front desk</Underline>.</TextBlock>
```

Each tag inside the [`TextBlock`](../controls/text-block.md) is an [inline](flow-documents.md). The same inlines work inside a `Paragraph` in a [flow document](README.md).

![One line of text reading Save the draft, then read help. Save is marked Bold, draft is marked Italic, read is marked Underline and help is marked Hyperlink.](../images/documents/inline-formatting-runs.jpg)

> [!WARNING]
> **Watch out: XAML layout changes the text.** Keep text and inlines on one line, because the portable XAML compiler keeps line breaks and indentation. It drops a space that stands alone between two tags, so put that space inside a tag.

## Color and size part of a line

A `Span` groups inlines so they share settings.

```xml
<TextBlock>Total: <Span Foreground="DarkGreen" FontSize="20" FontWeight="SemiBold">$42.50</Span></TextBlock>
```

A `TextElement` is the base class for [blocks and inlines](flow-documents.md). Its properties apply to the element and the content inside it.

| Property | What it sets |
|---|---|
| `FontFamily`, `FontSize` | The font and its size |
| `FontWeight`, `FontStyle`, `FontStretch` | Bold, italic and width |
| `Foreground`, `Background` | Text color and the color behind the text |

## Add a link

A `Hyperlink` is clickable text.

> [!WARNING]
> **Watch out: a link opens nothing by itself.** In a plain window, a `Hyperlink` does not open a web page. Handle its `RequestNavigate` event.

```xml
<TextBlock>
  <Hyperlink x:Name="HelpLink" NavigateUri="https://example.com/help">Read the help page</Hyperlink>
</TextBlock>
```

This example opens the address when the user clicks the link.

```csharp
using System.Diagnostics;
using System.Windows.Documents;
using ReactiveUI.Primitives;

var subscription = HelpLink.ObserveRequestNavigate().Subscribe(static e =>
{
    Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
    e.Handled = true;
});

// When the view closes:
subscription.Dispose();
```

You can also use `Command` on a `Hyperlink`, as on a button.

> [!NOTE]
> **Open only addresses you trust.**

## Put a control in a line

```xml
<TextBlock>Volume <InlineUIContainer><Slider Width="100" /></InlineUIContainer></TextBlock>
```

## Draw lines on text

A text decoration is a line drawn on or near the text. Set `TextDecorations` to one of the built-in values.

| Value | Line position |
|---|---|
| `Underline` | Under the text |
| `Strikethrough` | Through the middle |
| `OverLine` | Above the text |
| `Baseline` | On the line the letters sit on |

```xml
<TextBlock>Was <Span TextDecorations="Strikethrough">$60</Span> now $45</TextBlock>
```

In C#:

```csharp
using System.Windows;
using System.Windows.Documents;

var was = new Run("$60") { TextDecorations = TextDecorations.Strikethrough };
```

## Build inlines in C#

```csharp
using System.Windows.Documents;

message.Inlines.Clear();
message.Inlines.Add(new Run("Saved "));
message.Inlines.Add(new Bold(new Run("3 files")));
```

`message` is a `TextBlock`. Its `Inlines` property holds its content.

## Use OpenType font features

OpenType is a font format that can hold extra letter shapes, such as small capitals. The `Typography` [attached properties](../fundamentals/attached-properties.md) turn those features on. Most apps never need them.

> [!IMPORTANT]
> **Limit: set `Typography` properties in C#.** The portable XAML compiler does not accept them yet.

Here `chapter` is a `TextBlock` with `x:Name="chapter"`:

```csharp
using System.Windows;
using System.Windows.Documents;

Typography.SetCapitals(chapter, FontCapitals.SmallCaps);
Typography.SetNumeralStyle(chapter, FontNumeralStyle.OldStyle);
```

Common choices are `Capitals`, `NumeralStyle`, `Fraction`, `Variants` (superscript and subscript), `Kerning`, `StandardLigatures` and `StylisticSet1` to `StylisticSet20`.

## Limits

- A font feature only shows when the font supports it. Many fonts support only a few.
- Setting `Kerning` or `StandardLigatures` to `False` does not turn off a feature that the text engine applies by default. WPF behaves the same way.
- Font fallback, right-to-left text and complex scripts are not identical to WPF.

## Go deeper

The types are [`Hyperlink`](../reference/system-windows-documents.md) and [`Typography`](../reference/system-windows-documents.md).

### How it works

A click on a `Hyperlink`, or Enter while it has focus, runs these steps:

1. RPF raises `RequestNavigate` with `NavigateUri`.
2. If no handler sets `Handled`, the nearest `NavigationService` opens the address.
3. RPF raises `Click`.
4. RPF runs `Command`.

Without a `NavigationService`, such as in a plain window, step 2 does nothing.

`Typography` settings map to OpenType feature tags, such as `smcp` for small capitals and `onum` for old-style numbers.

### Every option

| Member | Default | Effect |
|---|---|---|
| `Hyperlink.TargetName` | Empty | Names the frame or window to navigate |
| `Hyperlink.CommandParameter`, `CommandTarget` | `null` | Passed to the command |
| `Hyperlink.DoClick()` | | Clicks the link from code |
| `Inline.BaselineAlignment` | `Baseline` | Moves an inline up or down on the line |

`FontFamily`, `FontSize`, `FontWeight`, `FontStyle`, `FontStretch` and `Foreground` inherit down the tree. `Background` does not.

### Exceptions and edge cases

| Case | Result |
|---|---|
| A command that cannot run | The link is disabled |
| A link in an editable `RichTextBox` | A plain click places the caret. Ctrl+click follows the link |
| Saving or pasting a link | Only relative, `http`, `https` and `mailto` addresses load |

### Threading

Create and change inlines on the thread of their `TextBlock` or document.

### Source

- `src/RPF.PresentationFramework/Documents/Hyperlink.cs`
- `src/RPF.PresentationFramework/Documents/Hyperlink.Navigation.cs`
- `src/RPF.PresentationFramework/Documents/TextElement.cs`
- `src/RPF.PresentationFramework/Documents/TypographyFeatures.cs`
- `src/RPF.PresentationFramework/TextBlock.Inlines.cs`

## See also

- [Flow documents](flow-documents.md)
- [Edit rich text](rich-text-editing.md)
