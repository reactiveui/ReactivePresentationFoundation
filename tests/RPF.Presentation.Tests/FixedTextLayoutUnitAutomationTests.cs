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
/// Checks the character, line, page, format and document units, the comparisons and the moves of an end to another range of the UI Automation text pattern
/// of a fixed document, and the keyboard moves of the selection by character, line and document. They work on <c>ITextPointer</c> positions and the text
/// view as WPF's <c>TextRangeAdaptor</c> does: a range expands to the unit that holds its start, a move by character steps over the break between two
/// paragraphs, a line is the text of its glyph runs without the space that joins it to the next line, and a call reads only the pages that it touches. The
/// document has three pages: the first has a paragraph of two lines ("AB CD" and "DE AB") and a paragraph of one line ("BC DE"), the second a paragraph of
/// two lines ("CD AB" and "EA BD") and the third a paragraph of one line ("AB").
/// </summary>
[NotInParallel]
public sealed class FixedTextLayoutUnitAutomationTests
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

    /// <summary>The number of pages next to the page of a range and to the page that it moved to, which a move by page may read.</summary>
    private const int MovedNeighbourPages = 4;

    /// <summary>The number of lines of the document.</summary>
    private const int LinesOfTheDocument = 6;

    /// <summary>A number of lines to move back.</summary>
    private const int BackThreeLines = -3;

    /// <summary>A number of lines to move back.</summary>
    private const int BackTwoLines = -2;

    /// <summary>A number of pages to move back.</summary>
    private const int BackTwoPages = -2;

    /// <summary>A number of characters to move.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The name of the property of a viewer that holds the text container.</summary>
    private const string FixedTextName = "FixedText";

    /// <summary>The name of the field of a container that holds the pages that were read.</summary>
    private const string PagesFieldName = "_pages";

    /// <summary>The binding flags of the internal members that the tests reach.</summary>
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The namespace of the internal types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The text of the first line.</summary>
    private const string FirstLineText = "AB CD";

    /// <summary>The text of the second line.</summary>
    private const string SecondLineText = "DE AB";

    /// <summary>The text of the second line of the second page.</summary>
    private const string SecondPageLineText = "EA BD";

    /// <summary>The name of the movement to the next character.</summary>
    private const string NextCharacter = "NextCharacter";

    /// <summary>The name of the movement to the previous character.</summary>
    private const string PreviousCharacter = "PreviousCharacter";

    /// <summary>The lower line in the overlapping and formatted glyph fixtures.</summary>
    private const string LowerLineText = "BB DD";

    /// <summary>The text of the first paragraph.</summary>
    private const string FirstParagraph = "AB CD DE AB";

    /// <summary>The text of the second paragraph.</summary>
    private const string SecondParagraph = "BC DE";

    /// <summary>The text of the third paragraph.</summary>
    private const string ThirdParagraph = "CD AB EA BD";

    /// <summary>The text of the fourth paragraph.</summary>
    private const string FourthParagraph = "AB";

    /// <summary>The text of the first page.</summary>
    private const string FirstPage = $"{FirstParagraph}\r\n{SecondParagraph}";

    /// <summary>The text of the whole document.</summary>
    private const string WholeText = $"{FirstPage}\r\n{ThirdParagraph}\r\n{FourthParagraph}";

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

    /// <summary>A range expands to the character that holds its start, whatever its length was.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpandingToACharacterGivesTheCharacterOfTheStart()
    {
        var text = TextOf(Host());

        await Assert.That(Expanded(text.DocumentRange, TextUnit.Character)).IsEqualTo("A");
        await Assert.That(Expanded(text.DocumentRange.FindText("CD", false, false), TextUnit.Character)).IsEqualTo("C");
    }

    /// <summary>
    /// The lines of a page that the viewer never showed are told apart, because the page is laid out when its text is read, as WPF's text builder lays out
    /// each page that it reads: without the layout, the glyph runs of the page have no offsets and its two lines become one.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePagesThatTheViewerNeverShowedKeepTheirLines()
    {
        var pages = new UIElement[LongPages][];
        for (var index = 0; index < LongPages - 1; index++)
        {
            pages[index] = [Label(FirstLineText, FirstTop)];
        }

        pages[LongPages - 1] = [Label(SecondPageLineText, FirstTop), Label(SecondParagraph, SecondTop)];
        var viewer = HostPages(pages);
        var text = TextOf(viewer);
        var shown = new List<int>();
        foreach (var view in viewer.PageViews)
        {
            shown.Add(view.PageNumber);
        }

        await Assert.That(shown).DoesNotContain(LongPages - 1);
        await Assert.That(Expanded(text.DocumentRange.FindText(SecondPageLineText, false, false), TextUnit.Line)).IsEqualTo(SecondPageLineText);
        await Assert.That(Expanded(text.DocumentRange.FindText(SecondParagraph, false, false), TextUnit.Line)).IsEqualTo(SecondParagraph);
    }

    /// <summary>A range expands to the line that holds its start: the text of the glyph runs of the line, without the space that joins it to the next line.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpandingToALineGivesTheGlyphRunsOfTheLine()
    {
        var text = TextOf(Host());

        await Assert.That(Expanded(text.DocumentRange, TextUnit.Line)).IsEqualTo(FirstLineText);
        await Assert.That(Expanded(text.DocumentRange.FindText("CD", false, false), TextUnit.Line)).IsEqualTo(FirstLineText);
        await Assert.That(Expanded(text.DocumentRange.FindText(SecondLineText, false, false), TextUnit.Line)).IsEqualTo(SecondLineText);
        await Assert.That(Expanded(text.DocumentRange.FindText("BC", false, false), TextUnit.Line)).IsEqualTo(SecondParagraph);
    }

    /// <summary>Moving by character steps over the break between two paragraphs as a character of its own, as the insertion positions of the text do.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingByCharactersStepsOverTheParagraphBreak()
    {
        var range = TextOf(Host()).DocumentRange.FindText("BC", false, false);
        range.ExpandToEnclosingUnit(TextUnit.Character);
        await Assert.That(range.GetText(-1)).IsEqualTo("B");

        await Assert.That(range.Move(TextUnit.Character, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1).Trim()).IsEqualTo(string.Empty);
        await Assert.That(range.Move(TextUnit.Character, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("B");
        await Assert.That(range.Move(TextUnit.Character, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("A");
        await Assert.That(range.Move(TextUnit.Character, TwoCharacters + 1)).IsEqualTo(TwoCharacters + 1);
        await Assert.That(range.GetText(-1)).IsEqualTo("B");
        await Assert.That(range.Move(TextUnit.Character, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("C");
    }

    /// <summary>Moving by line goes from line to line over the ends of the pages, and stops at the last line.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingByLinesCrossesThePages()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Line);
        var lines = new List<string> { range.GetText(-1) };

        for (var step = 1; step < LinesOfTheDocument; step++)
        {
            await Assert.That(range.Move(TextUnit.Line, 1)).IsEqualTo(1);
            lines.Add(range.GetText(-1));
        }

        await Assert.That(string.Join("|", lines)).IsEqualTo("AB CD|DE AB|BC DE|CD AB|EA BD|AB");
        await Assert.That(range.Move(TextUnit.Line, 1)).IsEqualTo(0);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);
        await Assert.That(range.Move(TextUnit.Line, BackThreeLines)).IsEqualTo(BackThreeLines);
        await Assert.That(range.GetText(-1)).IsEqualTo(SecondParagraph);
    }

    /// <summary>An end of a range moves by lines and characters; an end that moved by lines goes to the end of the line that it reached.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EndpointsMoveByLinesAndCharacters()
    {
        var range = TextOf(Host()).DocumentRange.FindText("CD", false, false);

        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Line, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("CD DE AB");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Line, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("CD DE AB\r\nBC DE");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo(" CD DE AB\r\nBC DE");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Line, BackTwoLines)).IsEqualTo(BackTwoLines);
        await Assert.That(range.GetText(-1)).IsEqualTo(" CD");
    }

    /// <summary>
    /// A range expands to the page that holds its start and moves from page to page. From the last page the start snaps to the end of the page before the
    /// move fails, which counts as a unit and leaves the range on that page, as in WPF.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePageUnitIsTheTextOfAPage()
    {
        var range = TextOf(Host()).DocumentRange;
        range.ExpandToEnclosingUnit(TextUnit.Page);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstPage);

        await Assert.That(range.Move(TextUnit.Page, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(ThirdParagraph);
        await Assert.That(range.Move(TextUnit.Page, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);
        await Assert.That(range.Move(TextUnit.Page, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FourthParagraph);
        await Assert.That(range.Move(TextUnit.Page, BackTwoPages)).IsEqualTo(BackTwoPages);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstPage);
    }

    /// <summary>A later run with a large baseline must not intercept hits on earlier lines.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangeFromPointUsesTheGlyphBaselineInsideOverlappingLayoutBoxes()
    {
        var first = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = FirstLineText, FontRenderingEmSize = Em, Fill = Brushes.Black, OriginX = Left, OriginY = FirstTop + Em };
        var last = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = LowerLineText, FontRenderingEmSize = Em, Fill = Brushes.Black, OriginX = Left, OriginY = ParagraphTop + Em };
        var text = TextOf(HostPages([first, last]));
        var range = text.RangeFromPoint(first.PointToScreen(new(Left + 1, FirstTop + MiddleOfLine)));
        range.ExpandToEnclosingUnit(TextUnit.Character);
        await Assert.That(range.GetText(-1)).IsEqualTo("A");
    }

    /// <summary>Only literal line feeds in the underlying glyph text participate in automation searches.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AutomationSearchDistinguishesLiteralAndStructuralLineBreaks()
    {
        var text = TextOf(HostPages([Label("AB", FirstTop), Label("AB\nAC", ParagraphTop)]));
        var range = text.DocumentRange;
        await Assert.That(range.GetText(-1)).IsEqualTo("AB\r\nAB\nAC");
        await Assert.That(range.FindText("B\r\nA", false, false)).IsNull();
        await Assert.That(range.FindText("B\nA", false, false).GetText(-1)).IsEqualTo("B\nA");
    }

    /// <summary>A range expands to the run of equal formatting that holds its start: a glyph run of another colour is a unit of its own.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheFormatUnitIsARunOfEqualFormatting()
    {
        var text = TextOf(HostPages([Label(FirstLineText, FirstTop), Label("EA", SecondTop, Brushes.Blue), Label(LowerLineText, ParagraphTop)]));
        var range = text.DocumentRange;

        range.ExpandToEnclosingUnit(TextUnit.Format);
        await Assert.That(range.GetText(-1)).IsEqualTo("AB CD ");
        await Assert.That(range.Move(TextUnit.Format, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("EA\r\n");
        await Assert.That(range.Move(TextUnit.Format, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(LowerLineText);
        await Assert.That(range.Move(TextUnit.Format, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("EA\r\n");
    }

    /// <summary>The document unit is the whole text, a range does not move by it, and an end moves to the edge of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheDocumentUnitIsTheWholeText()
    {
        var text = TextOf(Host());
        var range = text.DocumentRange.FindText("EA", false, false);

        await Assert.That(Expanded(range, TextUnit.Document)).IsEqualTo(WholeText);
        await Assert.That(range.Clone().Move(TextUnit.Document, 1)).IsEqualTo(0);

        var end = range.Clone();
        await Assert.That(end.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Document, 1)).IsEqualTo(1);
        await Assert.That(end.GetText(-1)).IsEqualTo("EA BD\r\nAB");
        await Assert.That(end.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Document, 1)).IsEqualTo(0);
    }

    /// <summary>Ranges are compared by their ends at insertion positions, so a range of the whole container equals the document range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesCompareByTheirNormalizedEnds()
    {
        var text = TextOf(Host());
        var document = text.DocumentRange;
        var whole = document.FindText("EA", false, false);
        whole.ExpandToEnclosingUnit(TextUnit.Document);
        var first = document.FindText("AB", false, false);
        var second = document.FindText("CD", false, false);

        await Assert.That(whole.Compare(document)).IsTrue();
        await Assert.That(whole.CompareEndpoints(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
        await Assert.That(whole.CompareEndpoints(TextPatternRangeEndpoint.End, document, TextPatternRangeEndpoint.End)).IsEqualTo(0);
        await Assert.That(first.Compare(second)).IsFalse();
        await Assert.That(first.CompareEndpoints(TextPatternRangeEndpoint.End, second, TextPatternRangeEndpoint.Start)).IsLessThan(0);
        await Assert.That(second.CompareEndpoints(TextPatternRangeEndpoint.Start, first, TextPatternRangeEndpoint.End)).IsGreaterThan(0);
    }

    /// <summary>An end moves to an end of another range, and the other end follows when the range would turn around.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnEndMovesToTheEndOfAnotherRange()
    {
        var document = TextOf(Host()).DocumentRange;
        var range = document.FindText("AB", false, false);
        var target = document.FindText("DE", false, false);

        range.MoveEndpointByRange(TextPatternRangeEndpoint.End, target, TextPatternRangeEndpoint.End);
        await Assert.That(range.GetText(-1)).IsEqualTo("AB CD DE");

        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, document.FindText("BC", false, false), TextPatternRangeEndpoint.Start);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End)).IsEqualTo(0);

        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start);
        await Assert.That(range.GetText(-1)).IsEqualTo($"{FirstParagraph}\r\n");
    }

    /// <summary>
    /// The units, comparisons and bounding rectangles asked of a range on one page read that page and at most the pages next to it, not the whole document: a
    /// formatting run ends at the start of the text that follows, which can be on the next page, and a position at the edge of a page looks at its neighbour.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LayoutUnitsReadOnlyThePagesAroundTheRange()
    {
        var fixture = HostLong();
        var container = ContainerOf(fixture.Viewer);
        var text = TextOf(fixture.Viewer);
        fixture.Viewer.GoToPage(MiddlePage + 1);
        Layout(fixture.Grid);
        var range = text.RangeFromPoint(fixture.Runs[MiddlePage].PointToScreen(new(InsideSecondWord, MiddleOfLine)));
        var other = range.Clone();
        var before = PagesRead(container);

        range.ExpandToEnclosingUnit(TextUnit.Character);
        _ = range.Move(TextUnit.Character, 1);
        _ = range.Move(TextUnit.Character, -1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, 1);
        range.ExpandToEnclosingUnit(TextUnit.Line);
        range.ExpandToEnclosingUnit(TextUnit.Format);
        range.ExpandToEnclosingUnit(TextUnit.Page);
        _ = range.Compare(other);
        _ = range.CompareEndpoints(TextPatternRangeEndpoint.Start, other, TextPatternRangeEndpoint.End);
        range.MoveEndpointByRange(TextPatternRangeEndpoint.End, other, TextPatternRangeEndpoint.End);
        _ = range.GetBoundingRectangles();
        var afterWithinThePage = PagesRead(container);
        _ = range.Move(TextUnit.Line, 1);
        _ = range.Move(TextUnit.Line, -1);
        _ = range.Move(TextUnit.Page, 1);
        _ = range.Move(TextUnit.Page, -1);

        await Assert.That(before).IsLessThan(LongPages);
        await Assert.That(afterWithinThePage).IsLessThanOrEqualTo(before + NeighbourPages);
        await Assert.That(PagesRead(container)).IsLessThanOrEqualTo(before + MovedNeighbourPages);
    }

    /// <summary>The keyboard moves of the selection by character, line and document read only the pages that they pass, not the whole document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeyboardMovesReadOnlyThePagesTheyPass()
    {
        var fixture = HostLong();
        var container = ContainerOf(fixture.Viewer);
        var text = TextOf(fixture.Viewer);
        fixture.Viewer.GoToPage(MiddlePage + 1);
        Layout(fixture.Grid);
        var range = text.RangeFromPoint(fixture.Runs[MiddlePage].PointToScreen(new(InsideSecondWord, MiddleOfLine)));
        range.ExpandToEnclosingUnit(TextUnit.Word);
        var position = Read(range, "_start");
        var before = PagesRead(container);

        _ = MoveBy(container, position, NextCharacter);
        _ = MoveBy(container, position, PreviousCharacter);
        _ = MoveBy(container, position, "LineStart");
        _ = MoveBy(container, position, "LineEnd");
        var afterWithinThePage = PagesRead(container);
        _ = MoveBy(container, position, "NextLine");
        _ = MoveBy(container, position, "PreviousLine");
        var afterLines = PagesRead(container);
        _ = MoveBy(container, position, "DocumentStart");
        _ = MoveBy(container, position, "DocumentEnd");

        await Assert.That(before).IsLessThan(LongPages);
        await Assert.That(afterWithinThePage).IsEqualTo(before);
        await Assert.That(afterLines).IsLessThanOrEqualTo(before + NeighbourPages);
        await Assert.That(PagesRead(container)).IsLessThanOrEqualTo(afterLines + NeighbourPages);
    }

    /// <summary>The keyboard moves by character step over each insertion position: a move at the end of a paragraph stops there before it enters the next one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeyboardMovesByCharacterStopAtTheEndOfAParagraph()
    {
        var viewer = Host();
        var container = ContainerOf(viewer);
        var range = TextOf(viewer).DocumentRange.FindText(SecondLineText, false, false);
        var paragraphEnd = Read(range, "_end");

        var beforeTheLast = MoveBy(container, paragraphEnd, PreviousCharacter);
        var forward = MoveBy(container, beforeTheLast, NextCharacter);
        var nextStart = MoveBy(container, paragraphEnd, NextCharacter);
        var back = MoveBy(container, nextStart, PreviousCharacter);

        await Assert.That(Around(beforeTheLast)).IsEqualTo("AB CD DE A|B");
        await Assert.That(Around(forward)).IsEqualTo($"{FirstParagraph}|");
        await Assert.That(Around(nextStart)).IsEqualTo($"|{SecondParagraph}");
        await Assert.That(Around(back)).IsEqualTo($"{FirstParagraph}|");
        await Assert.That(Around(MoveBy(container, nextStart, "DocumentStart"))).IsEqualTo($"|{FirstParagraph}");
        await Assert.That(Around(MoveBy(container, nextStart, "DocumentEnd"))).IsEqualTo($"{FourthParagraph}|");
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

    /// <summary>Gives the text of the run around a position with a marker where the position is.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text before the position in its run, the marker and the text after it.</returns>
    private static string Around(object position) =>
        $"{(string)Call(position, "GetTextInRun", LogicalDirection.Backward)!}|{(string)Call(position, "GetTextInRun", LogicalDirection.Forward)!}";

    /// <summary>Moves a position as a keyboard selection command does.</summary>
    /// <param name="container">The container.</param>
    /// <param name="position">The position.</param>
    /// <param name="movement">The name of the movement.</param>
    /// <returns>The new position.</returns>
    private static object MoveBy(object container, object position, string movement)
    {
        var pointer = FrameworkType("ITextPointer");
        var movementType = FrameworkType("FixedTextMovement");
        var method = container.GetType().GetMethod("Move", Internal, [pointer, movementType])!;
        return method.Invoke(container, [position, Enum.Parse(movementType, movement)])!;
    }

    /// <summary>Calls a method of the internal position interface.</summary>
    /// <param name="instance">The position.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="direction">The direction argument.</param>
    /// <returns>The result.</returns>
    private static object? Call(object instance, string name, LogicalDirection direction) =>
        FrameworkType("ITextPointer").GetMethod(name, Internal, [typeof(LogicalDirection)])!.Invoke(instance, [direction]);

    /// <summary>Reads a field of an internal object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the field.</param>
    /// <returns>The value.</returns>
    private static object Read(object instance, string name) => instance.GetType().GetField(name, Internal)!.GetValue(instance)!;

    /// <summary>Finds an internal type of the text object model.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(DocumentsNamespace + name, true)!;

    /// <summary>Reads the number of pages whose text the container has read.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The number of pages.</returns>
    private static int PagesRead(object container) => ((IDictionary)container.GetType().GetField(PagesFieldName, Internal)!.GetValue(container)!).Count;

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
    /// <param name="fill">The brush of the text, or null for black.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(string text, double top, Brush? fill = null)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = fill ?? Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Hosts the three page document in a viewer and lays it out.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host() => HostPages(
        [Label(FirstLineText, FirstTop), Label(SecondLineText, SecondTop), Label("BC DE", ParagraphTop)],
        [Label("CD AB", FirstTop), Label(SecondPageLineText, SecondTop)],
        [Label("AB", FirstTop)]);

    /// <summary>Hosts a document of many pages of one paragraph in a viewer and lays it out.</summary>
    /// <returns>The viewer, its host and the first glyph run of each page.</returns>
    private static (DocumentViewer Viewer, Grid Grid, Glyphs[] Runs) HostLong()
    {
        var runs = new Glyphs[LongPages];
        var pages = new UIElement[LongPages][];
        for (var index = 0; index < LongPages; index++)
        {
            runs[index] = Label(FirstLineText, FirstTop);
            pages[index] = [runs[index], Label(SecondLineText, SecondTop)];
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
