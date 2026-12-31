# Paginators

[Docs](../README.md) > [Documents](README.md) > Paginators

**In one line:** a paginator is an object that splits content into pages for printing or XPS files.

This page is advanced. You only need your own paginator when your content is not a document. [Flow documents and fixed documents](README.md) already have one.

## Get the paginator of a document

```csharp
using System.Windows.Documents;

var paginator = ((IDocumentPaginatorSource)flowDocument).DocumentPaginator;
```

Printing asks a paginator for one page at a time. So does writing [XPS](fixed-documents-and-xps.md) files.

## Know the parts

| Type | What it is |
|---|---|
| `IDocumentPaginatorSource` | Something that has pages. Its `DocumentPaginator` property gives the paginator |
| `DocumentPaginator` | The base class that counts and creates pages |
| `DocumentPage` | One page: a [visual](../graphics/drawings-and-visuals.md) and its size |
| `DynamicDocumentPaginator` | A paginator that can also find the page of a position in the content |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    participant Writer as Printing or XPS writer
    participant Paginator as DocumentPaginator
    participant Output as Print queue or XPS file

    loop Each page
        Writer->>Paginator: GetPage(pageNumber)
        Paginator-->>Writer: DocumentPage
        Writer->>Output: Write the page
    end
```

## Write a paginator for a list

This paginator prints lines of text, a fixed number to each page.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

public sealed class LinesPaginator(IReadOnlyList<string> lines) : DocumentPaginator
{
    private const double Margin = 48;
    private const double LineHeight = 20;

    public override Size PageSize { get; set; } = new(793.7, 1122.5);

    public override bool IsPageCountValid => true;

    public override int PageCount => Math.Max(1, (lines.Count + LinesPerPage - 1) / LinesPerPage);

    public override IDocumentPaginatorSource Source => null!;

    private int LinesPerPage => Math.Max(1, (int)((PageSize.Height - (2 * Margin)) / LineHeight));

    public override DocumentPage GetPage(int pageNumber)
    {
        if (pageNumber >= PageCount)
        {
            return DocumentPage.Missing;
        }

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var first = pageNumber * LinesPerPage;
            var last = Math.Min(first + LinesPerPage, lines.Count);
            var typeface = new Typeface("Segoe UI");

            for (var i = first; i < last; i++)
            {
                var text = new FormattedText(
                    lines[i], CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    typeface, 14, Brushes.Black, 1.0);
                context.DrawText(text, new Point(Margin, Margin + ((i - first) * LineHeight)));
            }
        }

        var box = new Rect(PageSize);
        return new DocumentPage(visual, PageSize, box, box);
    }
}
```

Print it:

```csharp
dialog.PrintDocument(new LinesPaginator(names), "Class list");
```

`dialog` is a [`PrintDialog`](printing.md). `Source` is `null` here because the content is not a document object.

## Follow the rules

> [!WARNING]
> **Watch out: do not reuse a page visual.** A visual can only have one parent. Return a new visual from each `GetPage` call.

- Count pages from the current `PageSize`. The printer can change it.
- Return `DocumentPage.Missing` for a page number past the end.
- Keep `GetPage` fast. Do not read files or call the network inside it.

## Count pages in the background

`ComputePageCountAsync` and `GetPageAsync` report through events. This example shows each page number as the page becomes ready.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Documents;

var subscription = paginator.ObserveGetPageCompleted()
    .Subscribe(e => status.Text = $"Page {e.PageNumber + 1} is ready");

paginator.GetPageAsync(0);

// When you are done:
subscription.Dispose();
```

`status` is a `TextBlock`. `ObservePagesChanged()` reports when a document's pages change.

## Limits

- Page breaks of flow documents can differ from WPF.
- A [viewer](README.md) can show a paginator's output only if the source is a document it knows.

## Go deeper

The types are [`DocumentPaginator` and `DynamicDocumentPaginator`](../reference/presentation-core-other-namespaces.md).

### How it works

The base class does no background work. `GetPageAsync` calls `GetPage` and raises `GetPageCompleted` before it returns. `ComputePageCountAsync` works the same way.

| Source | Paginator behavior |
|---|---|
| Your own class | Synchronous, unless you override the async methods |
| `FlowDocument` | Lays out in slices of about 20 ms at background priority |
| `FixedDocument` | One page for each `PageContent` |

Async flow pagination checks the time budget between top-level block copies, layout steps and column breaks. This includes a height-only change that reuses the existing layout and a floater that continues into another column. An edit invalidates the unfinished run. Individual steps, such as copying a large nested block or measuring an embedded control, can take longer than the target slice.

The XPS and print writers call `GetPage` in page order. They stop when `IsPageCountValid` is true and all pages are done, or at `DocumentPage.Missing`.

### Every option

| Member | Effect |
|---|---|
| `CancelAsync(userState)` | Does nothing in the base class |
| `ComputePageCount()` | Does nothing in the base class |
| `OnPagesChanged` | Call it when pages change, so viewers update |
| `GetPageNumber(position)` | `DynamicDocumentPaginator` only: the page of a position |
| `GetObjectPosition(value)`, `GetPagePosition(page)` | `DynamicDocumentPaginator` only: convert between objects, pages and positions |

### Exceptions and edge cases

| Case | `FlowDocument` | `FixedDocument` |
|---|---|---|
| `GetPage` with a negative number | `ArgumentOutOfRangeException` | `ArgumentOutOfRangeException` |
| `GetPage` past the last page | `ArgumentOutOfRangeException` | `DocumentPage.Missing` |
| Default `PageSize` | 816 by 1056 | 816 by 1056 |

> [!WARNING]
> **Watch out: flow pages past the end throw.** Check `PageCount` first. Do not wait for `DocumentPage.Missing`.

`GetPageAsync` on a flow document is different. Past the last page, it reports `DocumentPage.Missing`.

For a flow document, `PageWidth` and `PageHeight` on the document override `PageSize`. A `NaN` value in `PageSize` gives the default.

A writer throws `XpsSerializationException` for a paginator that gives no pages.

### Threading

Call a document paginator on the document's thread.

### Performance

`PageCount` and `GetPage` on a flow document lay out every page first. Use `ComputePageCountAsync` to keep the window responsive.

### Source

- `src/RPF.PresentationCore/Documents/DocumentPaginator.cs`
- `src/RPF.PresentationCore/Documents/DynamicDocumentPaginator.cs`
- `src/RPF.PresentationFramework/Documents/FlowDocumentPaginator.cs`
- `src/RPF.PresentationFramework/Documents/FixedDocumentPaginator.cs`

## See also

- [Printing](printing.md)
- [Fixed documents and XPS](fixed-documents-and-xps.md)
