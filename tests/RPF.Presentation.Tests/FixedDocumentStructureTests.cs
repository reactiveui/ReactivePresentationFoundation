// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the structure of fixed pages: the DocumentStructure and StoryFragments parts of an XPS package, the reading order and paragraphs that
/// story fragments give the text (<c>FixedDSBuilder</c>), the flow elements of tables and images in the rich formats of a copy, and the text views of the pages.
/// </summary>
[NotInParallel]
public sealed class FixedDocumentStructureTests
{
    /// <summary>The namespace of the document structure parts.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>A content type that is not that of a StoryFragments part.</summary>
    private const string WrongContentType = "application/vnd.ms-package.xps-documentstructure+xml";

    /// <summary>The name of the method that loads the StoryFragments part of a page.</summary>
    private const string StoryMethod = "GetStoryFragments";

    /// <summary>The name of the method that validates the DocumentStructure part of a document.</summary>
    private const string ValidateMethod = "ValidateDocumentStructure";

    /// <summary>The language of the page of the language test.</summary>
    private const string German = "de-DE";

    /// <summary>The number of paragraphs of the page of the language test.</summary>
    private const int TwoParagraphs = 2;

    /// <summary>The name of the method of a text view that finds the position at a point.</summary>
    private const string PositionMethod = "GetTextPositionFromPoint";

    /// <summary>The top of the third line.</summary>
    private const double ThirdLine = FirstLine + (2 * LinePitch);

    /// <summary>The top of the fourth line.</summary>
    private const double FourthLine = FirstLine + (3 * LinePitch);

    /// <summary>The number of rows of the test table.</summary>
    private const int TableRows = 2;

    /// <summary>The number of cells of the test table.</summary>
    private const int TableCells = 4;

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

    /// <summary>The left edge of the first column of the table.</summary>
    private const double TableLeft = 10;

    /// <summary>The x value of the line in the middle of the table.</summary>
    private const double TableMiddle = 110;

    /// <summary>The right edge of the table.</summary>
    private const double TableRight = 210;

    /// <summary>The top of the table.</summary>
    private const double TableTop = 20;

    /// <summary>The y value of the line in the middle of the table.</summary>
    private const double TableCenter = 60;

    /// <summary>The bottom of the table.</summary>
    private const double TableBottom = 100;

    /// <summary>The distance of the text from the left edge of its cell.</summary>
    private const double CellPadding = 10;

    /// <summary>The distance of the text from the top edge of its cell.</summary>
    private const double CellTop = 15;

    /// <summary>The width and the height of the test image.</summary>
    private const double ImageSize = 40;

    /// <summary>The top of the test image.</summary>
    private const double ImageTop = 100;

    /// <summary>The top of the text below the test image.</summary>
    private const double BelowImage = 200;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of pixels along an edge of the test bitmap.</summary>
    private const int BitmapSize = 2;

    /// <summary>The number of bytes in a row of the test bitmap.</summary>
    private const int BitmapStride = 8;

    /// <summary>The number of bytes in the pixels of the test bitmap.</summary>
    private const int BitmapBytes = 16;

    /// <summary>The name of the internal type that finds and loads the structure parts.</summary>
    private const string PartsTypeName = "System.Windows.Documents.FixedStructureParts";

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

