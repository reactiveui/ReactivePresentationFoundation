# Flow documents

[Docs](../README.md) > [Documents](README.md) > Flow documents

**In one line:** `FlowDocument` holds formatted text, such as headings, lists and tables, that you show or edit.

## Show a document

```xml
<RichTextBox IsReadOnly="True">
  <FlowDocument FontFamily="Segoe UI" FontSize="15">
    <Paragraph FontSize="22" FontWeight="Bold">Camp notes</Paragraph>
    <Paragraph>Bring a <Italic>warm</Italic> jacket and a torch.</Paragraph>
    <List>
      <ListItem><Paragraph>Sleeping bag</Paragraph></ListItem>
      <ListItem><Paragraph>Water bottle</Paragraph></ListItem>
    </List>
  </FlowDocument>
</RichTextBox>
```

A `RichTextBox` is a text editor. `IsReadOnly="True"` stops the user changing the text.

Use a [flow document](README.md) when a `TextBlock` is not enough. Flow documents are a specialist tool today. People mostly use them in a rich text editor, for help text and for printed reports.

> [!TIP]
> **Use a `TextBlock` for short text.** See [TextBlock](../controls/text-block.md) for formatted text.

## Understand blocks and inlines

A flow document is built from two kinds of element:

- A block is an element that takes its own space down the page, such as a paragraph.
- An inline is a piece of content that sits inside a line of text, such as a bold word or a control.

A document holds blocks. A `Paragraph` holds inlines. A `Run` is an inline that holds plain text.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Document(["FlowDocument"]):::view
    Heading(["Paragraph (block)"]):::view
    List(["List (block)"]):::view
    Text(["Run (inline)"]):::neutral
    Bold(["Bold (inline)"]):::neutral
    Item(["ListItem"]):::view
    ItemText(["Paragraph (block)"]):::view

    Document --> Heading
    Document --> List
    Heading --> Text
    Heading --> Bold
    List --> Item
    Item --> ItemText

    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!WARNING]
> **Watch out: XAML line breaks become part of the text.** The portable XAML compiler keeps line breaks and indentation inside text. Write each paragraph's text on one line.

> [!WARNING]
> **Watch out: a space between two tags is dropped.** In `</Bold> <Italic>`, the space is lost. Put the space inside one of the tags.

## Choose a viewer

A [viewer](README.md) lets the user read a document. The three viewers below were made for reading long articles inside an app. Few new apps need them, and RPF supports them because WPF has them.

| Viewer | What the reader sees |
|---|---|
| `FlowDocumentScrollViewer` | One long page with a scroll bar |
| `FlowDocumentPageViewer` | One or more pages, turned one at a time |
| `FlowDocumentReader` | Buttons to switch between page, two page and scroll views |

> [!TIP]
> **Simple controls are often enough.** For most read-only content, use ordinary controls or a read-only `RichTextBox`. `RichTextBox` is an editor, not a viewer. See [Edit rich text](rich-text-editing.md).

> [!IMPORTANT]
> **Limit: create the three viewers in C#.** The portable XAML compiler does not accept them yet.

This line shows the report from the next section as the whole content of a window:

```csharp
Content = new FlowDocumentReader { Document = BuildReport("Packing", ["Torch", "Jacket"]) };
```

The code needs `using System.Windows.Controls;`.

## Build a document in C#

Build documents in code when the content comes from your data.

```csharp
using System.Windows;
using System.Windows.Documents;

static FlowDocument BuildReport(string title, IReadOnlyList<string> items)
{
    var heading = new Paragraph(new Run(title)) { FontSize = 22, FontWeight = FontWeights.Bold };
    var list = new List { MarkerStyle = TextMarkerStyle.Decimal };

    foreach (var item in items)
    {
        list.ListItems.Add(new ListItem(new Paragraph(new Run(item))));
    }

    var document = new FlowDocument();
    document.Blocks.Add(heading);
    document.Blocks.Add(list);
    return document;
}
```

## Choose a block

| Block | Use it for |
|---|---|
| `Paragraph` | Text |
| `Section` | A group of blocks that share settings, such as a background |
| `List` | Bulleted or numbered items. See [Tables and lists](tables-and-lists.md) |
| `Table` | Rows and columns. See [Tables and lists](tables-and-lists.md) |
| `BlockUIContainer` | One control, such as a button or image, on its own line |

```xml
<Section Background="LightYellow">
  <Paragraph>Read this before you start.</Paragraph>
  <BlockUIContainer>
    <Button Content="Open the checklist" HorizontalAlignment="Left" />
  </BlockUIContainer>
</Section>
```

Put a `Section` inside a `FlowDocument`.

## Choose an inline

| Inline | Use it for |
|---|---|
| `Run` | A piece of plain text |
| `Bold`, `Italic`, `Underline` | Common formatting |
| `Span` | A group of inlines that share your own settings |
| `Hyperlink` | A clickable link |
| `LineBreak` | A new line inside one paragraph |
| `InlineUIContainer` | A control inside a line of text |

[Format text inline](inline-text-formatting.md) shows how to use them.

## Put a picture or note beside the text

A `Figure` and a `Floater` are boxes that text wraps around. Both sit inside a `Paragraph`.

