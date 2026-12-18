// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text of fixed documents in a viewer: node paths, the selection by the mouse with its highlights, Copy, SelectAll and Find.</summary>
[NotInParallel]
public sealed class FixedDocumentTextTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 120;

    /// <summary>The width of the viewer, which leaves the find tool bar room to show all its items.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 600;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The advance of one character in device independent pixels.</summary>
    private const double CharacterWidth = 6;

    /// <summary>The left edge of the first line.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double Top = 10;

    /// <summary>The top of the second line.</summary>
    private const double SecondTop = 50;

    /// <summary>The left edge of the second run of the first line.</summary>
    private const double Gap = 60;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The tool tip of the button to the next match.</summary>
    private const string FindNext = "Find Next";

    /// <summary>The name of the internal property that holds the highlights of a document.</summary>
    private const string HighlightsName = "Highlights";

    /// <summary>The page index that the test node is made for.</summary>
    private const int NodePage = 3;

    /// <summary>The number of levels below the page of the test node: the canvas and the element.</summary>
    private const int NodeLevels = 2;

    /// <summary>The tolerance of coordinates.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The width of two characters.</summary>
    private const double TwoCharacters = 12;

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>An index that no page has.</summary>
    private const int OutOfRange = 99;

    /// <summary>The binding flags of the members that the tests reach by reflection.</summary>
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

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

    /// <summary>A node of an element has the page, the index of its canvas and its index in the canvas, and leads back to the element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NodesLeadBackToTheirElements()
    {
        var fixture = Build();
        var node = Invoke(fixture.FirstPage, "CreateFixedNode", NodePage, fixture.Runs[1])!;

        await Assert.That(Read<int>(node, "ChildLevels")).IsEqualTo(NodeLevels);
        await Assert.That(Invoke(fixture.FirstPage, "GetElement", node)).IsSameReferenceAs(fixture.Runs[1]);
        await Assert.That(Invoke(fixture.FirstPage, "GetGlyphsElement", node)).IsSameReferenceAs(fixture.Runs[1]);
    }

    /// <summary>An element that is not on the page cannot have a node.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementsOutsideThePageHaveNoNode()
    {
        var fixture = Build();

        await Assert.That(() => Invoke(fixture.FirstPage, "CreateFixedNode", 0, new Glyphs())).Throws<ArgumentException>();
    }

    /// <summary>A node that does not lead to an element of the page gives nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OutOfRangeNodesLeadNowhere()
    {
        var fixture = Build();
        var node = typeof(FixedPage).Assembly.GetType("System.Windows.Documents.FixedNode")!
            .GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [0, new[] { OutOfRange }])!;

        await Assert.That(Invoke(fixture.FirstPage, "GetElement", node)).IsNull();
        await Assert.That(Invoke(fixture.FirstPage, "GetGlyphsElement", node)).IsNull();
    }

    /// <summary>The viewer gives a highlight adorner to each page of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EachPageGetsAHighlightAdorner()
    {
        var fixture = Host();
        var adorners = AdornerLayer.GetAdornerLayer(fixture.FirstPage)!.GetAdorners(fixture.FirstPage);

        await Assert.That(adorners).IsNotNull();
        await Assert.That(adorners!.Length).IsEqualTo(1);
    }

    /// <summary>Dragging over text selects it, shows highlights on the page, and Copy puts the selected text on the clipboard.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingSelectsAndCopiesText()
    {
        var fixture = Host();
        var start = fixture.Runs[0].TranslatePoint(new(1, MiddleOfLine), fixture.Viewer);
        var end = fixture.Runs[0].TranslatePoint(new(TwoCharacters + 1, MiddleOfLine), fixture.Viewer);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, fixture.Viewer)).IsFalse();

        fixture.Viewer.DispatchPointerMoved(start);
        fixture.Viewer.DispatchPointerPressed(start);
        fixture.Viewer.DispatchPointerMoved(end);
        fixture.Viewer.DispatchPointerReleased(end);

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, fixture.Viewer)).IsTrue();
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("AB");
        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Count).IsEqualTo(1);
    }

    /// <summary>The highlight adorner draws the selected characters of the page, and nothing is drawn after the selection is cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HighlightAdornerDrawsTheSelectedCharacters()
    {
        var fixture = Host();
        var adorner = AdornerLayer.GetAdornerLayer(fixture.FirstPage)!.GetAdorners(fixture.FirstPage)![0];
        var start = fixture.Runs[0].TranslatePoint(new(1, MiddleOfLine), fixture.Viewer);
        var end = fixture.Runs[0].TranslatePoint(new(TwoCharacters + 1, MiddleOfLine), fixture.Viewer);
        fixture.Viewer.DispatchPointerMoved(start);
        fixture.Viewer.DispatchPointerPressed(start);
        fixture.Viewer.DispatchPointerMoved(end);
        fixture.Viewer.DispatchPointerReleased(end);

        var (offset, bounds) = FindHighlight(Draw(adorner), Matrix.Identity)!.Value;

        await Assert.That(offset.OffsetX).IsEqualTo(Left).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(TwoCharacters).Within(Tolerance);
        fixture.Viewer.DispatchPointerPressed(fixture.FirstPage.TranslatePoint(new(PageWidth - 1, PageHeight - 1), fixture.Viewer));
        await Assert.That(Draw(adorner)).IsNull();
    }

    /// <summary>A change of the selection draws again only the pages whose highlights changed, as WPF draws again only the pages of the changed ranges.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AChangedSelectionDrawsOnlyThePagesWhoseHighlightsChanged()
    {
        var fixture = Host();
        var first = AdornerLayer.GetAdornerLayer(fixture.FirstPage)!.GetAdorners(fixture.FirstPage)![0];
        var second = AdornerLayer.GetAdornerLayer(fixture.SecondPage)!.GetAdorners(fixture.SecondPage)![0];
        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        await Assert.That(first.IsArrangeValid).IsFalse();
        fixture.Viewer.UpdateLayout();
        await Assert.That(first.IsArrangeValid).IsTrue();
        await Assert.That(second.IsArrangeValid).IsTrue();

        EditingCommands.SelectLeftByCharacter.Execute(null, fixture.Viewer);

        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Contains(fixture.FirstPage)).IsTrue();
        await Assert.That(first.IsArrangeValid).IsTrue();
        await Assert.That(second.IsArrangeValid).IsFalse();
    }

    /// <summary>Pressing away from the text clears the selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PressingAwayFromTheTextClearsTheSelection()
    {
        var fixture = Host();
        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, fixture.Viewer)).IsTrue();

        var away = fixture.FirstPage.TranslatePoint(new(PageWidth - 1, PageHeight - 1), fixture.Viewer);
        fixture.Viewer.DispatchPointerMoved(away);
        fixture.Viewer.DispatchPointerPressed(away);
        fixture.Viewer.DispatchPointerReleased(away);

        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Count).IsEqualTo(0);
    }

    /// <summary>Select all and Copy give the text of every page in markup order; runs on one line are joined by a space.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllCopiesTheTextOfEveryPage()
    {
        var fixture = Host();

        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("ABA EB\nAB\nBAE");
    }

    /// <summary>The Find command shows the find tool bar, and a search selects the match and highlights it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindSelectsTheMatch()
    {
        var fixture = Host();
        var host = ShowFind(fixture.Viewer);
        await Assert.That(host.Content).IsNotNull();

        Search(host, "EB");
        Click(host, FindNext);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("EB");
        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Count).IsEqualTo(1);
    }

    /// <summary>A search again continues behind the selected match and goes on to the next page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindAgainGoesOnToTheNextMatch()
    {
        var fixture = Host();
        var host = ShowFind(fixture.Viewer);
        Search(host, "b");

        Click(host, FindNext);
        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Contains(fixture.FirstPage)).IsTrue();
        Click(host, FindNext);
        Click(host, FindNext);
        Click(host, FindNext);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("B");
        await Assert.That(((IDictionary)Read<object>(fixture.Document, HighlightsName)).Contains(fixture.SecondPage)).IsTrue();
    }

    /// <summary>The text of a document sequence spans its documents: select all copies it, and a search finds a match in the last document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SequenceTextSpansItsDocuments()
    {
        var built = Build();
        var tail = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = tail.Children.Add(CreateGlyphs("EAE", Left, Top));
        var tailDocument = new FixedDocument();
        _ = tailDocument.Pages.Add(new PageContent { Child = tail });
        var sequence = new FixedDocumentSequence();
        foreach (var document in new[] { built.Document, tailDocument })
        {
            DocumentReference reference = new();
            reference.SetDocument(document);
            sequence.References.Add(reference);
        }

        var viewer = new DocumentViewer { Document = sequence };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);

        ApplicationCommands.SelectAll.Execute(null, viewer);
        ApplicationCommands.Copy.Execute(null, viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("ABA EB\nAB\nBAE\nEAE");

        var host = ShowFind(viewer);
        Search(host, "eae");
        Click(host, FindNext);
        ApplicationCommands.Copy.Execute(null, viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("EAE");
        await Assert.That(((IDictionary)Read<object>(tailDocument, HighlightsName)).Contains(tail)).IsTrue();
    }

    /// <summary>Escape closes the find tool bar and the Find command shows it again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EscapeClosesTheFindToolBar()
    {
        var fixture = Host();
        var host = ShowFind(fixture.Viewer);
        await Assert.That(host.Content).IsNotNull();

        var args = new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = fixture.Viewer };
        fixture.Viewer.RaiseEvent(args);

        await Assert.That(args.Handled).IsTrue();
        await Assert.That(host.Content).IsNull();
        await Assert.That(ShowFind(fixture.Viewer).Content).IsNotNull();
    }

    /// <summary>The Find command stays disabled without a document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindNeedsADocument()
    {
        var viewer = new DocumentViewer();
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(viewer);
        Layout(host);

        await Assert.That(ApplicationCommands.Find.CanExecute(null, viewer)).IsFalse();
    }

    /// <summary>Finds a member of a boxed internal value or an instance by reflection and reads it.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="instance">The instance.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T Read<T>(object instance, string name) =>
        (T)instance.GetType().GetProperty(name, Internal)!.GetValue(instance)!;

    /// <summary>Calls an internal method by reflection.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, params object[] arguments)
    {
        try
        {
            return instance.GetType().GetMethod(name, Internal)!.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            throw inner;
        }
    }

    /// <summary>Shows the find tool bar of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The host of the find tool bar.</returns>
    private static ContentControl ShowFind(DocumentViewer viewer)
    {
        ApplicationCommands.Find.Execute(null, viewer);
        Layout((FrameworkElement)viewer.Parent);
        return (ContentControl)viewer.Template!.FindName(FindHostName, viewer)!;
    }

    /// <summary>Types the search text into the search box.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="text">The text.</param>
    private static void Search(ContentControl host, string text) => FlowDocumentPageViewerStyleTests.Find<TextBox>(host)!.Text = text;

    /// <summary>Clicks a button of the find tool bar.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="toolTip">The tool tip of the button.</param>
    private static void Click(ContentControl host, string toolTip) =>
        FlowDocumentPageViewerStyleTests.Find<Button>(host, button => (button.ToolTip as string) == toolTip)!.RaiseEvent(new(ButtonBase.ClickEvent));

    /// <summary>Finds the rectangle that is drawn with the selection brush.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <param name="matrix">The transform of the drawing so far.</param>
    /// <returns>The transform of the rectangle and its bounds, or null when there is none.</returns>
    private static (Matrix Transform, Rect Bounds)? FindHighlight(Drawing? drawing, Matrix matrix)
    {
        if (drawing is GeometryDrawing { Geometry: { } geometry } leaf && ReferenceEquals(leaf.Brush, SystemColors.HighlightBrush))
        {
            return (matrix, geometry.Bounds);
        }

        if (drawing is not DrawingGroup group)
        {
            return null;
        }

        var inner = group.Transform is { } transform ? transform.Value * matrix : matrix;
        foreach (var child in group.Children)
        {
            if (FindHighlight(child, inner) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Renders an element and returns what it retained.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The drawing, or null when the element drew nothing.</returns>
    private static DrawingGroup? Draw(UIElement element)
    {
        element.InvalidateVisual();
        using (DrawingRecorder recorder = new())
        {
            element.RenderDrawing(recorder);
        }

        return VisualTreeHelper.GetDrawing(element);
    }

    /// <summary>Measures and arranges a host until the viewer has settled.</summary>
    /// <param name="host">The host.</param>
    private static void Layout(FrameworkElement host)
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            host.InvalidateMeasure();
            host.Measure(new(ViewerWidth, ViewerHeight));
            host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            host.UpdateLayout();
        }
    }

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double left, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, left);
        FixedPage.SetTop(glyphs, top);
        Canvas.SetLeft(glyphs, left);
        Canvas.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Creates a document of two pages: the first has a canvas with the runs ABA and EB on one line and AB on another; the second has BAE.</summary>
    /// <returns>The document and its parts.</returns>
    private static Fixture Build()
    {
        var first = CreateGlyphs("ABA", Left, Top);
        var second = CreateGlyphs("EB", Gap, Top);
        var third = CreateGlyphs("AB", Left, SecondTop);
        var canvas = new Canvas();
        _ = canvas.Children.Add(first);
        _ = canvas.Children.Add(second);
        var firstPage = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = firstPage.Children.Add(canvas);
        _ = firstPage.Children.Add(third);
        var secondPage = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = secondPage.Children.Add(CreateGlyphs("BAE", Left, Top));
        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = firstPage });
        _ = document.Pages.Add(new PageContent { Child = secondPage });
        return new(document, firstPage, secondPage, [first, second, third], null!);
    }

    /// <summary>Hosts a viewer of the document in an adorner decorator and lays it out.</summary>
    /// <returns>The document and its parts.</returns>
    private static Fixture Host()
    {
        var built = Build();
        var viewer = new DocumentViewer { Document = built.Document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return built with { Viewer = viewer };
    }

    /// <summary>The parts of a test document.</summary>
    /// <param name="Document">The document.</param>
    /// <param name="FirstPage">The first page.</param>
    /// <param name="SecondPage">The second page.</param>
    /// <param name="Runs">The glyph elements of the first page in markup order.</param>
    /// <param name="Viewer">The viewer, when hosted.</param>
    private sealed record Fixture(FixedDocument Document, FixedPage FirstPage, FixedPage SecondPage, Glyphs[] Runs, DocumentViewer Viewer);
}
#endif
