// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the flow view of fixed pages and the rich formats that are made from it: figures of the page structure, images that are not bitmaps,
/// the structure parts of pages that do not come from a package, and the hyperlinks of the page (<c>FixedTextBuilder</c>).
/// </summary>
[NotInParallel]
public sealed class FixedFlowViewTests
{
    /// <summary>The namespace of the document structure parts.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The name of the internal type that finds and loads the structure parts.</summary>
    private const string PartsTypeName = "System.Windows.Documents.FixedStructureParts";

    /// <summary>The destination of the first test link.</summary>
    private const string FirstLink = "http://example.com/first";

    /// <summary>The destination of the second test link.</summary>
    private const string SecondLink = "http://example.com/second";

    /// <summary>The attribute of the first test link in the XAML of a copy.</summary>
    private const string FirstLinkMarkup = $"NavigateUri=\"{FirstLink}\"";

    /// <summary>The attribute of the second test link in the XAML of a copy.</summary>
    private const string SecondLinkMarkup = $"NavigateUri=\"{SecondLink}\"";

    /// <summary>The start of the markup of a hyperlink.</summary>
    private const string HyperlinkMarkup = "<Hyperlink";

    /// <summary>The resolution of the test bitmap in dots per inch.</summary>
    private const double Dpi = 96;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 300;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 700;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The distance between the tops of two lines.</summary>
    private const double LinePitch = 14;

    /// <summary>The width and the height of the test image.</summary>
    private const double ImageSize = 40;

    /// <summary>The top of the test image.</summary>
    private const double ImageTop = 100;

    /// <summary>The top of the text below the test image.</summary>
    private const double BelowImage = 200;

    /// <summary>The left edge of a path that no text lies below.</summary>
    private const double FarLeft = 400;

    /// <summary>The top of a path that no text lies below.</summary>
    private const double FarTop = 250;

    /// <summary>The size of a path that no text lies below.</summary>
    private const double FarSize = 20;

    /// <summary>The top of text that lies below a link path of the first line.</summary>
    private const double FarLine = 60;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of pixels along an edge of the test bitmap.</summary>
    private const int BitmapSize = 2;

    /// <summary>The number of bytes in a row of the test bitmap.</summary>
    private const int BitmapStride = 8;

    /// <summary>The number of bytes in the pixels of the test bitmap.</summary>
    private const int BitmapBytes = 16;

    /// <summary>The part of the image in the XAML package.</summary>
    private const string ImagePart = "Xaml/Image1.png";

    /// <summary>The number of links in a copy that has a link in the text and a leftover.</summary>
    private const int TwoLinks = 2;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A figure structure is a figure of the flow view that holds the paragraph and the image it names, and a figure in the XAML of a copy.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFigureStructureIsAFigure()
    {
        var image = new Image { Name = "Pic", Width = ImageSize, Height = ImageSize, Source = Bitmap() };
        FixedPage.SetLeft(image, Left);
        FixedPage.SetTop(image, ImageTop);
        var viewer = Host(
            Fragments(
                "<FigureStructure><NamedElement NameReference='A'/><NamedElement NameReference='Pic'/></FigureStructure>"
                + "<ParagraphStructure><NamedElement NameReference='B'/></ParagraphStructure>"),
            Text("A", "AAA", FirstLine),
            image,
            Text("B", "BBB", BelowImage));

        var text = CopyAll(viewer);
        var root = FlowRoot(viewer, 0);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(text).IsEqualTo("AAA\n \nBBB");
        await Assert.That(KindOf(root)).IsEqualTo("Section");
        await Assert.That(Kinds(Children(root))).IsEqualTo("Figure,Paragraph");
        await Assert.That(Kinds(Children(Children(root)[0]))).IsEqualTo("Paragraph,Image");
        await Assert.That(xaml).Contains("<Figure");
        await Assert.That(xaml.IndexOf("<Figure", StringComparison.Ordinal)).IsLessThan(xaml.IndexOf("AAA", StringComparison.Ordinal));
        await Assert.That(xaml.IndexOf("AAA", StringComparison.Ordinal)).IsLessThan(xaml.IndexOf("</Figure>", StringComparison.Ordinal));
        await Assert.That(xaml.IndexOf("</Figure>", StringComparison.Ordinal)).IsLessThan(xaml.IndexOf("BBB", StringComparison.Ordinal));
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("AAA");
        await Assert.That(ClipboardText(DataFormats.Html)).Contains("<figure");
        await Assert.That(ClipboardText(DataFormats.XamlPackage)).Contains(ImagePart);
    }

