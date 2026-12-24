# Document viewers

[Docs](../README.md) > [Controls](README.md) > Document viewers

**In one line:** document viewers show long documents that the user reads but does not edit.

Each viewer shows either a [flow document or a fixed document](../documents/README.md).

These viewers are mostly used by older WPF apps. RPF supports them because WPF has them.

- `DocumentViewer` shows XPS style fixed documents. [XPS](../documents/fixed-documents-and-xps.md) is little used now.
- The flow document viewers still suit help text or reports inside an app. For a short formatted message, a [TextBlock](text-block.md) is simpler.

> [!IMPORTANT]
> **Limit: no PDF files.** `DocumentViewer` does not open PDF (Portable Document Format) files.

```xml
<TextBlock TextWrapping="Wrap">
    <Bold>Before you start:</Bold> save your work.
</TextBlock>
```

## Choose a viewer

| Viewer | Shows | Use it when |
| --- | --- | --- |
| `FlowDocumentScrollViewer` | Flow document | The user scrolls one long page. |
| `FlowDocumentPageViewer` | Flow document | The user turns pages. |
| `FlowDocumentReader` | Flow document | The user chooses between one page, two pages and scrolling. |
| `DocumentViewer` | Fixed document | The page layout must not change. |

![Four viewers side by side. FlowDocumentScrollViewer scrolls one long page and has a zoom toolbar. FlowDocumentPageViewer turns pages. FlowDocumentReader offers a choice of views. DocumentViewer shows a fixed page layout under a toolbar.](../images/controls/document-viewers-compared.jpg)

## Show a flow document

XAML can describe the document. Create the viewer in C# and put it in a panel.

> [!IMPORTANT]
> **Limit: create these four viewers in C#.** The portable XAML compiler does not accept them yet.

```xml
<Grid x:Name="Host" />
```

Each example on this page adds one viewer to `Host`. Use one viewer at a time.

```csharp
using System.Windows.Documents;

var document = new FlowDocument();
document.Blocks.Add(new Paragraph(new Run("Welcome")) { FontSize = 20 });
document.Blocks.Add(new Paragraph(new Run("Read this before you start.")));

var viewer = new FlowDocumentScrollViewer { Document = document, IsToolBarVisible = true };
Host.Children.Add(viewer);
```

The toolbar holds the zoom controls. The user can select and copy text.

## Give the reader a choice of views

A `FlowDocumentReader` lets the user switch between views.

```csharp
var reader = new FlowDocumentReader
{
    Document = new FlowDocument(new Paragraph(new Run("Chapter one."))),
    ViewingMode = FlowDocumentReaderViewingMode.TwoPage,
    IsFindEnabled = true,
};
Host.Children.Add(reader);
```

`ViewingMode` is `Page`, `TwoPage` or `Scroll`. You can also call `SwitchViewingMode`.

## Show a fixed document

```csharp
var pages = new DocumentViewer { Document = loadedDocument };
Host.Children.Add(pages);
pages.FitToWidth();
```

`loadedDocument` is a `FixedDocument` or a `FixedDocumentSequence` that you loaded. [Fixed documents and XPS](../documents/fixed-documents-and-xps.md) shows how to load XPS files.

## Zoom, find and print

| Task | Call |
| --- | --- |
| Zoom in or out | `IncreaseZoom()`, `DecreaseZoom()`, or set `Zoom` (100 is actual size). |
| Search the text | `Find()` |
| Print | `Print()` |
| Turn pages | `NextPage()`, `PreviousPage()` on `DocumentViewer` and `FlowDocumentPageViewer`. |

`Find()` shows the search toolbar of the viewer. `Print()` opens the print dialog. See [printing](../documents/printing.md).

## Members you use most

| Member | What it does |
| --- | --- |
| `Document` | What the viewer shows. |
| `Selection` | The selected text, on the flow document viewers. |
| `Zoom` | The size of the content. |
| `MinZoom`, `MaxZoom` | The zoom limits, on the flow document viewers. |
| `PageNumber`, `PageCount` | The position, on `FlowDocumentReader`. |
| `MasterPageNumber`, `PageCount` | The position, on `DocumentViewer` and `FlowDocumentPageViewer`. |
| `IsSelectionEnabled` | Stops selection in `FlowDocumentScrollViewer` when `false`. |

## Observe a viewer reactively

This example shows the page number in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable page = reader.ObservePageNumber()
    .Subscribe(number => Title = $"Page {number} of {reader.PageCount}");
