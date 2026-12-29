// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the word and paragraph units of the UI Automation text pattern of a fixed document. They work on <c>ITextPointer</c> positions as WPF's
/// <c>TextRangeAdaptor</c> does: a range expands to the unit that holds its start, a move by word stops at the end of a paragraph and at the start of the next
/// one, a move by paragraph goes to the start of the next paragraph, and a call reads only the pages that it touches. The document has three pages: the first
/// has a paragraph of two lines ("AB CD" and "DE AB") and a paragraph of one line ("BC DE"), the second a paragraph of two lines ("CD AB" and "EA BD") and the
/// third a paragraph of one line ("AB").
/// </summary>
[NotInParallel]
public sealed class FixedTextUnitAutomationTests
{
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
    private const double FirstTop = 10;

    /// <summary>The top of the second line of a paragraph.</summary>
    private const double SecondTop = 24;

    /// <summary>The top of a paragraph that follows another one.</summary>
    private const double ParagraphTop = 100;

    /// <summary>The distance from the left edge of a run to a point inside its second word.</summary>
    private const double InsideSecondWord = 21;

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of pages of the long document.</summary>
    private const int LongPages = 12;

    /// <summary>The index of the page of the long document that the ranges are made on.</summary>
    private const int MiddlePage = 6;

    /// <summary>The number of pages next to the page of a range, which a unit may read.</summary>
    private const int NeighbourPages = 2;

    /// <summary>The number of moves by word from the first word that visit the words of both paragraphs of the first page and the break after each of them.</summary>
    private const int WordMovesOverTwoParagraphs = 7;

    /// <summary>The number of moves by word from the first word that reach the first word of the second paragraph.</summary>
    private const int WordMovesToTheSecondParagraph = 5;

    /// <summary>A number of units that reaches far past the end of the text.</summary>
    private const int PastTheEnd = 50;

    /// <summary>The name of the property of a viewer that holds the text container.</summary>
    private const string FixedTextName = "FixedText";

    /// <summary>The name of the field of a container that holds the pages that were read.</summary>
    private const string PagesFieldName = "_pages";

    /// <summary>The binding flags of the internal members that the tests reach.</summary>
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The text of the first paragraph.</summary>
    private const string FirstParagraph = "AB CD DE AB";

    /// <summary>The text of the second paragraph.</summary>
    private const string SecondParagraph = "BC DE";

    /// <summary>The text of the third paragraph.</summary>
    private const string ThirdParagraph = "CD AB EA BD";

    /// <summary>The text of the fourth paragraph.</summary>
    private const string FourthParagraph = "AB";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A range of several units is cut to the unit that holds its start, as the text pattern specifies for the end of an expanded range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpandingARangeOfSeveralUnitsGivesTheUnitOfItsStart()
    {
        var text = TextOf(Host());

        await Assert.That(Expanded(text.DocumentRange, TextUnit.Word)).IsEqualTo("AB ");
        await Assert.That(Expanded(text.DocumentRange, TextUnit.Paragraph)).IsEqualTo(FirstParagraph);
    }

    /// <summary>Moving by word visits the words of a paragraph, the paragraph break as a step of its own, and the words of the next paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingByWordsStepsOverTheParagraphBreak()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Word);
        var steps = new List<string> { range.GetText(-1) };

        for (var step = 0; step < WordMovesOverTwoParagraphs; step++)
        {
            await Assert.That(range.Move(TextUnit.Word, 1)).IsEqualTo(1);
            steps.Add(range.GetText(-1));
        }

