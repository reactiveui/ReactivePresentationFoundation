# Annotations

[Docs](../README.md) > [Documents](README.md) > Annotations

**In one line:** annotations let a reader add highlights and sticky notes to a document without changing it.

RPF supports them on [flow documents and fixed documents](README.md). WPF annotations were made for marking up documents and are rarely used today. RPF supports them because WPF has them.

> [!TIP]
> **Keep notes in your own data.** In a new app, show them beside the content. For example, bind a list to a [collection](../data/collections.md).

## Highlight selected text

> [!IMPORTANT]
> **Limit: create the viewer in C#.** The portable XAML compiler does not accept the [viewers](README.md) yet.

```csharp
using System.IO;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

var reader = new FlowDocumentReader
{
    Document = new FlowDocument(new Paragraph(new Run("Select some of this text, then add a highlight."))),
};
Content = reader;

var stream = new FileStream(notesPath, FileMode.OpenOrCreate);
var store = new XmlStreamStore(stream) { AutoFlush = true };
var service = new AnnotationService(reader);
service.Enable(store);
```

Then call this from a button, after the user selects text:

```csharp
AnnotationHelper.CreateHighlightForSelection(service, "Sam", Brushes.Yellow);
```

Three objects work together:

- `AnnotationService` connects a viewer to the notes.
- `XmlStreamStore` saves the notes as XML in a stream.
- `AnnotationHelper` creates and removes notes for the current selection.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    helper(["AnnotationHelper: your button calls it"]):::neutral
    viewer(["Viewer: shows the document and the notes"]):::view
    service(["AnnotationService: connects viewer and notes"]):::model
    store(["XmlStreamStore: holds the notes"]):::view
    stream(["Stream: the saved XML"]):::neutral
    helper -->|"creates a note"| service
    viewer <-->|"selection and notes"| service
    service <--> store
    store <-->|"load and Flush"| stream
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Turn the service off and close the stream when the view closes:

```csharp
service.Disable();
store.Flush();
store.Dispose();
stream.Dispose();
```

## Choose a viewer

`AnnotationService` works with `FlowDocumentReader`, `FlowDocumentScrollViewer`, `FlowDocumentPageViewer` and `DocumentViewer` with a fixed document.

> [!IMPORTANT]
> **Limit: `DocumentViewer` cannot annotate a flow document.** Use `FlowDocumentPageViewer`.

## Add notes

| Method | Result |
|---|---|
| `CreateHighlightForSelection` | Colors the selected text |
| `CreateTextStickyNoteForSelection` | A note the reader types in |
| `CreateInkStickyNoteForSelection` | A note the reader draws in |
| `ClearHighlightsForSelection` | Removes highlighting |
| `DeleteTextStickyNotesForSelection` | Removes typed notes |
| `DeleteInkStickyNotesForSelection` | Removes drawn notes |

The same actions exist as [commands](../fundamentals/commands.md), such as `AnnotationService.CreateHighlightCommand`. Put commands on menu items so the viewer enables them when text is selected.

## Watch the store

This example shows what happened each time a note changes.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Annotations.Storage;

var subscription = store.ObserveStoreContentChanged()
    .Subscribe(e => status.Text = $"Note {e.Action}");

// Before you dispose the store:
subscription.Dispose();
```

`status` is a `TextBlock`.

## Read saved notes

`store.GetAnnotations()` returns every note. `AnnotationHelper.GetAnchorInfo(service, annotation)` tells you where one is attached. An anchor is the place in the document a note points to.

## Print notes with pages

`AnnotationDocumentPaginator` wraps a document's [paginator](paginators.md) and draws the notes on each page.

```csharp
using System.Windows.Annotations;
using System.Windows.Documents;

var source = ((IDocumentPaginatorSource)reader.Document).DocumentPaginator;
var withNotes = new AnnotationDocumentPaginator(source, store);
dialog.PrintDocument(withNotes, "Report with notes");
```

`dialog` is a [`PrintDialog`](printing.md).

## Keep notes visible in your own template

Notes are drawn on the adorner layer. An adorner layer is a transparent layer above controls, used for extra drawing. A normal `Window` already has one.

> [!NOTE]
> **Keep the `AdornerDecorator`.** It must stay around the viewer if you replace the window's [control template](../fundamentals/templates.md).

## Limits

- Only one service can be active on a viewer and its children at a time.
- Sticky notes on printed pages use the page layout. Notes at a page edge are not handled specially.
- Text in right-to-left scripts and rotated text in fixed documents can be anchored less exactly.
- Highlights do not cover line breaks.
- A highlight that spans several pages shows on each page as the reader views it.

## Go deeper

The types are [`AnnotationService` and `XmlStreamStore`](../reference/system-windows-documents.md).

### How it works

1. `Enable` sets the service on the viewer and returns at once.
2. A background task then finds the saved notes that match the content.
3. It attaches 10 notes at a time, so a large set does not block input.
4. When the content or the shown pages change, the service matches the notes again.

A note stores a locator, which describes where in the content it belongs. A note whose locator does not resolve stays in the store but is not shown.

### The annotation store

`XmlStreamStore` loads the whole XML into memory when you create it. An empty stream starts an empty store.

- `Flush` rewrites the stream from the start.
- `AutoFlush` is `false` by default. When `true`, the store flushes after every change.
- `Dispose` does not flush, and it does not close your stream.

| Method | What it returns |
|---|---|
| `GetAnnotations()` | Every note |
| `GetAnnotations(ContentLocator)` | Notes whose anchor starts with that locator |
| `GetAnnotation(Guid)` | One note, or `null` |
| `DeleteAnnotation(Guid)` | The removed note, or `null` |

### Every option

The command table above covers selections. `AnnotationService` also has `DeleteStickyNotesCommand` and `DeleteAnnotationsCommand`. `GetService(viewer)` returns the active service, or `null`.

### Exceptions and edge cases

| Exception | When |
|---|---|
| `InvalidOperationException` | `Enable` twice, `Disable` when off, or a second service above or below the viewer |
| `InvalidOperationException` | An empty selection, or a `DocumentViewer` with no document |
| `ArgumentException` | A helper call on a service that is off, or a highlight brush that is not solid |
| `ArgumentException` | A stream that cannot seek, or a note with an identifier already in the store |
| `UnauthorizedAccessException` | `Flush` on a stream that cannot be written |
| `XmlException` | The stream does not hold one annotations element |
| `ObjectDisposedException` | Any store call after `Dispose` |

`AnnotationDocumentPaginator` accepts only a `FlowDocument`, `FixedDocument` or `FixedDocumentSequence` source. Any other source throws `ArgumentException`.

### Threading

Call the service on the viewer's thread. The store locks its own data.

### Performance

`Flush` writes the whole document each time. With many notes, leave `AutoFlush` off and call `Flush` when you save.

### Extend or replace it

Derive from `AnnotationStore` to keep notes elsewhere, such as a database. Implement add, delete, get, `Flush` and `AutoFlush`. Raise `OnStoreContentChanged` so the service updates.

### Source

- `src/RPF.PresentationFramework/Annotations/AnnotationService.cs`
- `src/RPF.PresentationFramework/Annotations/AnnotationService.Loading.cs`
- `src/RPF.PresentationFramework/Annotations/AnnotationHelper.cs`
- `src/RPF.PresentationFramework/Annotations/AnnotationDocumentPaginator.cs`
- `src/RPF.PresentationFramework/Annotations/Storage/XmlStreamStore.cs`

## See also

- [Flow documents](flow-documents.md)
- [Fixed documents and XPS](fixed-documents-and-xps.md)
- [Ink](ink.md)