Closed += (_, _) => page.Dispose();
```

`ObserveZoom()`, `ObserveDocument()` and `ObserveViewingMode()` also exist. On `DocumentViewer`, use `ObserveMasterPageNumber()`. It needs `using System.Windows.Controls.Primitives;`.

## Add notes and highlights

These viewers can hold annotations, which are notes and highlights. See [StickyNoteControl](sticky-note-control.md) and [annotations](../documents/annotations.md).

## Go deeper

[`DocumentViewer`](../reference/system-windows-controls.md) and the three flow document viewers share commands but not all defaults.

### How it works

`DocumentViewer` needs a `ScrollViewer` part named `PART_ContentHost`. It puts its pages inside that scroll viewer. The part named `PART_FindToolBarHost` holds the search bar.

`FlowDocumentReader` holds one page viewer and one scroll viewer. It shows the one that fits `ViewingMode` and moves the document and selection across.

`FlowDocumentScrollViewer` uses the parts `PART_ContentHost`, `PART_ToolBarHost` and `PART_FindToolBarHost`.

### Every option

The flow document viewers have these defaults.

| Property | Default | Notes |
| --- | --- | --- |
| `Zoom` | 100 | Kept between `MinZoom` and `MaxZoom`. |
| `MinZoom`, `MaxZoom` | 80, 200 | `MaxZoom` cannot go below `MinZoom`. |
| `ZoomIncrement` | 10 | One zoom step. |
| `SelectionOpacity` | 0.4 | From 0 to 1. |

`FlowDocumentReader` also has `ViewingMode` `Page`, `IsFindEnabled` `true` and `IsPrintEnabled` `true`. All three view modes are enabled. At least one always stays enabled.

`FlowDocumentScrollViewer` has `IsSelectionEnabled` `true`, `IsToolBarVisible` `false` and `Auto` scroll bars.

`DocumentViewer` has these defaults.

| Property | Default | Notes |
| --- | --- | --- |
| `Zoom` | 100 | Kept between 5 and 5000. Steps follow fixed levels. |
| `MaxPagesAcross` | 1 | From 1 to 32. |
| `HorizontalPageSpacing`, `VerticalPageSpacing` | 10 | Gap between pages. |
| `ShowPageBorders` | `true` | Draws page edges. |

### Keyboard

| Key | `DocumentViewer` | Page viewer | Scroll viewer |
| --- | --- | --- | --- |
| Ctrl+F | Search bar | Search bar | Search bar |
| F3 | Search again | Search again | Search again |
| Page Up, Page Down | Scroll a screen | Turn a page | Scrolls |
| Ctrl+Home, Ctrl+End | First, last page | First, last page | Start, end |
| Ctrl+wheel | Zoom | Zoom | Zoom |
| Ctrl+Plus, Ctrl+Minus | No zoom | No zoom | Zoom |

Escape closes the search bar. In a `FlowDocumentReader`, Ctrl+1, Ctrl+2 and Ctrl+3 pick one page, two pages or scrolling.

### Exceptions and edge cases

| Exception | Condition |
| --- | --- |
| `NotSupportedException` | A `DocumentViewer` template has no `PART_ContentHost` scroll viewer. |
| `ArgumentOutOfRangeException` | `FitToMaxPagesAcross` gets a number outside 1 to 32. |
| `InvalidEnumArgumentException` | `SwitchViewingMode` gets an unknown mode. |
| `ArgumentException` | A second document is added as a child, or a number property gets an invalid value. |

In scroll mode, a `FlowDocumentReader` reports one page of one. `CanGoToPage` returns `false`. Switching to a disabled mode does nothing.

A new document in a `DocumentViewer` starts at page 1.

### Threading

A print job runs in the background. While a flow document prints, the viewer disables its other commands. `CancelPrint()` stops the job. The document page settings are restored afterwards.

### Source

- `src/RPF.PresentationFramework/Controls/DocumentViewer.cs` and `DocumentViewer.Commands.cs`
- `src/RPF.PresentationFramework/Controls/FlowDocumentReader.cs`
- `src/RPF.PresentationFramework/Controls/FlowDocumentPageViewer.cs`
- `src/RPF.PresentationFramework/Controls/FlowDocumentScrollViewer.cs`
- `src/RPF.PresentationFramework/Controls/FindToolBarController.cs`

## See also

- [Flow documents](../documents/flow-documents.md)
- [RichTextBox](rich-text-box.md) to edit a flow document.
