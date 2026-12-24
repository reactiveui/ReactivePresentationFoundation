# Printing

[Docs](../README.md) > [Documents](README.md) > Printing

**In one line:** `PrintDialog` lets the user choose a printer, then prints a control or a document.

> [!IMPORTANT]
> **Limit: printing is a preview feature.** Some printing members can behave differently from WPF. Test on the printers you support.

## Print a control

```csharp
using System.Windows.Controls;

var dialog = new PrintDialog();
if (dialog.ShowDialog() == true)
{
    dialog.PrintVisual(chartPanel, "Sales chart");
}
```

`ShowDialog` returns `true` when the user chooses Print. `PrintVisual` prints one [visual](../graphics/drawings-and-visuals.md), such as any control, on one page.

| What you print | Use |
|---|---|
| A quick copy of one thing that fits on a page | `PrintVisual` |
| Content that can run to more pages | `PrintDocument` |

> [!WARNING]
> **Watch out: `PrintVisual` cuts off large content.** It does not split or shrink. Anything past the edge of the page is lost.

## Print a document

A [flow document or a fixed document](README.md) has a [paginator](paginators.md), so it can print over many pages.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Document(["Your document"]):::vm
    Paginator(["DocumentPaginator"]):::model
    Pages(["Pages"]):::model
    Queue(["Print queue"]):::model
    Printer(["Printer"]):::neutral

    Document --> Paginator
    Paginator --> Pages
    Pages --> Queue
    Queue --> Printer

    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

var dialog = new PrintDialog();
if (dialog.ShowDialog() == true)
{
    var paginator = ((IDocumentPaginatorSource)report).DocumentPaginator;
    paginator.PageSize = new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
    dialog.PrintDocument(paginator, "Weekly report");
}
```

`report` is a [`FlowDocument`](flow-documents.md). Set its `ColumnWidth` to the page width if you want one column.

> [!WARNING]
> **Watch out: printing can resize the document on screen.** A document that is also open in a viewer changes size too. Print a copy if that matters.

## Set up the dialog

| Member | What it does |
|---|---|
| `UserPageRangeEnabled` | Lets the user choose pages |
| `MinPage`, `MaxPage` | The page numbers allowed |
| `PageRange`, `PageRangeSelection` | The pages the user chose |
| `PrintQueue` | The chosen printer |
| `PrintTicket` | The chosen settings |
| `PrintableAreaWidth`, `PrintableAreaHeight` | The space on a page |

## Change print settings

A print ticket is a set of print settings, such as paper size and copies.

```csharp
using System.Printing;

dialog.PrintTicket.CopyCount = 2;
dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
dialog.PrintTicket.Duplexing = Duplexing.TwoSidedLongEdge;
dialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4);
```

Set these before you call `PrintVisual` or `PrintDocument`. A printer can ignore settings it does not support.

## Choose a printer in code

A print queue is one printer as the operating system sees it.

```csharp
using System.Printing;

using var server = new LocalPrintServer();
var queue = server.DefaultPrintQueue;
var name = queue.FullName;
var waiting = queue.NumberOfJobs;
```

`server.GetPrintQueues()` lists all printers. `queue.AddJob` sends a file to the queue. Printing calls can be slow, so the window can stop responding while they run.

## Write straight to a queue or file

An `XpsDocumentWriter` writes pages. Its name comes from [XPS](fixed-documents-and-xps.md), but you can also use it to send pages to a printer.

> [!TIP]
> **Most apps need only `PrintDialog`.** Use the writer when you print without a dialog.

```csharp
using System.Printing;

