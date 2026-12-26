// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the units of text that a fixed document and a document sequence give through <c>ITextView</c> and <c>ITextPointer</c>: the caret unit and backspace
/// unit positions across runs, pages and documents, the word, line and paragraph moves and ranges across documents, searches within runs, ranges spanning pages and
/// documents, and a mouse drag that crosses a document boundary. The sequence has three documents of two pages, each page with one line of three letters.
/// </summary>
[NotInParallel]
public sealed class FixedSequenceUnitTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 100;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 1000;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the line.</summary>
    private const double Left = 10;

    /// <summary>The top of the line.</summary>
    private const double Top = 10;

    /// <summary>The advance of one character in device independent pixels.</summary>
    private const double CharacterWidth = 6;

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of characters of a page of the fixture.</summary>
    private const int Length = 3;

    /// <summary>The offset of the second character of a page.</summary>
    private const int SecondOffset = 1;

    /// <summary>The offset of the third character of a page.</summary>
    private const int ThirdOffset = 2;

    /// <summary>The index of the first page of the second document.</summary>
    private const int FirstPageOfSecondDocument = 2;

    /// <summary>The index of the second page of the second document.</summary>
    private const int SecondPageOfSecondDocument = 3;

    /// <summary>The index of the first page of the third document.</summary>
    private const int FirstPageOfThirdDocument = 4;

    /// <summary>The index of the last page of the sequence.</summary>
    private const int LastPage = 5;

    /// <summary>The number of the second page of the first document, counted from one.</summary>
    private const int SecondPageNumber = 2;

    /// <summary>The number of the first page of the second document, counted from one.</summary>
    private const int ThirdPageNumber = 3;

    /// <summary>The binding flags of the members that the tests reach.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The namespace of the internal types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the interface of the views.</summary>
    private const string ViewInterface = "ITextView";

    /// <summary>The name of the interface of the text container.</summary>
    private const string ContainerInterface = "ITextContainer";

    /// <summary>The name of the method that gives the word range of a position.</summary>
    private const string WordRangeMethod = "GetWordRange";

    /// <summary>The name of the type of a range of fixed text.</summary>
    private const string RangeType = "FixedTextRange";

    /// <summary>The name of the method that gives the next caret unit position.</summary>
    private const string NextCaretUnit = "GetNextCaretUnitPosition";

    /// <summary>The name of the method that gives the position that a backspace leads to.</summary>
    private const string BackspaceUnit = "GetBackspaceCaretUnitPosition";

    /// <summary>The name of the method that gives the range of a line.</summary>
    private const string LineRangeMethod = "GetLineRange";

    /// <summary>The name of the method that gives the text of a run next to a position.</summary>
    private const string TextInRunMethod = "GetTextInRun";

    /// <summary>The name of the method that creates a position of a place.</summary>
    private const string CreateFrozenMethod = "CreateFrozenPointer";

    /// <summary>The name of the method that gives the text of a range.</summary>
    private const string GetTextMethod = "GetText";

    /// <summary>The name of the property that holds the selection.</summary>
    private const string SelectionName = "Selection";

    /// <summary>The name of the property that holds the start of a range.</summary>
    private const string StartName = "Start";

    /// <summary>The name of the property that holds the end of a range.</summary>
    private const string EndName = "End";

    /// <summary>The text of all documents.</summary>
    private const string AllText = "ABA\nBAB\nCDC\nDCD\nEAE\nEBE";

    /// <summary>The text of the first page of the first document.</summary>
    private const string AbaText = "ABA";

    /// <summary>The text of the second page of the first document.</summary>
    private const string BabText = "BAB";

    /// <summary>The text of the first page of the second document.</summary>
    private const string CdcText = "CDC";

    /// <summary>The text of the second page of the second document.</summary>
    private const string DcdText = "DCD";

    /// <summary>The text of the first page of the third document.</summary>
    private const string EaeText = "EAE";

    /// <summary>The text of the second page of the third document.</summary>
    private const string EbeText = "EBE";

    /// <summary>The text of each page of each document.</summary>
    private static readonly string[][] PageTexts = [[AbaText, BabText], [CdcText, DcdText], [EaeText, EbeText]];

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

    /// <summary>The next caret unit steps over one character, and over the end of a page into the next page of the same document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextCaretUnitStepsOverCharactersAndPages()
    {
        var fixture = Host();
        var view = ContainerView(fixture);

        var inRun = Call(view, ViewInterface, NextCaretUnit, Place(fixture, 0, SecondOffset), LogicalDirection.Forward)!;
        var overPage = Call(view, ViewInterface, NextCaretUnit, Place(fixture, 0, Length), LogicalDirection.Forward)!;

        await Assert.That(ReferenceOf(inRun)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextAfter(inRun)).IsEqualTo("A");
        await Assert.That(TextBefore(inRun)).IsEqualTo("AB");
        await Assert.That(ReferenceOf(overPage)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextAfter(overPage)).IsEqualTo(BabText);
    }

    /// <summary>The next caret unit after the last character of a document is the start of the next document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextCaretUnitCrossesTheDocumentBoundary()
    {
        var fixture = Host();
        var view = ContainerView(fixture);

        var next = Call(view, ViewInterface, NextCaretUnit, Place(fixture, 1, Length), LogicalDirection.Forward)!;

        await Assert.That(ReferenceOf(next)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(next)).IsEqualTo(CdcText);
        await Assert.That(TextBefore(next)).IsEqualTo(string.Empty);
    }

    /// <summary>The previous caret unit before the first character of a document is the end of the previous document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePreviousCaretUnitCrossesTheDocumentBoundary()
    {
        var fixture = Host();
        var view = ContainerView(fixture);

        var previous = Call(view, ViewInterface, NextCaretUnit, Place(fixture, FirstPageOfSecondDocument, 0), LogicalDirection.Backward)!;

        await Assert.That(ReferenceOf(previous)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextBefore(previous)).IsEqualTo(BabText);
        await Assert.That(TextAfter(previous)).IsEqualTo(string.Empty);
    }

    /// <summary>The caret units stop at the first and the last position of the sequence.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheCaretUnitsStopAtTheEdgesOfTheSequence()
    {
        var fixture = Host();
        var view = ContainerView(fixture);
        var last = Place(fixture, LastPage, Length);
        var first = Place(fixture, 0, 0);

        var forward = Call(view, ViewInterface, NextCaretUnit, last, LogicalDirection.Forward)!;
        var backward = Call(view, ViewInterface, NextCaretUnit, first, LogicalDirection.Backward)!;
        var backspace = Call(view, ViewInterface, BackspaceUnit, first)!;

        await Assert.That(Offset(fixture, forward)).IsEqualTo(Offset(fixture, last));
        await Assert.That(Offset(fixture, backward)).IsEqualTo(Offset(fixture, first));
        await Assert.That(Offset(fixture, backspace)).IsEqualTo(Offset(fixture, first));
    }

    /// <summary>The position that a backspace leads to is the previous caret unit inside a run and over the end of a page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheBackspaceUnitIsThePreviousCaretUnit()
    {
        var fixture = Host();
        var view = ContainerView(fixture);

        var inRun = Call(view, ViewInterface, BackspaceUnit, Place(fixture, 0, ThirdOffset))!;
        var overPage = Call(view, ViewInterface, BackspaceUnit, Place(fixture, 1, 0))!;

        await Assert.That(TextBefore(inRun)).IsEqualTo("A");
        await Assert.That(TextAfter(inRun)).IsEqualTo("BA");
        await Assert.That(ReferenceOf(overPage)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextBefore(overPage)).IsEqualTo(AbaText);
    }

    /// <summary>The position that a backspace leads to after the first character of a document is the end of the previous document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheBackspaceUnitCrossesTheDocumentBoundary()
    {
        var fixture = Host();
        var view = ContainerView(fixture);

        var previous = Call(view, ViewInterface, BackspaceUnit, Place(fixture, FirstPageOfThirdDocument, 0))!;

        await Assert.That(ReferenceOf(previous)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextBefore(previous)).IsEqualTo(DcdText);
    }

    /// <summary>A backspace follows the caret stops of the glyph run: a character that is not a caret stop is deleted together with the one before it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheBackspaceUnitFollowsTheCaretStops()
    {
        var fixture = Host(PageTexts, "A");
        var view = ContainerView(fixture);

        var fromEnd = Call(view, ViewInterface, BackspaceUnit, Place(fixture, 0, Length))!;
        var fromThird = Call(view, ViewInterface, BackspaceUnit, Place(fixture, 0, ThirdOffset))!;

        await Assert.That(TextBefore(fromEnd)).IsEqualTo("AB");
        await Assert.That(TextBefore(fromThird)).IsEqualTo(string.Empty);
    }

    /// <summary>The text view of a page of the sequence takes the caret units over the end of its document and gives the backspace position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePageViewOfTheSequenceGivesCaretAndBackspaceUnitsAcrossDocuments()
    {
        var fixture = Host();
        fixture.Viewer.GoToPage(SecondPageNumber);
        Layout(fixture.Grid);
        var view = PageView(fixture);

        var next = Call(view, ViewInterface, NextCaretUnit, Place(fixture, 1, Length), LogicalDirection.Forward)!;
        var backspace = Call(view, ViewInterface, BackspaceUnit, Place(fixture, 1, SecondOffset))!;

        await Assert.That(ReferenceOf(next)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(next)).IsEqualTo(CdcText);
        await Assert.That(TextBefore(backspace)).IsEqualTo(string.Empty);
        await Assert.That(TextAfter(backspace)).IsEqualTo(BabText);
    }

    /// <summary>The text view of a fixed document gives the backspace position, over the end of a page too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewOfASingleDocumentGivesTheBackspaceUnit()
    {
        var document = Document([AbaText, BabText], out _, out _);
        var viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        var text = TextOf(viewer);
        var view = ((IServiceProvider)document).GetService(FrameworkType(ContainerInterface)) is { } container
            ? FrameworkType(ContainerInterface).GetProperty("TextView")!.GetValue(container)!
            : throw new InvalidOperationException("no container");

        var inRun = Call(view, ViewInterface, BackspaceUnit, Place(text, 0, ThirdOffset))!;
        var overPage = Call(view, ViewInterface, BackspaceUnit, Place(text, 1, 0))!;

        await Assert.That(TextBefore(inRun)).IsEqualTo("A");
        await Assert.That(TextBefore(overPage)).IsEqualTo(AbaText);
    }

    /// <summary>The line range of a position of a later document is the line of that document, and the word and paragraph ranges stay inside their document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheLineWordAndParagraphRangesStayInsideTheirDocument()
    {
        var fixture = Host();
        var view = ContainerView(fixture);
        var container = TextOf(fixture.Viewer);

        var line = Call(view, ViewInterface, LineRangeMethod, Place(fixture, FirstPageOfSecondDocument, SecondOffset))!;
        var wordEnd = Invoke(container, WordRangeMethod, Place(fixture, 1, ThirdOffset))!;
        var paragraph = Invoke(container, "GetParagraphRange", Place(fixture, FirstPageOfSecondDocument, 0))!;

        await Assert.That(ReferenceOf(Read(line, StartName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(ReferenceOf(Read(line, EndName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextBetween(container, Read(line, StartName), Read(line, EndName))).IsEqualTo(CdcText);
        await Assert.That(TextBetween(container, Read(wordEnd, StartName), Read(wordEnd, EndName))).IsEqualTo(BabText);
        await Assert.That(TextBetween(container, Read(paragraph, StartName), Read(paragraph, EndName))).IsEqualTo(CdcText);
    }

    /// <summary>The moves by word, line and paragraph carry a position over the end of a document into the next one, and back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheMovesByWordLineAndParagraphCrossTheDocumentBoundary()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);

        var nextParagraph = Move(container, Place(fixture, 1, SecondOffset), "NextParagraph");
        await Assert.That(ReferenceOf(nextParagraph)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(nextParagraph)).IsEqualTo(CdcText);

        // As in WPF, a move by word stops at the end of the paragraph before it enters the next one.
        var endOfWord = Move(container, Place(fixture, 1, SecondOffset), "NextWord");
        await Assert.That(ReferenceOf(endOfWord)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextBefore(endOfWord)).IsEqualTo(BabText);
        var nextWord = Move(container, endOfWord, "NextWord");
        await Assert.That(ReferenceOf(nextWord)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(nextWord)).IsEqualTo(CdcText);

        // As the multi page text view of WPF does (GetPositionAtPageBoundary), a move into a page of one line lands at the start of that page.
        var down = Move(container, Place(fixture, 1, SecondOffset), "NextLine");
        await Assert.That(ReferenceOf(down)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(down)).IsEqualTo(CdcText);

        var previousParagraph = Move(container, Place(fixture, FirstPageOfSecondDocument, 0), "PreviousParagraph");
        await Assert.That(ReferenceOf(previousParagraph)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextAfter(previousParagraph)).IsEqualTo(BabText);

        var previousWord = Move(container, Place(fixture, FirstPageOfSecondDocument, 0), "PreviousWord");
        await Assert.That(ReferenceOf(previousWord)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextBefore(previousWord)).IsEqualTo(BabText);

        var up = Move(container, Place(fixture, FirstPageOfSecondDocument, SecondOffset), "PreviousLine");
        await Assert.That(ReferenceOf(up)).IsSameReferenceAs(fixture.Sequence.References[0]);
    }

    /// <summary>The word boundaries over positions are at the edges of a run, and a position that is not inside a word is a boundary only on the side of its text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordBoundariesAreAtTheEdgesOfARun()
    {
        var fixture = Host();

        await Assert.That(IsAtWordBoundary(Place(fixture, 1, 0), LogicalDirection.Forward)).IsTrue();
        await Assert.That(IsAtWordBoundary(Place(fixture, 1, SecondOffset), LogicalDirection.Forward)).IsFalse();
        await Assert.That(IsAtWordBoundary(Place(fixture, 1, SecondOffset), LogicalDirection.Backward)).IsFalse();
        await Assert.That(IsAtWordBoundary(Place(fixture, 1, Length), LogicalDirection.Backward)).IsTrue();
    }

    /// <summary>The word range of a position is the word of its document, and at the end of a document it is empty: it never takes the text of the next document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordRangeOfAPositionStaysInsideItsDocument()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);

        var inLast = WordRange(Place(fixture, 1, SecondOffset));
        var atEnd = WordRange(Place(fixture, 1, Length));
        var inNext = WordRange(Place(fixture, FirstPageOfSecondDocument, ThirdOffset));

        await Assert.That(TextBetween(container, Read(inLast, StartName), Read(inLast, EndName))).IsEqualTo(BabText);
        await Assert.That(ReferenceOf(Read(inLast, EndName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(TextBetween(container, Read(atEnd, StartName), Read(atEnd, EndName))).IsEqualTo(string.Empty);
        await Assert.That(ReferenceOf(Read(inNext, StartName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextBetween(container, Read(inNext, StartName), Read(inNext, EndName))).IsEqualTo(CdcText);
    }

    /// <summary>The word ranges over positions give the words that the place layer of the container gives, for every character of every page of every document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordRangesOverPositionsAgreeWithThePlaceLayer()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);

        for (var page = 0; page <= LastPage; page++)
        {
            for (var offset = 0; offset < Length; offset++)
            {
                var place = Place(fixture, page, offset);
                var byPosition = WordRange(place);
                var byPlace = Invoke(container, WordRangeMethod, place)!;

                await Assert.That(TextBetween(container, Read(byPosition, StartName), Read(byPosition, EndName))).IsEqualTo(TextBetween(container, Read(byPlace, StartName), Read(byPlace, EndName)));
                await Assert.That(ReferenceOf(Read(byPosition, StartName))).IsSameReferenceAs(ReferenceOf(Read(byPlace, StartName)));
            }
        }
    }

    /// <summary>A move to the next word boundary stops at the end of the paragraph, and the next one goes on into the next document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextWordBoundaryCrossesTheDocumentBoundaryInTwoSteps()
    {
        var fixture = Host();
        var pointer = Call(Place(fixture, 1, SecondOffset), PointerInterface, "CreatePointer")!;

        var first = (bool)StaticCall("MoveToNextWordBoundary", pointer, LogicalDirection.Forward)!;
        var atEnd = TextBefore(pointer);
        var second = (bool)StaticCall("MoveToNextWordBoundary", pointer, LogicalDirection.Forward)!;

        await Assert.That(first).IsTrue();
        await Assert.That(atEnd).IsEqualTo(BabText);
        await Assert.That(second).IsTrue();
        await Assert.That(ReferenceOf(pointer)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextAfter(pointer)).IsEqualTo(CdcText);
    }

    /// <summary>A move to the line boundary puts a position at the start of its line, and the line wraps at that position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheLineBoundaryOfAPositionIsTheStartOfItsLine()
    {
        var fixture = Host();
        var pointer = Call(Place(fixture, FirstPageOfSecondDocument, SecondOffset), PointerInterface, "CreatePointer")!;
        var view = ContainerView(fixture);

        var wrappedBefore = (bool)StaticCall("IsAtLineWrappingPosition", pointer, view)!;
        var moved = Call(pointer, PointerInterface, "MoveToLineBoundary", 0);
        var wrappedAfter = (bool)StaticCall("IsAtLineWrappingPosition", pointer, view)!;

        await Assert.That(wrappedBefore).IsFalse();
        await Assert.That(moved).IsEqualTo(0);
        await Assert.That(ReferenceOf(pointer)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextBefore(pointer)).IsEqualTo(string.Empty);
        await Assert.That(TextAfter(pointer)).IsEqualTo(CdcText);
        await Assert.That(wrappedAfter).IsTrue();
    }

    /// <summary>A search finds a match that spans two glyph runs of one paragraph), as the text of the flow joins them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFindMatchSpansTwoRunsOfOneParagraph()
    {
        var fixture = Host([["AB"], [CdcText]], null, "CD");
        var text = PatternOf(fixture.Viewer);

        var whole = text.DocumentRange.GetText(-1);
        var found = text.DocumentRange.FindText("BC", false, true);

        await Assert.That(whole).IsEqualTo("ABCD\r\nCDC");
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.GetText(-1)).IsEqualTo("BC");
    }

    /// <summary>A search does not match across a paragraph break unless the pattern holds the line break.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFindMatchDoesNotSpanAParagraphBreakWithoutTheLineBreak()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);

        await Assert.That(text.DocumentRange.FindText("BC", false, true)).IsNull();
        await Assert.That(text.DocumentRange.FindText("BAB", false, true)!.GetText(-1)).IsEqualTo(BabText);
    }

    /// <summary>A range spans two pages of a document, but a search cannot match the page break.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SearchAndRangeAcrossTwoPagesOfADocument()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);

        await Assert.That(text.DocumentRange.FindText("A\nB", false, true)).IsNull();
        var found = text.DocumentRange.FindText(AbaText, false, true);
        _ = found.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, AbaText.Length - 1);
        var next = text.DocumentRange.FindText(BabText, false, true);
        _ = next.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, 1 - BabText.Length);
        found.MoveEndpointByRange(TextPatternRangeEndpoint.End, next, TextPatternRangeEndpoint.End);

        await Assert.That(found).IsNotNull();
        await Assert.That(found!.GetText(-1)).IsEqualTo("A\r\nB");
        await Assert.That(ReferenceOf(RangeStart(found))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(RangeEnd(found))).IsSameReferenceAs(fixture.Sequence.References[0]);
    }

    /// <summary>Search treats document breaks as boundaries while selection spans the documents.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SearchAndRangeAcrossTwoDocuments()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);

        await Assert.That(text.DocumentRange.FindText("B\nC", false, true)).IsNull();
        await Assert.That(text.DocumentRange.FindText("D\nE", true, true)).IsNull();
        var forward = text.DocumentRange.FindText(BabText, false, true);
        _ = forward.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, BabText.Length - 1);
        forward.MoveEndpointByRange(TextPatternRangeEndpoint.End, text.DocumentRange.FindText("C", false, true), TextPatternRangeEndpoint.End);
        var backward = text.DocumentRange.FindText("E", false, true);
        backward.MoveEndpointByRange(TextPatternRangeEndpoint.Start, text.DocumentRange.FindText("D", true, true), TextPatternRangeEndpoint.Start);

        await Assert.That(forward).IsNotNull();
        await Assert.That(forward!.GetText(-1)).IsEqualTo("B\r\nC");
        await Assert.That(ReferenceOf(RangeStart(forward))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(RangeEnd(forward))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(backward).IsNotNull();
        await Assert.That(backward!.GetText(-1)).IsEqualTo("D\r\nE");
        await Assert.That(ReferenceOf(RangeStart(backward))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(ReferenceOf(RangeEnd(backward))).IsSameReferenceAs(fixture.Sequence.References[2]);
        forward.Select();
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("B\nC");
    }

    /// <summary>A drag that starts on a page of one document and ends, after the viewer moved to the next page, on a page of the next document selects across the boundary.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADragThatChangesThePageCrossesTheDocumentBoundary()
    {
        var fixture = Host();
        fixture.Viewer.GoToPage(SecondPageNumber);
        Layout(fixture.Grid);
        var start = fixture.Runs[0][1]!.TranslatePoint(new(CharacterWidth + 1, MiddleOfLine), fixture.Viewer);
        fixture.Viewer.DispatchPointerMoved(start);
        fixture.Viewer.DispatchPointerPressed(start);
        fixture.Viewer.GoToPage(ThirdPageNumber);
        Layout(fixture.Grid);
        var end = fixture.Runs[1][0]!.TranslatePoint(new((ThirdOffset * CharacterWidth) + 1, MiddleOfLine), fixture.Viewer);
        fixture.Viewer.DispatchPointerMoved(end);
        fixture.Viewer.DispatchPointerReleased(end);

        var selection = Read(TextOf(fixture.Viewer), SelectionName);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(ReferenceOf(Read(selection, StartName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(Read(selection, EndName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(Clipboard.GetText()).IsEqualTo("AB\nCD");
    }

    /// <summary>A page that is added to an earlier document moves the pages of the later ones, and the selection keeps its text and its page highlight.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageAddedToAnEarlierDocumentKeepsTheSelectionOnItsText()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);
        var range = Invoke(container, "GetPageRange", FirstPageOfSecondDocument)!;
        _ = Invoke(container, "Select", [FrameworkType(RangeType)], range);
        var added = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = added.Children.Add(CreateGlyphs("XYX"));

        _ = fixture.Documents[0].Pages.Add(new PageContent { Child = added });
        Layout(fixture.Grid);

        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo(CdcText);
        await Assert.That(Invoke(container, "GetPageNumber", Read(Read(container, SelectionName), StartName))).IsEqualTo(FirstPageOfSecondDocument + 1);
        await Assert.That(Invoke(container, "GetText", [FrameworkType(RangeType)], Invoke(container, "GetAllRange")!)).IsEqualTo("ABA\nBAB\nXYX\nCDC\nDCD\nEAE\nEBE");
        await Assert.That(AllText.Length).IsGreaterThan(0);
    }

    /// <summary>Reads a property of an internal object by reflection.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object Read(object instance, string name) => instance.GetType().GetProperty(name, Members)!.GetValue(instance)!;

    /// <summary>Calls an internal method by reflection.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, params object[] arguments) => Invoke(instance, name, null, arguments);

    /// <summary>Calls an internal method by reflection, naming the types of its parameters because the method is overloaded.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterTypes">The types of the parameters, or null to take the method with this name and number of parameters.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, Type[]? parameterTypes, params object[] arguments)
    {
        try
        {
            var method = parameterTypes is null ? FindMethod(instance.GetType(), name, arguments.Length) : instance.GetType().GetMethod(name, Members, null, parameterTypes, null);
            return method!.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            throw inner;
        }
    }

    /// <summary>Calls a method of an internal interface by reflection.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object instance, string type, string name, params object[] arguments)
    {
        try
        {
            return FindMethod(FrameworkType(type), name, arguments.Length)!.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            throw inner;
        }
    }

    /// <summary>Calls a static method of the position helpers by reflection.</summary>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? StaticCall(string name, params object[] arguments)
    {
        try
        {
            foreach (var candidate in FrameworkType("TextPointerBase").GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (candidate.Name == name && candidate.GetParameters().Length == arguments.Length)
                {
                    return candidate.Invoke(null, arguments);
                }
            }

            throw new MissingMethodException(name);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            throw inner;
        }
    }

    /// <summary>Tells whether a position is at the start or at the end of a word.</summary>
    /// <param name="position">The position.</param>
    /// <param name="direction">The side of the word.</param>
    /// <returns>True when it is.</returns>
    private static bool IsAtWordBoundary(object position, LogicalDirection direction) => (bool)StaticCall(nameof(IsAtWordBoundary), position, direction)!;

    /// <summary>Gets the word range of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The segment.</returns>
    private static object WordRange(object position) => StaticCall(WordRangeMethod, position)!;

    /// <summary>Finds a method of a type by name and number of parameters.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="count">The number of parameters.</param>
    /// <returns>The method; null when there is none.</returns>
    private static MethodInfo? FindMethod(Type type, string name, int count)
    {
        foreach (var candidate in type.GetMethods(Members))
        {
            if (candidate.Name == name && candidate.GetParameters().Length == count)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Finds an internal type of the text object model.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(DocumentsNamespace + name, true)!;

    /// <summary>Gets the text of the fixed document or sequence that a viewer shows.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text container.</returns>
    private static object TextOf(DocumentViewer viewer) => viewer.GetType().GetProperty("FixedText", Members)!.GetValue(viewer)!;

    /// <summary>Gets the view of the text container of the sequence.</summary>
    /// <param name="fixture">The hosted sequence.</param>
    /// <returns>The view.</returns>
    private static object ContainerView(Fixture fixture)
    {
        var container = ((IServiceProvider)fixture.Sequence).GetService(FrameworkType(ContainerInterface))!;
        return FrameworkType(ContainerInterface).GetProperty("TextView")!.GetValue(container)!;
    }

    /// <summary>Gets the text view of the page that the viewer shows.</summary>
    /// <param name="fixture">The hosted sequence.</param>
    /// <returns>The view.</returns>
    private static object PageView(Fixture fixture) => ((IServiceProvider)fixture.Viewer.PageViews[0].DocumentPage).GetService(FrameworkType(ViewInterface))!;

    /// <summary>Creates a position of a place in the text of a fixed document or sequence.</summary>
    /// <param name="fixture">The hosted sequence.</param>
    /// <param name="page">The index of the page across the documents.</param>
    /// <param name="offset">The offset in the first run of the page.</param>
    /// <returns>The position.</returns>
    private static object Place(Fixture fixture, int page, int offset) => Place(TextOf(fixture.Viewer), page, offset);

    /// <summary>Creates a position of a place in a text container.</summary>
    /// <param name="container">The container of the text.</param>
    /// <param name="page">The index of the page.</param>
    /// <param name="offset">The offset in the first run of the page.</param>
    /// <returns>The position, which clings backward at the end of the run.</returns>
    private static object Place(object container, int page, int offset) =>
        Invoke(container, CreateFrozenMethod, [FrameworkType("FixedTextPosition")], Activator.CreateInstance(FrameworkType("FixedTextPosition"), page, 0, offset)!)!;

    /// <summary>Gets the distance of a position from the start of the text.</summary>
    /// <param name="fixture">The hosted sequence.</param>
    /// <param name="position">The position.</param>
    /// <returns>The number of symbols between the start and the position.</returns>
    private static int Offset(Fixture fixture, object position)
    {
        var container = ((IServiceProvider)fixture.Sequence).GetService(FrameworkType(ContainerInterface))!;
        var start = FrameworkType(ContainerInterface).GetProperty(StartName)!.GetValue(container)!;
        return (int)Call(start, PointerInterface, "GetOffsetToPosition", position)!;
    }

    /// <summary>Gets the reference of the document that a position of a sequence is in.</summary>
    /// <param name="position">The position of the sequence.</param>
    /// <returns>The reference.</returns>
    private static object ReferenceOf(object position) =>
        position.GetType().GetProperty("ChildBlock", Members)?.GetValue(position) is { } block ? Read(block, "DocRef") : $"not a position of a sequence: {position.GetType().Name}";

    /// <summary>Gets the text that follows a position in its run.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text.</returns>
    private static string TextAfter(object position) => (string)Call(position, PointerInterface, TextInRunMethod, LogicalDirection.Forward)!;

    /// <summary>Gets the text that precedes a position in its run.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text.</returns>
    private static string TextBefore(object position) => (string)Call(position, PointerInterface, TextInRunMethod, LogicalDirection.Backward)!;

    /// <summary>Moves a position by a movement of the text.</summary>
    /// <param name="container">The text container of the viewer.</param>
    /// <param name="position">The position.</param>
    /// <param name="movement">The name of the movement.</param>
    /// <returns>The new position.</returns>
    private static object Move(object container, object position, string movement) =>
        Invoke(container, nameof(Move), [FrameworkType("ITextPointer"), FrameworkType("FixedTextMovement")], position, Enum.Parse(FrameworkType("FixedTextMovement"), movement))!;

    /// <summary>Gets the text between two positions.</summary>
    /// <param name="container">The text container of the viewer.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <returns>The text.</returns>
    private static string TextBetween(object container, object start, object end)
    {
        var range = Activator.CreateInstance(FrameworkType(RangeType), Members, null, [start, end], null)!;
        return (string)Invoke(container, GetTextMethod, [FrameworkType(RangeType)], range)!;
    }

    /// <summary>Gets the start of the range of a text range provider.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The position.</returns>
    private static object RangeStart(ITextRangeProvider range) => range.GetType().GetField("_start", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!;

    /// <summary>Gets the end of the range of a text range provider.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The position.</returns>
    private static object RangeEnd(ITextRangeProvider range) => range.GetType().GetField("_end", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!;

    /// <summary>Gets the text pattern of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text provider.</returns>
    private static ITextProvider PatternOf(DocumentViewer viewer) => (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(viewer)!.GetPattern(PatternInterface.Text)!;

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
    /// <param name="caretStops">The caret stops, or null for the default.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double left = Left, string? caretStops = null)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        if (caretStops is not null)
        {
            glyphs.CaretStops = caretStops;
        }

        FixedPage.SetLeft(glyphs, left);
        FixedPage.SetTop(glyphs, Top);
        return glyphs;
    }

    /// <summary>Creates a document with one page for each text.</summary>
    /// <param name="texts">The text of each page.</param>
    /// <param name="pages">Receives the pages.</param>
    /// <param name="runs">Receives the glyph element of each page.</param>
    /// <param name="caretStops">The caret stops of the first page, or null for the default.</param>
    /// <returns>The document.</returns>
    private static FixedDocument Document(string[] texts, out FixedPage[] pages, out Glyphs[] runs, string? caretStops = null)
    {
        pages = new FixedPage[texts.Length];
        runs = new Glyphs[texts.Length];
        var document = new FixedDocument();
        for (var index = 0; index < texts.Length; index++)
        {
            pages[index] = new() { Width = PageWidth, Height = PageHeight };
            runs[index] = CreateGlyphs(texts[index], Left, index == 0 ? caretStops : null);
            _ = pages[index].Children.Add(runs[index]);
            _ = document.Pages.Add(new PageContent { Child = pages[index] });
        }

        return document;
    }

    /// <summary>Hosts a viewer of a sequence of documents and lays it out.</summary>
    /// <param name="texts">The text of each page of each document, or null for the default sequence.</param>
    /// <param name="firstStops">The caret stops of the first page of the first document, or null for the default.</param>
    /// <param name="secondRun">The text of a second glyph run that follows the first run of the first page of the first document on its line, or null for none.</param>
    /// <returns>The sequence and its parts.</returns>
    private static Fixture Host(string[][]? texts = null, string? firstStops = null, string? secondRun = null)
    {
        texts ??= PageTexts;
        var sequence = new FixedDocumentSequence();
        var documents = new FixedDocument[texts.Length];
        var runs = new Glyphs[texts.Length][];
        for (var index = 0; index < texts.Length; index++)
        {
            documents[index] = Document(texts[index], out var pages, out runs[index], index == 0 ? firstStops : null);
            if (index == 0 && secondRun is not null)
            {
                _ = pages[0].Children.Add(CreateGlyphs(secondRun, Left + (texts[0][0].Length * CharacterWidth)));
            }

            DocumentReference reference = new();
            reference.SetDocument(documents[index]);
            sequence.References.Add(reference);
        }

        var viewer = new DocumentViewer { Document = sequence };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return new(viewer, sequence, documents, runs, grid);
    }

    /// <summary>The parts of a hosted sequence.</summary>
    /// <param name="Viewer">The viewer.</param>
    /// <param name="Sequence">The sequence.</param>
    /// <param name="Documents">The documents.</param>
    /// <param name="Runs">The glyph element of each page of each document.</param>
    /// <param name="Grid">The element that hosts the viewer.</param>
    private sealed record Fixture(DocumentViewer Viewer, FixedDocumentSequence Sequence, FixedDocument[] Documents, Glyphs[][] Runs, Grid Grid);
}
#endif
