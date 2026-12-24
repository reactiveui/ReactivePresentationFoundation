# Documents, printing and ink

[Docs](../README.md) > Documents

This section covers long formatted text, finished pages, printing, handwriting and spell checking.

A document is an object that holds content for reading or printing. RPF has two kinds. Their names and namespaces are the same as in WPF.

## Flow documents and fixed documents

A flow document is a document whose text wraps again to fit the space it has. The window gets narrower, so the lines wrap again and the page count changes. Use it for help text, reports and editable notes.

A fixed document is a document whose pages never change. Every item sits at an exact position on a page. Use it for invoices, forms and anything that must print the same everywhere.

| Question | Flow document | Fixed document |
|---|---|---|
| Does text move to fit the window? | Yes | No |
| Can the reader edit it? | Yes, in a `RichTextBox` | No |
| Main types | `FlowDocument`, `Paragraph`, [`Run`](flow-documents.md) | `FixedDocument`, `FixedPage`, `Glyphs` |
| File format | XAML, [RTF](rich-text-editing.md) and others | [XPS](fixed-documents-and-xps.md) |

> [!TIP]
> **Use PDF for new files.** Choose it over [XPS](fixed-documents-and-xps.md) for files that other people will open.

![A flow document and a fixed document, each in a wide and a narrow window. The flow text wraps onto more lines in the narrow window. The fixed page keeps the same size and layout.](../images/documents/flow-and-fixed-documents-resized.jpg)

If you are not sure, choose a flow document. You can still print it.

## Show your first document

Put this inside a window. A `RichTextBox` with `IsReadOnly="True"` shows a flow document that the user cannot change.

```xml
<RichTextBox IsReadOnly="True">
  <FlowDocument>
    <Paragraph FontSize="20">Weekly report</Paragraph>
    <Paragraph>Sales were <Bold>higher</Bold> than last week.</Paragraph>
  </FlowDocument>
</RichTextBox>
```

A viewer is a control made for reading a document. Viewers do not edit. You create a viewer in C#. See [Flow documents](flow-documents.md).

## How the pieces fit

| Content | Edited or shown by | Split into pages by | Goes to |
|---|---|---|---|
| Flow document | `RichTextBox` or a flow viewer | Its paginator | Printer or XPS file |
| Fixed document | `DocumentViewer` | Its `PageContent` pages | Printer or XPS file |
| Ink strokes | `InkCanvas` or `InkPresenter` | Not split | ISF file |

## Pages in this section

| Page | What it covers |
|---|---|
| [Flow documents](flow-documents.md) | Paragraphs, pictures, side boxes and viewers |
| [Format text inline](inline-text-formatting.md) | Bold, links, underlines and font features |
| [Edit rich text](rich-text-editing.md) | `RichTextBox`, selections, undo, load and save |
| [Tables and lists](tables-and-lists.md) | Rows, cells and list markers |
| [Find text in a document](text-search-and-find.md) | The find toolbar and searching in code |
| [Spell check](spell-check.md) | Underline spelling mistakes and add words |
| [Ink](ink.md) | Handwriting strokes, saving and gestures |
| [Printing](printing.md) | Print dialogs, queues and settings |
| [Fixed documents and XPS](fixed-documents-and-xps.md) | Exact page layout and XPS files |
| [Annotations](annotations.md) | Highlights and sticky notes |
| [Paginators](paginators.md) | Split your own content into pages (advanced) |
| [Save and load XAML](serialization.md) | Turn objects into text and back (advanced) |

## Reading order

If you are new, read these in order:

1. [Flow documents](flow-documents.md)
2. [Format text inline](inline-text-formatting.md)
3. [Edit rich text](rich-text-editing.md)
4. [Tables and lists](tables-and-lists.md)

Then pick the topic you need. Read [Paginators](paginators.md) and [Save and load XAML](serialization.md) last.

## See also

- [Flow documents](flow-documents.md)
- [Controls](../controls/README.md)
- [Text and fonts](../graphics/text-and-fonts.md)