    /// <summary>Story fragments give the text the order and the paragraphs of the structure, whatever the layout.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StoryFragmentsOrderAndDivideTheText()
    {
        var viewer = Host(
            Fragments(
                "<ParagraphStructure><NamedElement NameReference='C'/></ParagraphStructure>"
                + "<ParagraphStructure><NamedElement NameReference='A'/><NamedElement NameReference='B'/></ParagraphStructure>"),
            Text("A", "AAA", FirstLine),
            Text("B", "BBB", FirstLine + LinePitch),
            Text("C", "CCC", ThirdLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("CCC\nAAA BBB");
    }

    /// <summary>The elements that no named element refers to follow the structure at the end of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementsThatTheStructureDoesNotNameFollowIt()
    {
        var viewer = Host(
            Fragments("<ParagraphStructure><NamedElement NameReference='B'/></ParagraphStructure>"),
            Text("A", "AAA", FirstLine),
            Text("B", "BBB", FirstLine + LinePitch),
            Text("C", "CCC", ThirdLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BBB\nAAA CCC");
    }

    /// <summary>A structure that names no element of the page does not leave the order to the layout: as in WPF, the elements follow in markup order as one paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StructureThatNamesNothingOfThePageReadsTheElementsInMarkupOrder()
    {
        var viewer = Host(
            Fragments("<ParagraphStructure><NamedElement NameReference='Missing'/></ParagraphStructure>"),
            Text("B", "BBB", FirstLine + LinePitch),
            Text("A", "AAA", FirstLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BBB AAA");
    }

    /// <summary>A named canvas stands for the elements it holds, and a marker of a list item is not read as text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ACanvasAndAListMarkerAreHandledAsTheStructureSays()
    {
        var canvas = new Canvas { Name = "Group" };
        _ = canvas.Children.Add(Text("B", "BBB", FirstLine + LinePitch));
        _ = canvas.Children.Add(Text("C", "CCC", ThirdLine));
        var viewer = Host(
            Fragments(
                "<ListStructure><ListItemStructure Marker='M'><ParagraphStructure><NamedElement NameReference='Group'/></ParagraphStructure></ListItemStructure></ListStructure>"
                + "<ParagraphStructure><NamedElement NameReference='A'/></ParagraphStructure>"),
            Text("M", "AAA", FourthLine),
            canvas,
            Text("A", "AAA", FirstLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BBB CCC\nAAA");
    }

    /// <summary>The StoryFragments part that the relationship of a page part leads to is loaded and validated through the XPS loader.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StoryFragmentsPartOfAPackageIsLoaded()
    {
        using var package = new StructurePackage(Fragments("<ParagraphStructure><NamedElement NameReference='A'/></ParagraphStructure>"));
        var page = package.LoadPage();
        var loaded = Invoke(PartsTypeName, StoryMethod, page);

        await Assert.That(loaded).IsNotNull();
        await Assert.That(loaded!.GetType().Name).IsEqualTo("StoryFragments");
    }

    /// <summary>A page without a StoryFragments relationship, or whose relationship leads to a missing part, has no structure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageWithoutAStoryFragmentsPartHasNoStructure()
    {
        using var withoutRelationship = new StructurePackage(null);
        using var missingPart = new StructurePackage(null, true);

        await Assert.That(Invoke(PartsTypeName, StoryMethod, withoutRelationship.LoadPage())).IsNull();
        await Assert.That(Invoke(PartsTypeName, StoryMethod, missingPart.LoadPage())).IsNull();
    }

    /// <summary>A StoryFragments part with another content type is rejected.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StoryFragmentsPartWithTheWrongContentTypeIsRejected()
    {
        using var package = new StructurePackage(Fragments("<ParagraphStructure/>"), false, WrongContentType);
        var page = package.LoadPage();

        await Assert.That(() => Invoke(PartsTypeName, StoryMethod, page)).Throws<FileFormatException>();
    }

    /// <summary>The DocumentStructure part of a document part is validated: present, absent, and with another root element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentStructurePartIsValidated()
    {
        using var valid = new StructurePackage(null, false, null, $"<DocumentStructure xmlns='{StructureNamespace}'/>");
        using var none = new StructurePackage(null);
        using var wrongRoot = new StructurePackage(null, false, null, Fragments(string.Empty));

        await Assert.That((bool)Invoke(PartsTypeName, ValidateMethod, valid.DocumentUri)!).IsTrue();
        await Assert.That((bool)Invoke(PartsTypeName, ValidateMethod, none.DocumentUri)!).IsFalse();
        await Assert.That(() => Invoke(PartsTypeName, ValidateMethod, wrongRoot.DocumentUri)).Throws<FileFormatException>();
    }

    /// <summary>The detected table of a copied selection is a table of rows and cells in XAML, and the XAML package and the RTF hold it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ATableIsCopiedAsTableElements()
    {
        var viewer = Host(
            null,
            Text(null, "DD", TableCenter + CellTop, TableMiddle + CellPadding),
            Text(null, "AA", TableTop + CellTop, TableLeft + CellPadding),
            Text(null, "CC", TableCenter + CellTop, TableLeft + CellPadding),
            Text(null, "BB", TableTop + CellTop, TableMiddle + CellPadding),
            Rule(TableLeft, TableTop, TableRight, TableTop),
            Rule(TableLeft, TableCenter, TableRight, TableCenter),
            Rule(TableLeft, TableBottom, TableRight, TableBottom),
            Rule(TableLeft, TableTop, TableLeft, TableBottom),
            Rule(TableMiddle, TableTop, TableMiddle, TableBottom),
            Rule(TableRight, TableTop, TableRight, TableBottom));

        _ = CopyAll(viewer);
        var xaml = ClipboardText(DataFormats.Xaml);

        await Assert.That(xaml).Contains("<Table");
        await Assert.That(CountOf(xaml, "<TableRow>") + CountOf(xaml, "<TableRow ")).IsEqualTo(TableRows);
        await Assert.That(CountOf(xaml, "<TableCell")).IsEqualTo(TableCells);
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("\\trowd");
        await Assert.That(ClipboardText(DataFormats.XamlPackage)).Contains("Xaml/Document.xaml");
    }

    /// <summary>An image of a copied selection is an image in an inline UI container, which the XAML package and the RTF hold with its bitmap.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnImageIsCopiedWithItsBitmap()
    {
        var image = new Image { Width = ImageSize, Height = ImageSize, Source = Bitmap() };
        FixedPage.SetLeft(image, Left);
        FixedPage.SetTop(image, ImageTop);
        var viewer = Host(null, Text(null, "AA", FirstLine), image, Text(null, "BB", BelowImage));

        var text = CopyAll(viewer);

        await Assert.That(text).IsEqualTo("AA\n \nBB");
        await Assert.That(ClipboardText(DataFormats.XamlPackage)).Contains("Xaml/Image1.png");
        await Assert.That(ClipboardText(DataFormats.Rtf)).Contains("\\pict");
    }

    /// <summary>The text view of a page answers the position at a point, the rectangle of a position and the line around it, and whether a position is on the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextViewOfAPageAnswersPositionsRectanglesAndLines()
    {
        var viewer = Host(null, Text(null, "AAA", FirstLine), Text(null, "BBB", FirstLine + LinePitch));
        _ = CopyAll(viewer);
        var container = Container(viewer);
        var view = container.GetType().GetMethod("GetTextView", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(container, [0])!;
        var textView = FrameworkType("System.Windows.Documents.ITextView");
        var snapped = textView.GetMethod(PositionMethod)!.Invoke(view, [new Point(Left + 1, FirstLine + 1), true]);
        var far = textView.GetMethod(PositionMethod)!.Invoke(view, [new Point(PageWidth - 1, PageHeight - 1), false]);
        var nearest = textView.GetMethod(PositionMethod)!.Invoke(view, [new Point(PageWidth - 1, PageHeight - 1), true]);
        var rectangle = (Rect)textView.GetMethod("GetRectangleFromTextPosition")!.Invoke(view, [snapped!])!;
        var line = textView.GetMethod("GetLineRange")!.Invoke(view, [snapped!])!;

        await Assert.That((bool)textView.GetMethod("Contains")!.Invoke(view, [snapped!])!).IsTrue();
        await Assert.That(far).IsNull();
        await Assert.That(nearest).IsNotNull();
        await Assert.That(rectangle.Height).IsGreaterThan(0);
        await Assert.That(line).IsNotNull();
        await Assert.That((bool)line.GetType().GetProperty("IsNull", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(line)!).IsFalse();
    }

    /// <summary>Each element of a page structure takes the language of the page, as FixedDSBuilder of WPF sets it on the start node of each semantic element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheElementsOfAPageStructureTakeTheLanguageOfThePage()
    {
        var viewer = HostInLanguage(
            XmlLanguage.GetLanguage(German),
            Fragments("<ParagraphStructure><NamedElement NameReference='B'/></ParagraphStructure><ParagraphStructure><NamedElement NameReference='A'/></ParagraphStructure>"),
            Text("A", "AAA", FirstLine),
            Text("B", "BBB", ThirdLine));
        _ = CopyAll(viewer);
        var paragraphs = Elements(viewer, "Paragraph");

        await Assert.That(paragraphs.Count).IsEqualTo(TwoParagraphs);
        await Assert.That((XmlLanguage)paragraphs[0].GetValue(FrameworkElement.LanguageProperty)).IsEqualTo(XmlLanguage.GetLanguage(German));
        await Assert.That((XmlLanguage)paragraphs[1].GetValue(FrameworkElement.LanguageProperty)).IsEqualTo(XmlLanguage.GetLanguage(German));
    }

    /// <summary>Gets the elements of a kind of the text of the document of a viewer, in the order they start.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="kind">The name of the element type, such as Paragraph.</param>
    /// <returns>The elements.</returns>
    private static List<DependencyObject> Elements(DocumentViewer viewer, string kind)
    {
        var container = Container(viewer);
        var root = (DependencyObject)container.GetType().GetProperty("ContainerElement", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(container)!;
        List<DependencyObject> elements = [];
        CollectElements(root, kind, elements);
        return elements;
    }

    /// <summary>Adds an element of the text and the elements below it that are of a kind.</summary>
    /// <param name="element">The element.</param>
    /// <param name="kind">The name of the element type.</param>
    /// <param name="elements">The list that receives the elements.</param>
    private static void CollectElements(DependencyObject element, string kind, List<DependencyObject> elements)
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic;
        if (element.GetType().GetProperty("Kind", Members)!.GetValue(element)!.ToString() == kind)
        {
            elements.Add(element);
        }

        foreach (var child in (IList)element.GetType().GetProperty("Children", Members)!.GetValue(element)!)
        {
            CollectElements((DependencyObject)child!, kind, elements);
        }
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

    /// <summary>Gets the fixed text container of the document of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) =>
        ((IServiceProvider)viewer.Document!).GetService(FrameworkType("System.Windows.Documents.FixedTextContainer"))!;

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

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="name">The name of the element, or null.</param>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="left">The left edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Text(string? name, string text, double top, double left = Left)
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

        FixedPage.SetLeft(glyphs, left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Creates a stroked line.</summary>
    /// <param name="x1">The x value of the first end.</param>
    /// <param name="y1">The y value of the first end.</param>
    /// <param name="x2">The x value of the second end.</param>
    /// <param name="y2">The y value of the second end.</param>
    /// <returns>The path.</returns>
    private static Path Rule(double x1, double y1, double x2, double y2) => new() { Data = new LineGeometry(new(x1, y1), new(x2, y2)), Stroke = Brushes.Black };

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
    private static DocumentViewer Host(string? fragments, params UIElement[] elements) => HostInLanguage(null, fragments, elements);

    /// <summary>Hosts a viewer of a one page document in a language and lays it out.</summary>
    /// <param name="language">The language of the page, or null for the default.</param>
    /// <param name="fragments">The markup of the story fragments of the page, or null for a page without structure.</param>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostInLanguage(XmlLanguage? language, string? fragments, params UIElement[] elements)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        if (language is not null)
        {
            page.Language = language;
        }

        foreach (var element in elements)
        {
            _ = page.Children.Add(element);
        }

        if (fragments is not null)
        {
            _ = Invoke(PartsTypeName, "SetStoryFragments", page, Invoke(PartsTypeName, "ParseStoryFragments", fragments));
        }

        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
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

    /// <summary>An in-memory XPS package with a page part, a document part, and optionally the structure parts that they have relationships to.</summary>
    private sealed class StructurePackage : IDisposable
    {
        /// <summary>The content type of a StoryFragments part.</summary>
        private const string StoryFragmentsType = "application/vnd.ms-package.xps-storyfragments+xml";

        /// <summary>The content type of a DocumentStructure part.</summary>
        private const string DocumentStructureType = "application/vnd.ms-package.xps-documentstructure+xml";

        /// <summary>The content type of a fixed page part.</summary>
        private const string PageType = "application/vnd.ms-package.xps-fixedpage+xml";

        /// <summary>The content type of a fixed document part.</summary>
        private const string DocumentType = "application/vnd.ms-package.xps-fixeddocument+xml";

        /// <summary>The relationship type of the StoryFragments part of a page.</summary>
        private const string StoryFragmentsRelationship = "http://schemas.microsoft.com/xps/2005/06/storyfragments";

        /// <summary>The relationship type of the DocumentStructure part of a document.</summary>
        private const string DocumentStructureRelationship = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

        /// <summary>The markup of an empty page.</summary>
        private const string EmptyPage = "<FixedPage xmlns='http://schemas.microsoft.com/xps/2005/06' Width='100' Height='100' xml:lang='en-US'/>";

        /// <summary>The markup of an empty document.</summary>
        private const string EmptyDocument = "<FixedDocument xmlns='http://schemas.microsoft.com/xps/2005/06'/>";

        /// <summary>The owned package bytes.</summary>
        private readonly MemoryStream _bytes = new();

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>The location of the registered package.</summary>
        private readonly Uri _packageUri = new($"file:///structure-{Guid.NewGuid():N}.xps");

        /// <summary>The location of the page part.</summary>
        private readonly Uri _pagePart = new("/Documents/1/Pages/1.fpage", UriKind.Relative);

        /// <summary>Initializes a new instance of the <see cref="StructurePackage"/> class.</summary>
        /// <param name="storyFragments">The markup of the StoryFragments part of the page, or null for none.</param>
        /// <param name="missingTarget">Whether the page has a relationship to a StoryFragments part that the package does not hold.</param>
        /// <param name="storyFragmentsType">The content type of the StoryFragments part, or null for the right one.</param>
        /// <param name="documentStructure">The markup of the DocumentStructure part of the document, or null for none.</param>
        public StructurePackage(string? storyFragments, bool missingTarget = false, string? storyFragmentsType = null, string? documentStructure = null)
        {
            _package = Package.Open(_bytes, FileMode.Create, FileAccess.ReadWrite);
            var page = Write(_pagePart, PageType, EmptyPage);
            var documentPart = new Uri("/Documents/1/FixedDocument.fdoc", UriKind.Relative);
            var document = Write(documentPart, DocumentType, EmptyDocument);
            if (storyFragments is not null)
            {
                var target = new Uri("/Documents/1/Structure/Fragments/1.fragment", UriKind.Relative);
                _ = Write(target, storyFragmentsType ?? StoryFragmentsType, storyFragments);
                _ = page.CreateRelationship(target, TargetMode.Internal, StoryFragmentsRelationship);
            }

            if (missingTarget)
            {
                _ = page.CreateRelationship(new("/Documents/1/Structure/Fragments/2.fragment", UriKind.Relative), TargetMode.Internal, StoryFragmentsRelationship);
            }

            if (documentStructure is not null)
            {
                var target = new Uri("/Documents/1/Structure/DocStructure.struct", UriKind.Relative);
                _ = Write(target, DocumentStructureType, documentStructure);
                _ = document.CreateRelationship(target, TargetMode.Internal, DocumentStructureRelationship);
            }

            PackageStore.AddPackage(_packageUri, _package);
            DocumentUri = PackUriHelper.Create(_packageUri, documentPart);
        }

        /// <summary>Gets the pack URI of the document part.</summary>
        public Uri DocumentUri { get; }

        /// <summary>Loads the page part as a fixed page, through the validating loader.</summary>
        /// <returns>The page.</returns>
        public FixedPage LoadPage()
        {
            var type = FrameworkType("System.Windows.Documents.XpsFixedPageMaterializer");
            var method = type.GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic)!;
            return (FixedPage)method.Invoke(null, [_package, _packageUri, _pagePart, null])!;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _bytes.Dispose();
        }

        /// <summary>Writes a part.</summary>
        /// <param name="uri">The location of the part.</param>
        /// <param name="contentType">The content type.</param>
        /// <param name="markup">The XML of the part.</param>
        /// <returns>The part.</returns>
        private PackagePart Write(Uri uri, string contentType, string markup)
        {
            var part = _package.CreatePart(uri, contentType);
            using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
            stream.Write(Encoding.UTF8.GetBytes(markup));
            return part;
        }
    }
}
#endif