using var server = new LocalPrintServer();
var writer = PrintQueue.CreateXpsDocumentWriter(server.DefaultPrintQueue);
writer.Write(fixedDocument);
```

`Write` accepts a `FixedDocument`, a `FixedPage`, a `DocumentPaginator` or a visual. `WriteAsync` does the same without waiting.

You can watch its progress with `writer.ObserveWritingProgressChanged()` and `writer.ObserveWritingCompleted()`. They need `using System.Windows.Documents.Serialization;`.

To save an XPS file instead, see [Fixed documents and XPS](fixed-documents-and-xps.md).

## Check what each system does

This table describes the `Portable` backend. The `WindowsWpf` backend uses Microsoft's printing.

| System | Dialog | Printing |
|---|---|---|
| Windows | The Windows print dialog | The Windows print spooler |
| macOS | The macOS print panel | CUPS |
| Linux | RPF's own print window | CUPS |

The spooler is the Windows service that queues print jobs. CUPS (Common UNIX Printing System) is the print service of Linux and macOS. RPF sends pages to a CUPS printer as PDF files.

> [!WARNING]
> **Watch out: printing throws when there are no printers.** Without a CUPS server, `PrintVisual` and `PrintDocument` throw `ArgumentNullException`. Check that `dialog.PrintQueue` is not `null`.

## Limits

- Some members of `PrintQueue`, `PrintServer` and `PrintSystemJobInfo` can behave differently from WPF.
- Driver settings, job pause and cancel, and remote printers might not work on every printer.
- Some administration features, such as installing remote queues, are unfinished.
- Visual effects such as blur print as images, not sharp shapes.
- On Linux and macOS, a printer can drop a print ticket setting.

## Go deeper

The types are [`PrintDialog`](../reference/system-windows-controls.md), [`PrintQueue` and `PrintTicket`](../reference/system-printing.md), and [`XpsDocumentWriter`](../reference/system-windows-xps.md).

### How it works

1. `ShowDialog` picks a dialog, in this order.
2. A service in `PresentationRuntime.PrintDialogService`. macOS registers one for its print panel.
3. On Windows, the system print dialog.
4. Otherwise, RPF's own print window.
5. `PrintVisual` and `PrintDocument` create an `XpsDocumentWriter` for the chosen queue and write the pages.

| System | How RPF reaches printers | What it sends |
|---|---|---|
| Windows | The print spooler | An XPS document, through the XPS print API |
| Linux, macOS | CUPS over IPP (Internet Printing Protocol) | A PDF document |
| Linux, macOS with no CUPS | A list in memory with no printers | Nothing |

RPF finds CUPS from the `CUPS_SERVER` environment variable. Without it, it tries the local sockets `/run/cups/cups.sock` and `/private/var/run/cupsd`. A request times out after 30 seconds.

A server name in `CUPS_SERVER` uses plain HTTP, port 631 by default. A path there is used as a socket.

### Every option

| Member | Default |
|---|---|
| `PageRangeSelection` | `AllPages` |
| `MinPage`, `MaxPage` | `1`, `9999` |
| `UserPageRangeEnabled`, `SelectedPagesEnabled`, `CurrentPageEnabled` | `false` |
| `PrintQueue` | The default printer, or `null` |
| `PrintTicket` | The printer's user or default ticket |

> [!NOTE]
> **`PrintDocument` prints every page.** To honor `PageRange`, wrap the paginator and return only those pages.

A CUPS job carries only these ticket settings: copies, pages per sheet, orientation, quality, paper name, duplex, color and collation.

### Exceptions and edge cases

| Exception | When |
|---|---|
| `ArgumentNullException` | `PrintVisual` or `PrintDocument` with a `null` visual or paginator, or with no printer |
| `ArgumentException` | `PageRange` with a page of `0` or less |
| `XpsWriterException` | A second write on the same `XpsDocumentWriter` |
| `XpsSerializationException` | A paginator with no pages |
| `InvalidOperationException` | A writer used from another thread |

A `PageRange` with the start after the end is swapped. `MinPage` and `MaxPage` accept `0` once, then throw on the next assignment. WPF does the same.

If the printer reports no page size, `PrintableAreaWidth` and `PrintableAreaHeight` use the ticket's paper size, or 816 by 1056.

### Threading

Create and use print objects on one thread. `WriteAsync` returns early, but the writer stays tied to that thread.

### Performance

Printing calls to the spooler or CUPS are synchronous. Creating a `PrintDialog` queue or ticket can wait for the printer service.

### Extend or replace it

Set `PresentationRuntime.PrintDialogService` to an `IPrintDialogService` to show your own dialog. Return `null` from `Show` to use the built-in one. On macOS, RPF sets its own service at startup, so set yours after that.

### Differences from WPF

- On Linux and macOS, RPF sends PDF to CUPS, not XPS.
- A CUPS printer can ignore ticket settings outside the list above.
- Linux shows RPF's own print window.

### Source

- `src/RPF.PresentationFramework/Controls/PrintDialog.cs`
- `src/RPF.PresentationFramework/Printing/`
- `src/RPF.System.Printing/Framework/XpsDocumentWriter.cs`
- `src/RPF.System.Printing/Spooling/`
- `src/RPF.Wpf.Skia/SkiaDocumentWriter.cs`

## See also

- [Paginators](paginators.md)
- [Fixed documents and XPS](fixed-documents-and-xps.md)
- [Platforms](../platform/README.md)