> [!IMPORTANT]
> **Limit: create `Figure` and `Floater` in C#.** The portable XAML compiler does not accept them yet.

```csharp
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

var tip = new Floater(new Paragraph(new Run("Tip: label your gear.")))
{
    Width = 160,
    HorizontalAlignment = HorizontalAlignment.Right,
    Background = Brushes.LightGray,
};

var paragraph = new Paragraph(tip);
paragraph.Inlines.Add(new Run("Pack the night before. Check the weather."));
```

Use a `Floater` for a simple side box. Use a `Figure` when you need to place the box against the page or a column, with `HorizontalAnchor` and `VerticalAnchor`.

## Watch the reader

This example shows the page number each time the reader turns the page.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = reader.ObservePageNumber()
    .Subscribe(page => status.Text = $"Page {page}");

// When the view closes:
subscription.Dispose();
```

`reader` is a `FlowDocumentReader` and `status` is a `TextBlock`.

## Control the page layout

These `FlowDocument` properties matter most when a viewer shows pages or you print.

| Property | What it sets |
|---|---|
| `PageWidth`, `PageHeight` | The size of a page |
| `PagePadding` | The margin inside a page |
| `ColumnWidth` | The preferred width of a text column |
| `TextAlignment` | Left, right, center or justified text |
| `IsHyphenationEnabled` | Split long words at the end of a line |

`Paragraph.KeepTogether` and `Paragraph.KeepWithNext` stop page breaks in awkward places. `Block.BreakPageBefore` starts a new page.

## Go deeper

### How it works

- Every element of a document is a `TextElement`. `FlowDocument` is the root.
- The document keeps a cached list of symbols that [`TextPointer`](rich-text-editing.md) positions count. An edit inside some blocks rebuilds only those blocks.
- To make pages, the [paginator](paginators.md) copies the document into a hidden read-only editor and lays it out there.
- Controls inside the document are not copied. The copy holds stand-ins that take the same space.
- It then finds the lines, plans the page breaks and places figures. It can repeat the layout up to three times for figures and floaters.

### Every option

The [reference row for `FlowDocument`](../reference/system-windows-documents.md) lists the type. These are the layout properties the page does not fully describe.

| Property | Type | Default | Effect |
|---|---|---|---|
| `PageWidth`, `PageHeight` | `double` | `NaN` | `NaN` takes the paginator or viewer size |
| `MinPageWidth`, `MinPageHeight` | `double` | `0` | Lower bound when the size is `NaN` |
| `MaxPageWidth`, `MaxPageHeight` | `double` | Infinity | Upper bound when the size is `NaN` |
| `PagePadding` | `Thickness` | `NaN` on each side | A `NaN` side is one line height |
| `ColumnWidth` | `double` | `NaN` | `NaN` is 20 times the font size |
| `ColumnGap` | `double` | `NaN` | `NaN` is one line height |
| `ColumnRuleWidth`, `ColumnRuleBrush` | `double`, `Brush` | `0`, `null` | The line between columns |
| `IsColumnWidthFlexible` | `bool` | `true` | Shares spare width among the columns |
| `IsHyphenationEnabled` | `bool` | `false` | Splits words at line ends |
| `IsOptimalParagraphEnabled` | `bool` | `false` | Chooses line breaks for the whole paragraph |

`Paragraph.MinOrphanLines` and `MinWidowLines` default to `0`. They limit how few lines a page break can leave behind.

> [!NOTE]
> **Wide pages show several columns.** Set `ColumnWidth` to the page width for one column.

### Exceptions and edge cases

| Case | Result |
|---|---|
| A negative or infinite `ColumnWidth` or `ColumnGap` | `ArgumentException` when you set it |
| Optimal paragraph layout with floaters or embedded anchors in the paragraph | That paragraph uses normal line breaking |
| A page narrower than one column | One column, as wide as the page |
| A document with no content | One empty page |

### Threading

A document belongs to the thread that created it. Reading or changing its text from another thread throws `InvalidOperationException`.

### Performance

- The first page count lays out the whole document. Later calls reuse the result until the content or layout settings change.
- `ComputePageCountAsync` works in slices of about 20 ms at background priority.
- After an edit, the paginator reuses the unchanged blocks of the earlier pass where it can.

### Differences from WPF

- `FlowDocument` derives from `TextElement`. In WPF it derives from `FrameworkContentElement`.
- Layout of floaters, figures and indentation can differ from WPF. So can page breaks.
- In a right-to-left paragraph, text alignment is mirrored. The layout of the lines is not mirrored.
- A very large block can make one background pagination step take longer than the rest.

### Source

- `src/RPF.PresentationFramework/Documents/FlowDocument.cs`
- `src/RPF.PresentationFramework/Documents/FlowDocument.Layout.cs`
- `src/RPF.PresentationFramework/Documents/FlowColumnLayout.cs`
- `src/RPF.PresentationFramework/Documents/FlowPaginationRun.cs`

## See also

- [Format text inline](inline-text-formatting.md)
- [Tables and lists](tables-and-lists.md)
- [Printing](printing.md)
- [Paginators](paginators.md)