        await Assert.That(steps[0]).IsEqualTo("AB ");
        await Assert.That(steps[1]).IsEqualTo("CD ");
        await Assert.That(steps[2]).IsEqualTo("DE ");
        await Assert.That(steps[3]).IsEqualTo("AB");
        await Assert.That(string.IsNullOrWhiteSpace(steps[4])).IsTrue();
        await Assert.That(steps[5]).IsEqualTo("BC ");
        await Assert.That(steps[6]).IsEqualTo("DE");
        await Assert.That(string.IsNullOrWhiteSpace(steps[WordMovesOverTwoParagraphs])).IsTrue();
    }

    /// <summary>Moving back by word goes from the start of a paragraph to the paragraph break and then to the last word of the paragraph before it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingBackByWordsStepsOverTheParagraphBreak()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Word);
        _ = range.Move(TextUnit.Word, WordMovesToTheSecondParagraph);
        await Assert.That(range.GetText(-1)).IsEqualTo("BC ");

        await Assert.That(range.Move(TextUnit.Word, -1)).IsEqualTo(-1);
        await Assert.That(string.IsNullOrWhiteSpace(range.GetText(-1))).IsTrue();
        await Assert.That(range.Move(TextUnit.Word, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("AB");
        await Assert.That(range.Move(TextUnit.Word, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("DE ");
    }

    /// <summary>Moving by paragraph goes from paragraph to paragraph over the end of a page, and the paragraphs are the whole paragraph with its lines joined.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingByParagraphsCrossesThePages()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Paragraph);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstParagraph);

        await Assert.That(range.Move(TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(SecondParagraph);
        await Assert.That(range.Move(TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(ThirdParagraph);
        await Assert.That(range.Move(TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);
        await Assert.That(range.Move(TextUnit.Paragraph, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo(ThirdParagraph);
        await Assert.That(range.Move(TextUnit.Paragraph, -NeighbourPages)).IsEqualTo(-NeighbourPages);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstParagraph);
    }

    /// <summary>
    /// A move by paragraph forward from the last paragraph counts as one unit and leaves the range on the paragraph, because the position snaps to the end of the
    /// paragraph before the move to the next insertion position fails; this is what the code of WPF's text range adaptor does.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingPastTheLastParagraphSnapsLikeWpf()
    {
        var range = TextOf(Host()).DocumentRange;
        _ = range.Move(TextUnit.Paragraph, PastTheEnd);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);

        var moved = range.Move(TextUnit.Paragraph, 1);

        await Assert.That(moved).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);
    }

    /// <summary>The end of a range moves by words and by paragraphs, and an end that is moved to the end of a unit keeps the whole unit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EndpointsMoveByWordsAndParagraphsOverThePages()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Word);

        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Word, NeighbourPages)).IsEqualTo(NeighbourPages);
        await Assert.That(range.GetText(-1)).IsEqualTo("AB CD DE ");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstParagraph);
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo($"{FirstParagraph}\r\n{SecondParagraph}");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(SecondParagraph);
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1).EndsWith(SecondParagraph, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The start of a range that is moved past its end takes the end along, and the range is empty.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AStartMovedPastTheEndTakesTheEndAlong()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Word);

        var moved = range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, PastTheEnd);

        await Assert.That(moved).IsGreaterThan(0);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End)).IsEqualTo(0);
    }

    /// <summary>The units of a document without text have nothing to expand or to move over.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADocumentWithoutTextHasNoWordsAndNoParagraphsToMoveOver()
    {
        var range = TextOf(HostPages([])).DocumentRange;

        range.ExpandToEnclosingUnit(TextUnit.Word);
        range.ExpandToEnclosingUnit(TextUnit.Paragraph);

        await Assert.That(range.Move(TextUnit.Word, 1)).IsEqualTo(0);
        await Assert.That(range.Move(TextUnit.Word, -1)).IsEqualTo(0);
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1)).IsEqualTo(0);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
    }

    /// <summary>A unit that is asked of a range on one page does not read the other pages of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AUnitReadsOnlyThePagesAroundTheRange()
    {
        var fixture = HostLong();
        var container = ContainerOf(fixture.Viewer);
        var text = TextOf(fixture.Viewer);
        fixture.Viewer.GoToPage(MiddlePage + 1);
        Layout(fixture.Grid);
        var range = text.RangeFromPoint(fixture.Runs[MiddlePage].PointToScreen(new(InsideSecondWord, MiddleOfLine)));
        var before = PagesRead(container);

        range.ExpandToEnclosingUnit(TextUnit.Word);
        _ = range.Move(TextUnit.Word, 1);
        _ = range.Move(TextUnit.Word, -1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Word, 1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, -1);
        range.ExpandToEnclosingUnit(TextUnit.Paragraph);
        var afterWithinThePage = PagesRead(container);
        _ = range.Move(TextUnit.Paragraph, 1);
        _ = range.Move(TextUnit.Paragraph, -1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Paragraph, -1);

        await Assert.That(before).IsLessThan(LongPages);
        await Assert.That(afterWithinThePage).IsEqualTo(before);
        await Assert.That(PagesRead(container)).IsLessThanOrEqualTo(before + NeighbourPages);
    }

    /// <summary>Gets the text of a range after it was expanded to a unit.</summary>
    /// <param name="range">The range, which stays as it is.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The text of the expanded copy.</returns>
    private static string Expanded(ITextRangeProvider range, TextUnit unit)
    {
        var copy = range.Clone();
        copy.ExpandToEnclosingUnit(unit);
        return copy.GetText(-1);
    }

    /// <summary>Reads the number of pages whose text the container has read.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The number of pages.</returns>
    private static int PagesRead(object container) => ((IDictionary)container.GetType().GetField(PagesFieldName, Internal | BindingFlags.Static)!.GetValue(container)!).Count;

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object ContainerOf(DocumentViewer viewer) => viewer.GetType().GetProperty(FixedTextName, Internal)!.GetValue(viewer)!;

    /// <summary>Gets the text pattern of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text provider.</returns>
    private static ITextProvider TextOf(DocumentViewer viewer) => (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(viewer)!.GetPattern(PatternInterface.Text)!;

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(string text, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Hosts the three page document in a viewer and lays it out.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host() => HostPages(
        [Label("AB CD", FirstTop), Label("DE AB", SecondTop), Label("BC DE", ParagraphTop)],
        [Label("CD AB", FirstTop), Label("EA BD", SecondTop)],
        [Label("AB", FirstTop)]);

    /// <summary>Hosts a document of many pages of one paragraph in a viewer and lays it out.</summary>
    /// <returns>The viewer, its host and the first glyph run of each page.</returns>
    private static (DocumentViewer Viewer, Grid Grid, Glyphs[] Runs) HostLong()
    {
        var runs = new Glyphs[LongPages];
        var pages = new UIElement[LongPages][];
        for (var index = 0; index < LongPages; index++)
        {
            runs[index] = Label("AB CD", FirstTop);
            pages[index] = [runs[index], Label("DE AB", SecondTop)];
        }

        var viewer = HostPages(out var grid, pages);
        return (viewer, grid, runs);
    }

    /// <summary>Hosts a document of pages in a viewer and lays it out.</summary>
    /// <param name="pages">The elements of each page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostPages(params UIElement[][] pages) => HostPages(out _, pages);

    /// <summary>Hosts a document of pages in a viewer and lays it out.</summary>
    /// <param name="grid">Receives the host.</param>
    /// <param name="pages">The elements of each page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostPages(out Grid grid, params UIElement[][] pages)
    {
        var document = new FixedDocument();
        foreach (var elements in pages)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            foreach (var element in elements)
            {
                _ = page.Children.Add(element);
            }

            _ = document.Pages.Add(new PageContent { Child = page });
        }

        var viewer = new DocumentViewer { Document = document };
        grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return viewer;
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
}
#endif
