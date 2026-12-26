# Fixed documents and XPS

[Docs](../README.md) > [Documents](README.md) > Fixed documents and XPS

**In one line:** build pages where every item has an exact position, and save them as XPS files.

A [fixed document](README.md) looks the same on screen and on paper. XPS (XML Paper Specification) is Microsoft's file format for these pages. It was made to compete with PDF (Portable Document Format).

> [!TIP]
> **XPS is not used much today.** For new files that other people will open, use PDF. RPF supports XPS so that older WPF apps and files keep working.

## Show a fixed page

> [!IMPORTANT]
> **Limit: create fixed documents in C#.** The portable XAML compiler does not accept `FixedDocument`, `FixedPage`, `PageContent`, `Glyphs` or `DocumentViewer` yet.

```csharp
using System.Windows.Controls;
using System.Windows.Documents;

static FixedDocument BuildDocument(string title)
{
    var text = new TextBlock { Text = title, FontSize = 24 };
    FixedPage.SetLeft(text, 72);
    FixedPage.SetTop(text, 72);

    var page = new FixedPage { Width = 793.7, Height = 1122.5 };
    page.Children.Add(text);

    var content = new PageContent { Child = page };
    var document = new FixedDocument();
    document.Pages.Add(content);
    return document;
}
```

Then show it in a `DocumentViewer`, for example as the whole content of a window:

```csharp
var viewer = new DocumentViewer { Document = BuildDocument("Certificate") };
Content = viewer;
```

`DocumentViewer` is the [viewer](README.md) for fixed documents. It has zoom, page fit, [find](text-search-and-find.md) and print buttons.

Sizes are in [device-independent units](../fundamentals/layout.md). This page is A4 paper size.

## Know the parts of a fixed document

| Type | What it is |
|---|---|
| `FixedDocumentSequence` | A list of fixed documents, shown as one |
| `FixedDocument` | A list of pages |
| `PageContent` | A placeholder for one page, which can load it when needed |
| `FixedPage` | One page. Place children with `FixedPage.Left` and `FixedPage.Top` |
| `Glyphs` | Text drawn from exact letter shapes in a font |

`FixedPage.Left` and `FixedPage.Top` are [attached properties](../fundamentals/attached-properties.md) that you set on the children of a page.

`PageContent.Source` can name a page file instead of holding the page. RPF then loads the page when the viewer needs it.

## Read fixed text through UI Automation

The viewer's text pattern exposes glyphs in reading order. Set both `Glyphs.OriginX` and `Glyphs.OriginY` to define the baseline, even when you also use attached page offsets. A glyph element's layout rectangle can extend above its first character.

`ITextRangeProvider.GetText` separates paragraphs and pages with CRLF. A length limit counts each UTF-16 code unit, so a prefix can end between the carriage return and line feed. `FindText` matches literal line feeds inside glyph text. A search stops at a paragraph, page or document boundary. A selection can span those boundaries by moving its endpoints.

## Load a fixed document or page over HTTPS

Set `DocumentReference.Source` or `PageContent.Source` to an HTTPS URI. Serve loose XAML as `application/xaml+xml`. A response with `text/plain` also loads when the final path ends in `.xaml`. Both loaders reject `text/html` and `application/x-ms-xbap` with `ApplicationException`.

On Windows, the desktop host installs the Internet settings provider. A standalone caller without that provider can get a different default-credential decision for a host name such as `localhost`.

## Save an XPS file

Save XPS when an app or process you already have needs it. An XPS file is a package. A package is a ZIP file with named parts and links between them, handled by `System.IO.Packaging`. Each page is its own part, and it links to the fonts and images it uses.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Sequence(["Fixed document sequence (.fdseq)"]):::model
    Document(["Fixed document (.fdoc)"]):::model
    Page(["Fixed page (.fpage)"]):::model
    Fonts(["Fonts"]):::neutral
    Images(["Images"]):::neutral

    Sequence -->|"lists"| Document
    Document -->|"lists"| Page
    Page -->|"links to"| Fonts
    Page -->|"links to"| Images

    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

```csharp
using System.IO;
using System.Windows.Xps.Packaging;

using var xps = new XpsDocument(path, FileAccess.ReadWrite);
XpsDocument.CreateXpsDocumentWriter(xps).Write(BuildDocument("Certificate"));
```

Choose a new file name. Writing takes time, so use `WriteAsync` for large documents. The writer also takes a [paginator](paginators.md) or a [visual](../graphics/drawings-and-visuals.md).

## Open an XPS file