    /// <summary>An image whose source is not a bitmap is copied as an inline container without an image, and the other formats are still written.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADrawingImageIsCopiedWithoutAnImage()
    {
        var drawing = new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new(0, 0, 1, 1)));
        var image = new Image { Width = ImageSize, Height = ImageSize, Source = new DrawingImage(drawing) };
        FixedPage.SetLeft(image, Left);
        FixedPage.SetTop(image, ImageTop);
        var viewer = Host(null, Text(null, "AAA", FirstLine), image, Text(null, "BBB", BelowImage));

        var text = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(text).IsEqualTo("AAA\n \nBBB");
        await Assert.That(xaml).Contains("AAA");
        await Assert.That(xaml).Contains("InlineUIContainer");
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("BBB");
        await Assert.That(ClipboardText(DataFormats.Rtf)).DoesNotContain("\\pict");
        await Assert.That(ClipboardText(DataFormats.Html)).Contains("BBB");
        await Assert.That(ClipboardText(DataFormats.XamlPackage)).DoesNotContain(ImagePart);
    }

    /// <summary>A path that an image brush with a drawing fills is an image without a bitmap too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APathFilledWithADrawingIsCopiedWithoutAnImage()
    {
        var drawing = new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new(0, 0, 1, 1)));
        var painted = new Path
        {
            Data = new RectangleGeometry(new(Left, ImageTop, ImageSize, ImageSize)),
            Fill = new ImageBrush { ImageSource = new DrawingImage(drawing) },
        };
        var viewer = Host(null, Text(null, "AAA", FirstLine), painted, Text(null, "BBB", BelowImage));

        _ = CopyAll(viewer);

        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("BBB");
        await Assert.That(ClipboardText(DataFormats.Rtf)).DoesNotContain("\\pict");
        await Assert.That(ClipboardText(DataFormats.XamlPackage)).DoesNotContain(ImagePart);
    }

    /// <summary>A page that does not come from a package has no structure part, whatever its source: WPF looks for the StoryFragments part only through the relationships of a package.</summary>
    /// <param name="source">The base URI of the page.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("file:///tmp/loose/page.xaml")]
    [Arguments("http://example.com/loose/page.xaml")]
    [Arguments("https://example.com/loose/page.xaml")]
    [Arguments("pack://application:,,,/Pages/Page.xaml")]
    [Arguments("pack://siteoforigin:,,,/Pages/Page.xaml")]
    public async Task APageThatIsNotInAPackageHasNoStructure(string source)
    {
        var page = new FixedPage();
        page.SetValue(BaseUriHelper.BaseUriProperty, new Uri(source));

        await Assert.That(Invoke(PartsTypeName, "GetStoryFragments", page)).IsNull();
    }

    /// <summary>A page that is read from a loose XAML file has no structure part.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ALoosePageReadFromAFileHasNoStructure()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"fixed-flow-{Guid.NewGuid():N}.xaml");
        await File.WriteAllTextAsync(path, "<FixedPage xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='100' Height='100'/>");
        try
        {
            await using var stream = File.OpenRead(path);
            var page = (FixedPage)System.Windows.Markup.XamlReader.Load(stream);
            page.SetValue(BaseUriHelper.BaseUriProperty, new Uri(path));

            await Assert.That(Invoke(PartsTypeName, "GetStoryFragments", page)).IsNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A path with a destination that covers a text run makes the run a hyperlink, whether the path comes before or after the text in the markup, and the link is not repeated.</summary>
    /// <param name="pathFirst">Whether the path comes before the text.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task APathAroundTextMakesTheTextAHyperlink(bool pathFirst)
    {
        var path = LinkPath(FirstLink, new RectangleGeometry(new(0, 0, PageWidth, PageHeight)));
        var text = Text(null, "AAA", FirstLine);
        var viewer = pathFirst ? Host(null, path, text) : Host(null, text, path);

        var plain = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(plain).IsEqualTo("AAA");
        await Assert.That(CountOf(xaml, HyperlinkMarkup)).IsEqualTo(1);
        await Assert.That(xaml).Contains(FirstLinkMarkup);
        await Assert.That(xaml.IndexOf(FirstLinkMarkup, StringComparison.Ordinal)).IsLessThan(xaml.IndexOf("AAA", StringComparison.Ordinal));
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("HYPERLINK");
        await Assert.That(ClipboardText(DataFormats.Html)).Contains("<a ");
    }

    /// <summary>A path in a canvas makes the text a hyperlink too, and the text of the other run is not part of it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APathInACanvasAroundTextMakesTheTextAHyperlink()
    {
        var canvas = new Canvas();
        _ = canvas.Children.Add(LinkPath(FirstLink, new RectangleGeometry(new(0, 0, PageWidth, FirstLine + LinePitch))));
        var viewer = Host(null, canvas, Text(null, "AAA", FirstLine), Text(null, "BBB", FarLine));

        _ = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(CountOf(xaml, HyperlinkMarkup)).IsEqualTo(1);
        await Assert.That(xaml.IndexOf("AAA", StringComparison.Ordinal)).IsGreaterThan(xaml.IndexOf(FirstLinkMarkup, StringComparison.Ordinal));
        await Assert.That(xaml.IndexOf("BBB", StringComparison.Ordinal)).IsGreaterThan(xaml.IndexOf("</Hyperlink>", StringComparison.Ordinal));
    }

    /// <summary>A path that covers no text is a paragraph with an empty hyperlink at the end of the page, in the flow view and the copy, in either order of the markup.</summary>
    /// <param name="pathFirst">Whether the path comes before the text.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task APathThatCoversNothingIsAnEmptyHyperlinkAtTheEndOfThePage(bool pathFirst)
    {
        var path = LinkPath(SecondLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var text = Text(null, "AAA", FirstLine);
        var viewer = pathFirst ? Host(null, path, text) : Host(null, text, path);

        var plain = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);
        var root = FlowRoot(viewer, 0);

        await Assert.That(plain).IsEqualTo("AAA");
        await Assert.That(Kinds(Children(root))).IsEqualTo("Paragraph,Link");
        await Assert.That(CountOf(xaml, HyperlinkMarkup)).IsEqualTo(1);
        await Assert.That(xaml.IndexOf("AAA", StringComparison.Ordinal)).IsLessThan(xaml.IndexOf(SecondLinkMarkup, StringComparison.Ordinal));
    }

    /// <summary>A link that covers text is not a leftover, and one that does not is, when a page has both; the element's own destination wins over a path.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementsWithTheirOwnDestinationAreLinksAndOtherPathsAreLeftovers()
    {
        var own = Text(null, "AAA", FirstLine);
        FixedPage.SetNavigateUri(own, new(FirstLink));
        var far = LinkPath(SecondLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var viewer = Host(null, own, Text(null, "BBB", FarLine), far);

        _ = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(CountOf(xaml, HyperlinkMarkup)).IsEqualTo(TwoLinks);
        await Assert.That(xaml).Contains(FirstLinkMarkup);
        await Assert.That(xaml).Contains(SecondLinkMarkup);
    }

    /// <summary>A destination of any scheme is written to the XAML, RTF and HTML of a copy as it is, as WPF writes whatever the destination is.</summary>
    /// <param name="destination">The destination of the element.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("ftp://example.com/file")]
    [Arguments("pack://application:,,,/Document.xaml")]
    [Arguments("file:///tmp/document.txt")]
    public async Task ADestinationOfAnySchemeIsWrittenToTheCopy(string destination)
    {
        var own = Text(null, "AAA", FirstLine);
        FixedPage.SetNavigateUri(own, new(destination));
        var viewer = Host(null, own);

        var plain = CopyAll(viewer);

        await Assert.That(plain).IsEqualTo("AAA");
        await Assert.That(ClipboardText(DataFormats.Xaml)).Contains($"NavigateUri=\"{destination}\"");
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains($"HYPERLINK \"{destination}\"");
        await Assert.That(ClipboardText(DataFormats.Html)).Contains($"href=\"{destination}\"");
    }

    /// <summary>A leftover link of a path that no text lies below is written with a destination of any scheme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ALeftoverWithAFileDestinationIsWrittenToTheCopy()
    {
        const string destination = "file:///tmp/leftover.txt";
        var path = LinkPath(destination, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var viewer = Host(null, Text(null, "AAA", FirstLine), path);

        _ = CopyAll(viewer);

        await Assert.That(ClipboardText(DataFormats.Xaml)).Contains($"NavigateUri=\"{destination}\"");
    }

    /// <summary>A selection that ends at the last character of the text of a page does not hold the leftover link at the end of the page; Select All and a selection to the end of the document do.</summary>
    /// <param name="command">The name of the selection command.</param>
    /// <param name="holdsLeftover">Whether the copy holds the leftover link.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(ApplicationCommands.SelectAll), true)]
    [Arguments(nameof(EditingCommands.SelectToDocumentEnd), true)]
    [Arguments(nameof(EditingCommands.SelectToLineEnd), false)]
    public async Task OnlyASelectionToTheEndOfTheFlowHoldsTheLeftoverLink(string command, bool holdsLeftover)
    {
        var path = LinkPath(SecondLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var viewer = Host(null, Text(null, "AAA", FirstLine), path);

        Select(viewer, command);
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("AAA");
        await Assert.That(ClipboardText(DataFormats.Xaml).Contains(SecondLinkMarkup, StringComparison.Ordinal)).IsEqualTo(holdsLeftover);
    }

    /// <summary>A selection that ends on a later page holds the leftover link of the pages it passes, and the leftover of the last page only when it reaches the end of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionThatEndsOnALaterPageHoldsTheLeftoversBeforeIt()
    {
        var first = LinkPath(FirstLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var second = LinkPath(SecondLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var viewer = HostPages([Text(null, "AAA", FirstLine), first], [Text(null, "BBB", FirstLine), second]);

        Select(viewer, nameof(EditingCommands.SelectDownByLine));
        ApplicationCommands.Copy.Execute(null, viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(xaml).Contains(FirstLinkMarkup);
        await Assert.That(xaml).DoesNotContain(SecondLinkMarkup);

        Select(viewer, nameof(ApplicationCommands.SelectAll));
        ApplicationCommands.Copy.Execute(null, viewer);
        xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(xaml).Contains(FirstLinkMarkup);
        await Assert.That(xaml).Contains(SecondLinkMarkup);
    }

    /// <summary>Select All reaches the leftover link of a last page that has no text, and a selection to the end of the text does not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllHoldsTheLeftoverOfALastPageWithoutText()
    {
        var far = LinkPath(SecondLink, new RectangleGeometry(new(FarLeft, FarTop, FarSize, FarSize)));
        var viewer = HostPages([Text(null, "AAA", FirstLine)], [far]);

        Select(viewer, nameof(EditingCommands.SelectToLineEnd));
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(ClipboardText(DataFormats.Xaml)).DoesNotContain(SecondLinkMarkup);

        Select(viewer, nameof(ApplicationCommands.SelectAll));
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(ClipboardText(DataFormats.Xaml)).Contains(SecondLinkMarkup);
    }

    /// <summary>Gets the root element of the flow view of a page.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The root flow element.</returns>
    private static object FlowRoot(DocumentViewer viewer, int page)
    {
        var container = ((IServiceProvider)viewer.Document!).GetService(FrameworkType("System.Windows.Documents.FixedTextContainer"))!;
        var flow = container.GetType().GetMethod("GetFlow", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(container, [page])!;
        return flow.GetType().GetProperty("Root", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(flow)!;
    }

    /// <summary>Gets the children of a flow element.</summary>
    /// <param name="node">The flow element.</param>
    /// <returns>The children.</returns>
    private static List<object> Children(object node)
    {
        var children = (System.Collections.IEnumerable)node.GetType().GetProperty(nameof(Children), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!;
        List<object> result = [];
        foreach (var child in children)
        {
            result.Add(child);
        }

        return result;
    }

    /// <summary>Gets the kind of a flow element as text.</summary>
    /// <param name="node">The flow element.</param>
    /// <returns>The name of the kind.</returns>
    private static string KindOf(object node) => node.GetType().GetProperty("Kind", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!.ToString()!;

    /// <summary>Gets the kinds of flow elements as a comma separated list.</summary>
    /// <param name="nodes">The flow elements.</param>
    /// <returns>The names of the kinds.</returns>
    private static string Kinds(List<object> nodes)
    {
        var names = new string[nodes.Count];
        for (var index = 0; index < names.Length; index++)
        {
            names[index] = KindOf(nodes[index]);
        }

        return string.Join(',', names);
    }

    /// <summary>Finds a type of the framework assembly.</summary>
    /// <param name="name">The full name.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(name, true)!;

    /// <summary>Calls a static non-public method of an internal framework type and unwraps the exception of a failed call.</summary>
    /// <param name="typeName">The full name of the type.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(string typeName, string method, params object?[] arguments)
    {
        try
        {
            return FrameworkType(typeName).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }
    }

    /// <summary>Creates the markup of story fragments.</summary>
    /// <param name="blocks">The markup of the blocks of the one story fragment.</param>
    /// <returns>The markup.</returns>
    private static string Fragments(string blocks) =>
        $"<StoryFragments xmlns='{StructureNamespace}'><StoryFragment FragmentType='Content'>{blocks}</StoryFragment></StoryFragments>";

    /// <summary>Counts how often a text occurs in another.</summary>
    /// <param name="text">The text searched.</param>
    /// <param name="part">The text looked for.</param>
    /// <returns>The number of occurrences.</returns>
    private static int CountOf(string text, string part)
    {
        var count = 0;
        for (var index = text.IndexOf(part, StringComparison.Ordinal); index >= 0; index = text.IndexOf(part, index + part.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>Reads a format of the clipboard as text; the bytes of a package are read as Latin-1, which keeps the names of its entries.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The text; empty when the clipboard has no such format.</returns>
    private static string ClipboardText(string format) => Clipboard.GetData(format) switch
    {
        string text => text,
        byte[] bytes => Encoding.Latin1.GetString(bytes),
        MemoryStream stream => Encoding.Latin1.GetString(stream.ToArray()),
        _ => string.Empty,
    };

    /// <summary>Creates a bitmap of four transparent pixels.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource Bitmap() => BitmapSource.Create(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[BitmapBytes], BitmapStride);

    /// <summary>Creates an invisible path with a destination.</summary>
    /// <param name="uri">The destination.</param>
    /// <param name="data">The outline.</param>
    /// <returns>The path.</returns>
    private static Path LinkPath(string uri, Geometry data)
    {
        var path = new Path { Data = data, Fill = Brushes.Transparent };
        FixedPage.SetNavigateUri(path, new(uri));
        return path;
    }

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="name">The name of the element, or null.</param>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Text(string? name, string text, double top)
    {
        var glyphs = new Glyphs
        {
            FontUri = GlyphsFontFixture.Source,
            UnicodeString = text,
            FontRenderingEmSize = Em,
            Fill = Brushes.Black,
        };
        if (name is not null)
        {
            glyphs.Name = name;
        }

        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Selects all text of a viewer and copies it.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text on the clipboard.</returns>
    private static string CopyAll(DocumentViewer viewer)
    {
        ApplicationCommands.SelectAll.Execute(null, viewer);
        ApplicationCommands.Copy.Execute(null, viewer);
        return Clipboard.GetText();
    }

    /// <summary>Hosts a viewer of a one page document and lays it out.</summary>
    /// <param name="fragments">The markup of the story fragments of the page, or null for a page without structure.</param>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(string? fragments, params UIElement[] elements)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var element in elements)
        {
            _ = page.Children.Add(element);
        }

        if (fragments is not null)
        {
            _ = Invoke(PartsTypeName, "SetStoryFragments", page, Invoke(PartsTypeName, "ParseStoryFragments", fragments));
        }

        return HostDocument([page]);
    }

    /// <summary>Hosts a viewer of a document of pages without structure and lays it out.</summary>
    /// <param name="pages">The elements of each page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostPages(params UIElement[][] pages)
    {
        var list = new List<FixedPage>(pages.Length);
        foreach (var elements in pages)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            foreach (var element in elements)
            {
                _ = page.Children.Add(element);
            }

            list.Add(page);
        }

        return HostDocument(list);
    }

    /// <summary>Runs a selection command on a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="command">The name of the command, in <see cref="ApplicationCommands"/> or <see cref="EditingCommands"/>.</param>
    private static void Select(DocumentViewer viewer, string command)
    {
        var routed = (RoutedCommand)(typeof(ApplicationCommands).GetProperty(command)?.GetValue(null) ?? typeof(EditingCommands).GetProperty(command)!.GetValue(null)!);
        routed.Execute(null, viewer);
    }

    /// <summary>Hosts a viewer of a document of pages and lays it out.</summary>
    /// <param name="pages">The pages.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostDocument(List<FixedPage> pages)
    {
        var document = new FixedDocument();
        foreach (var page in pages)
        {
            _ = document.Pages.Add(new PageContent { Child = page });
        }

        var viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            grid.InvalidateMeasure();
            grid.Measure(new(ViewerWidth, ViewerHeight));
            grid.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            grid.UpdateLayout();
        }

        return viewer;
    }
}
#endif