```csharp
using System.IO;
using System.Windows.Xps.Packaging;

var xps = new XpsDocument(path, FileAccess.Read);
viewer.Document = xps.GetFixedDocumentSequence();
```

> [!NOTE]
> **Keep `xps` open while viewing.** The viewer needs it to show the pages. Call `xps.Close()` when the view closes.

## Watch the viewer

This example shows the zoom level as it changes.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

var subscription = viewer.ObserveZoom().Subscribe(zoom => status.Text = $"Zoom {zoom:F0}%");

// When the view closes:
subscription.Dispose();
```

`status` is a `TextBlock`.

## Draw exact text with Glyphs

`Glyphs` places letter shapes by hand. XPS files use it for text. Use `TextBlock` for normal text.

```csharp
using System.Windows.Documents;
using System.Windows.Media;

var glyphs = new Glyphs
{
    FontUri = new Uri(fontPath),
    FontRenderingEmSize = 24,
    UnicodeString = "Hello",
    OriginX = 72,
    OriginY = 100,
    Fill = Brushes.Black,
};
page.Children.Add(glyphs);
```

`fontPath` must be the full path of a font file that exists. `page` is a `FixedPage`. The `Indices` property sets the letter shapes and spacing.

## Know what is written as an image

XPS cannot describe everything a screen can draw. RPF writes these as images:

- A control with an `Effect`, such as blur or drop shadow, with everything inside it.
- 3D views and video frames.
- Text in a font that does not allow embedding.

## Sign an XPS file

RPF can sign XPS packages. On Linux and macOS you must supply a certificate, because there is no system certificate picker.

## Limits

- Some XPS packaging and serialization members are partial.
- Text order, selection, search and links in fixed documents can differ from WPF.
- Loading pages from web addresses can fail.
- Opening `.xps` files made by other programs can fail on unusual content. Test the files you need.

## Go deeper

The types are [`FixedDocument` and `FixedPage`](../reference/system-windows-documents.md) and [`XpsDocument`](../reference/system-windows-xps.md).

### How it works

- `FixedDocument` has a paginator with one page per `PageContent`.
- A `PageContent` with a `Source` loads its page when it is asked for. It keeps only a weak link, so an unused page can be collected.
- `GetFixedDocumentSequence` reads the root part of the package with the restricted XAML reader.

### Every option

| Member | Default | Effect |
|---|---|---|
| `XpsDocument(path, access, compression)` | `CompressionOption.Maximum` | Opens or creates a package |
| `XpsDocument(Package)` | | Uses a package you opened |
| `CoreDocumentProperties` | | Title, creator and other package data |
| `IsReader`, `IsSignable` | | What the package allows |
| `SignDigitally` | | Signs with an `X509Certificate` |
| `Close` | | Closes the package |

`PageContent.Source` accepts a part of an open package, a local `.xaml` file, or an HTTP address. Package parts must be registered in `PackageStore`.

### Exceptions and edge cases

| Exception | When |
|---|---|
| `XpsPackagingException` | `GetFixedDocumentSequence` on a package not open for reading, or without a path |
| `NotSupportedException` | A `PageContent.Source` type that RPF does not load |
| `ApplicationException` | A loaded page has the wrong type or content type |
| `InvalidOperationException` | Signing or other use after the document was closed |

`GetFixedDocumentSequence` returns `null` when the package has no starting part. `XpsDocument(Package)` has no path, so use the constructor that takes a path.

### Threading

Write and read on one UI thread. `XpsDocumentWriter` throws `InvalidOperationException` from another thread.

### Performance

- Pages with `Source` load only when needed.
- Effects and similar content become images at 150 DPI, up to 3840 by 2160 pixels.

### Differences from WPF

- On Windows and macOS, some text is written as outline shapes when the font file cannot be found.
- By default, only Windows sends your sign-in details to a web server, and only to local and trusted hosts.
- A server that needs Windows sign-in refuses the request on Linux and macOS.
- The AppContext switch `Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials` always sends the details.
- Separate page files are loaded with a restricted XAML reader that allows only framework types.

### Source

- `src/RPF.PresentationFramework/Documents/FixedDocumentPaginator.cs`
- `src/RPF.PresentationFramework/Documents/PageContent.SourceLoading.cs`
- `src/RPF.ReachFramework/Xps/Packaging/XpsDocument.cs`
- `src/RPF.ReachFramework/Framework/Serialization/`

## See also

- [Printing](printing.md)
- [Annotations](annotations.md)
- [Save and load XAML](serialization.md)
