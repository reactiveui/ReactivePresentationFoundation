// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that a document viewer shows the text of a document sequence through the text container of the sequence: the selection, the ranges of find and of
/// the UI Automation text pattern and the position at a point hold positions of the container of the sequence, and the text of a range that crosses from
/// one document into the next is read from the documents. The sequence has three documents of two pages, each page with one line of three letters.
/// </summary>
[NotInParallel]
public sealed class FixedSequenceTextTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 100;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer, which shows all six pages.</summary>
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

    /// <summary>The number of documents of the sequence.</summary>
    private const int DocumentCount = 3;

    /// <summary>The number of pages of a document.</summary>
    private const int PagesPerDocument = 2;

    /// <summary>The index of the third document.</summary>
    private const int ThirdDocument = 2;

    /// <summary>The index of the page that is the first page of the second document.</summary>
    private const int FirstPageOfSecondDocument = 2;

    /// <summary>The index of the page that is the first page of the third document.</summary>
    private const int FirstPageOfThirdDocument = 4;

    /// <summary>The index of the page that is the second page of the second document.</summary>
    private const int SecondPageOfSecondDocument = 3;

    /// <summary>The name of the property that holds the selection.</summary>
    private const string SelectionName = "Selection";

    /// <summary>The name of the property that holds the selection object of a container, with its anchor and moving position.</summary>
    private const string TextSelectionName = "TextSelection";

    /// <summary>The name of the property that holds the end of the selection that stays.</summary>
    private const string AnchorName = "AnchorPosition";

    /// <summary>The name of the property that holds the end of the selection that moves.</summary>
    private const string ActiveName = "MovingPosition";

    /// <summary>The name of the property that holds the start of a range.</summary>
    private const string StartName = "Start";

    /// <summary>The name of the property that holds the end of a range.</summary>
    private const string EndName = "End";

    /// <summary>The x coordinate in a run of a point behind the first character.</summary>
    private const double SecondCharacterX = CharacterWidth + 1;

    /// <summary>The x coordinate in a run of a point behind the second character.</summary>
    private const double ThirdCharacterX = (2 * CharacterWidth) + 1;

    /// <summary>A number of characters.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The text of the second page of the first document.</summary>
    private const string BabText = "BAB";

    /// <summary>The text of the first page of the second document.</summary>
    private const string CdcText = "CDC";

    /// <summary>The text of the second page of the second document.</summary>
    private const string DcdText = "DCD";

    /// <summary>The text of the second page of the last document.</summary>
    private const string EbeText = "EBE";

    /// <summary>The text from the second page of the first document to the first page of the second one.</summary>
    private const string BoundaryText = "BAB\nCDC";

    /// <summary>The name of the method that gives the range of a page.</summary>
    private const string PageRangeName = "GetPageRange";

    /// <summary>The name of the method that searches the text.</summary>
    private const string FindMethodName = "Find";

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The tool tip of the button to the next match.</summary>
    private const string FindNext = "Find Next";

    /// <summary>The name of the type of the positions of a sequence.</summary>
    private const string SequencePointerName = "DocumentSequenceTextPointer";

    /// <summary>The name of the internal property that holds the highlights of a document.</summary>
    private const string HighlightsName = "Highlights";

    /// <summary>The text of all documents.</summary>
    private const string AllText = "ABA\nBAB\nCDC\nDCD\nEAE\nEBE";

    /// <summary>The binding flags of the internal members that the tests reach.</summary>
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The text of each page of each document.</summary>
    private static readonly string[][] PageTexts = [["ABA", BabText], [CdcText, DcdText], ["EAE", EbeText]];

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

    /// <summary>Select all holds the first and the last position of the container of the sequence, in the first and in the last document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllHoldsPositionsOfTheSequenceContainer()
    {
        var fixture = Host();

        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        var selection = Read<object>(TextOf(fixture.Viewer), SelectionName);
        var start = Read<object>(selection, StartName);
        var end = Read<object>(selection, EndName);

        await Assert.That(start.GetType().Name).IsEqualTo(SequencePointerName);
        await Assert.That(end.GetType().Name).IsEqualTo(SequencePointerName);
        await Assert.That(ContainerOf(start)).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
        await Assert.That(ContainerOf(end)).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
        await Assert.That(ReferenceOf(start)).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(end)).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo(AllText);
    }

    /// <summary>The sequence has no flow order of its own: the positions that its text hands out are positions of its documents inside the sequence container.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EveryPositionOfTheTextWrapsAPositionOfADocument()
    {
        var fixture = Host();
        var range = Invoke(TextOf(fixture.Viewer), "GetAllRange")!;

        foreach (var name in new[] { StartName, EndName })
        {
            var position = Read<object>(range, name);
            var child = Read<object>(position, "ChildPointer");
            var block = Read<object>(position, "ChildBlock");

            await Assert.That(ContainerOf(child)).IsSameReferenceAs(Read<object>(block, "ChildContainer"));
            await Assert.That(ContainerOf(child)).IsNotSameReferenceAs(SequenceContainer(fixture.Sequence));
        }
    }

    /// <summary>A drag on a page of the second document selects text whose ends are positions of the sequence in the block of that document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingOnAPageOfALaterDocumentSelectsInItsBlock()
    {
        var fixture = Host();
        ShowPage(fixture, FirstPageOfSecondDocument);
        var start = fixture.Runs[1][0]!.TranslatePoint(new(1, MiddleOfLine), fixture.Viewer);
        var end = fixture.Runs[1][0]!.TranslatePoint(new(ThirdCharacterX, MiddleOfLine), fixture.Viewer);

        fixture.Viewer.DispatchPointerMoved(start);
        fixture.Viewer.DispatchPointerPressed(start);
        fixture.Viewer.DispatchPointerMoved(end);
        fixture.Viewer.DispatchPointerReleased(end);

        var container = TextOf(fixture.Viewer);
        var selection = Read<object>(container, SelectionName);
        await Assert.That(Read<object>(selection, StartName).GetType().Name).IsEqualTo(SequencePointerName);
        await Assert.That(ReferenceOf(Read<object>(selection, StartName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(ReferenceOf(Read<object>(selection, EndName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), AnchorName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("CD");
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[1], HighlightsName)).Contains(fixture.Pages[1][0])).IsTrue();
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[0], HighlightsName)).Count).IsEqualTo(0);
    }

    /// <summary>A press on a page of each document puts the anchor of the selection in the block of that document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PressingOnPagesOfDifferentDocumentsMovesTheAnchorBetweenBlocks()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);
        foreach (var (document, page) in new[] { (ThirdDocument, FirstPageOfThirdDocument), (0, 0), (1, FirstPageOfSecondDocument) })
        {
            ShowPage(fixture, page);
            var point = fixture.Runs[document][0]!.TranslatePoint(new(SecondCharacterX, MiddleOfLine), fixture.Viewer);
            fixture.Viewer.DispatchPointerMoved(point);
            fixture.Viewer.DispatchPointerPressed(point);
            fixture.Viewer.DispatchPointerReleased(point);

            await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), AnchorName))).IsSameReferenceAs(fixture.Sequence.References[document]);
        }
    }

    /// <summary>A selection from a position of the first document to a position of the second one reads the text of both sides and highlights both documents.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectingAcrossTheDocumentBoundaryCoversBothSides()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);
        var first = Invoke(container, PageRangeName, 1)!;
        var second = Invoke(container, PageRangeName, FirstPageOfSecondDocument)!;
        _ = Invoke(container, "Select", [PointerType(), PointerType()], Read<object>(first, StartName), Read<object>(second, EndName));

        var selection = Read<object>(container, SelectionName);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(ReferenceOf(Read<object>(selection, StartName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(Read<object>(selection, EndName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(Clipboard.GetText()).IsEqualTo(BoundaryText);
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[0], HighlightsName)).Contains(fixture.Pages[0][1])).IsTrue();
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[1], HighlightsName)).Contains(fixture.Pages[1][0])).IsTrue();
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[ThirdDocument], HighlightsName)).Count).IsEqualTo(0);
        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), AnchorName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), ActiveName))).IsSameReferenceAs(fixture.Sequence.References[1]);
    }

    /// <summary>
    /// The select by character keys carry the active end across the end of a document into the next one: the first step goes over the break between the
    /// last paragraph of the document and the first paragraph of the next one, which is an insertion position of its own, the second over the first character.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExtendingTheSelectionByTheKeyboardCrossesTheDocumentBoundary()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);
        var lastOfFirst = Read<object>(Invoke(container, PageRangeName, 1)!, EndName);
        _ = Invoke(container, "Select", [PointerType(), PointerType()], lastOfFirst, lastOfFirst);

        EditingCommands.SelectRightByCharacter.Execute(null, fixture.Viewer);

        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), AnchorName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, TextSelectionName), ActiveName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        EditingCommands.SelectRightByCharacter.Execute(null, fixture.Viewer);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText().Trim()).IsEqualTo("C");
    }

    /// <summary>A search finds the text of a later document, and a search backward finds the text of the last one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindReachesMatchesOfLaterDocuments()
    {
        var fixture = Host();
        var container = TextOf(fixture.Viewer);
        var whole = Invoke(container, "GetAllRange")!;
        var start = Read<object>(whole, StartName);
        var end = Read<object>(whole, EndName);

        var forward = Invoke(container, FindMethodName, "dcd", FlagsOf(false), CultureInfo.InvariantCulture, start, end)!;
        var backward = Invoke(container, FindMethodName, "a", FlagsOf(true), CultureInfo.InvariantCulture, start, end)!;

        await Assert.That(ContainerOf(Read<object>(forward, StartName))).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
        await Assert.That(ReferenceOf(Read<object>(forward, StartName))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(Invoke(container, "GetText", [RangeType()], forward)).IsEqualTo(DcdText);
        await Assert.That(ReferenceOf(Read<object>(backward, StartName))).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        await Assert.That(Invoke(container, "GetText", [RangeType()], backward)).IsEqualTo("A");
    }

    /// <summary>A search that starts behind a match in the first document goes on in the next document, and the tool bar shows the page of the match.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindNextContinuesIntoTheNextDocument()
    {
        var fixture = Host();
        var host = ShowFind(fixture.Viewer);
        Search(host, "b");

        Click(host, FindNext);
        Click(host, FindNext);
        Click(host, FindNext);
        var container = TextOf(fixture.Viewer);

        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, SelectionName), StartName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        Click(host, FindNext);
        await Assert.That(ReferenceOf(Read<object>(Read<object>(container, SelectionName), StartName))).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo("B");
        await Assert.That(((IDictionary)Read<object>(fixture.Documents[ThirdDocument], HighlightsName)).Contains(fixture.Pages[ThirdDocument][1])).IsTrue();
    }

    /// <summary>The position at a point of the first page of the second document is a position of the sequence in the block of that document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePositionAtAPointOfALaterDocumentBelongsToTheSequence()
    {
        var fixture = Host();
        var view = Invoke(TextOf(fixture.Viewer), "GetDocumentPageTextView", FirstPageOfSecondDocument)!;

        var position = FrameworkType("ITextView").GetMethod("GetTextPositionFromPoint")!.Invoke(view, [new Point(Left + 1, Top + MiddleOfLine), true])!;

        await Assert.That(position.GetType().Name).IsEqualTo(SequencePointerName);
        await Assert.That(ContainerOf(position)).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
        await Assert.That(ReferenceOf(position)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(Invoke(TextOf(fixture.Viewer), "GetPageNumber", position)).IsEqualTo(FirstPageOfSecondDocument);
    }

    /// <summary>The page views of the viewer answer the position at a point of their page through the text view of the page of the sequence.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePageViewOfALaterPageAnswersPositionsOfTheSequence()
    {
        var fixture = Host();
        ShowPage(fixture, SecondPageOfSecondDocument);
        DocumentPageView? pageView = null;
        foreach (var view in fixture.Viewer.PageViews)
        {
            if (view.PageNumber == SecondPageOfSecondDocument)
            {
                pageView = view;
            }
        }

        var position = PagePosition(pageView!.DocumentPage, new(Left + 1, Top + MiddleOfLine));

        await Assert.That(position!.GetType().Name).IsEqualTo(SequencePointerName);
        await Assert.That(ReferenceOf(position)).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(TextInRun(position)).IsEqualTo(DcdText);
    }

    /// <summary>The text pattern reads the text of all documents, and its selection range follows the selection of the viewer across the documents.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextPatternSpansTheDocumentsOfTheSequence()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo("ABA\r\nBAB\r\nCDC\r\nDCD\r\nEAE\r\nEBE");
        await Assert.That(text.DocumentRange.GetText(TwoCharacters)).IsEqualTo("AB");
        var range = text.DocumentRange.FindText(BabText, false, true);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1);
        range.Select();

        var selection = text.GetSelection();

        await Assert.That(selection.Length).IsEqualTo(1);
        await Assert.That(selection[0].GetText(-1)).IsEqualTo("BAB\r\nCDC");
        await Assert.That(ReferenceOf(RangeStart(selection[0]))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(RangeEnd(selection[0]))).IsSameReferenceAs(fixture.Sequence.References[1]);
    }

    /// <summary>A range of the text pattern that finds text in a later document holds positions of the sequence, and selecting it selects the text in the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextPatternFindsAndSelectsTextOfALaterDocument()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);

        var found = text.DocumentRange.FindText(EbeText, false, true);
        found.Select();

        await Assert.That(found.GetText(-1)).IsEqualTo(EbeText);
        await Assert.That(ReferenceOf(RangeStart(found))).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        await Assert.That(ContainerOf(RangeStart(found))).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo(EbeText);
        await Assert.That(text.DocumentRange.FindText("zzz", false, true)).IsNull();
    }

    /// <summary>A range that is moved by lines of text over the end of a document continues in the next document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextPatternMovesRangesAcrossTheDocumentBoundary()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);
        var range = text.DocumentRange.FindText(BabText, false, true);

        var moved = range.Move(TextUnit.Paragraph, 1);

        await Assert.That(moved).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(CdcText);
        await Assert.That(ReferenceOf(RangeStart(range))).IsSameReferenceAs(fixture.Sequence.References[1]);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Paragraph, -1);
        await Assert.That(range.GetText(-1)).IsEqualTo("BAB\r\nCDC");
        await Assert.That(ReferenceOf(RangeStart(range))).IsSameReferenceAs(fixture.Sequence.References[0]);
    }

    /// <summary>The range at a point of the screen that lies on a page of the second document belongs to that document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextPatternGivesTheRangeAtAPointOfALaterDocument()
    {
        var fixture = Host();
        ShowPage(fixture, SecondPageOfSecondDocument);
        var text = PatternOf(fixture.Viewer);
        var point = fixture.Runs[1][1]!.PointToScreen(new(1, MiddleOfLine));

        var range = text.RangeFromPoint(point);

        await Assert.That(ReferenceOf(RangeStart(range))).IsSameReferenceAs(fixture.Sequence.References[1]);
        await Assert.That(ContainerOf(RangeStart(range))).IsSameReferenceAs(SequenceContainer(fixture.Sequence));
    }

    /// <summary>Copy of a selection that crosses documents puts the text of both sides on the clipboard with its rich formats.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CopyAcrossTheDocumentBoundaryHasTheTextAndTheRichFormats()
    {
        var fixture = Host();
        var text = PatternOf(fixture.Viewer);
        var range = text.DocumentRange.FindText(BabText, false, true);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, 1);
        range.Select();

        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo(BoundaryText);
        var xaml = Clipboard.GetData(DataFormats.Xaml) as string;
        await Assert.That(xaml).IsNotNull();
        await Assert.That(xaml!.Contains(BabText, StringComparison.Ordinal)).IsTrue();
        await Assert.That(xaml.Contains(CdcText, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A document that is added to the sequence after its text was read is part of the text from then on.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADocumentAddedLaterBecomesPartOfTheText()
    {
        var fixture = Host();
        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        var added = Document(["BDB"], out _, out _);
        DocumentReference reference = new();
        reference.SetDocument(added);

        fixture.Sequence.References.Add(reference);
        Layout(fixture.Grid);
        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        var selection = Read<object>(TextOf(fixture.Viewer), SelectionName);

        await Assert.That(ReferenceOf(Read<object>(selection, EndName))).IsSameReferenceAs(reference);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo($"{AllText}\nBDB");
        var found = Invoke(TextOf(fixture.Viewer), FindMethodName, "bdb", FlagsOf(false), CultureInfo.InvariantCulture, Read<object>(selection, StartName), Read<object>(selection, EndName))!;
        await Assert.That(ReferenceOf(Read<object>(found, StartName))).IsSameReferenceAs(reference);
    }

    /// <summary>A document without text between two others is walked over: select all, find and the next character skip it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADocumentWithoutTextBetweenTwoOthersIsSkipped()
    {
        var fixture = Host([["ABA"], [string.Empty], ["EAE"]]);
        var container = TextOf(fixture.Viewer);

        ApplicationCommands.SelectAll.Execute(null, fixture.Viewer);
        var selection = Read<object>(container, SelectionName);
        ApplicationCommands.Copy.Execute(null, fixture.Viewer);

        await Assert.That(ReferenceOf(Read<object>(selection, StartName))).IsSameReferenceAs(fixture.Sequence.References[0]);
        await Assert.That(ReferenceOf(Read<object>(selection, EndName))).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        await Assert.That(Clipboard.GetText()).IsEqualTo("ABA\nEAE");
        var found = Invoke(container, FindMethodName, "eae", FlagsOf(false), CultureInfo.InvariantCulture, Read<object>(selection, StartName), Read<object>(selection, EndName))!;
        await Assert.That(ReferenceOf(Read<object>(found, StartName))).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
        var lastOfFirst = Read<object>(Invoke(container, PageRangeName, 0)!, EndName);
        var next = Invoke(container, "Move", [PointerType(), FrameworkType("FixedTextMovement")], lastOfFirst, MovementOf("NextCharacter"));
        await Assert.That(ReferenceOf(next!)).IsSameReferenceAs(fixture.Sequence.References[ThirdDocument]);
    }

    /// <summary>Reads a property of an internal object by reflection.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T Read<T>(object instance, string name) => (T)instance.GetType().GetProperty(name, Internal)!.GetValue(instance)!;

    /// <summary>Calls an internal method by reflection.</summary>
    /// <param name="instance">The object.</param>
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

    /// <summary>Calls an internal method by reflection, naming the types of its parameters because the method is overloaded.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterTypes">The types of the parameters.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, Type[] parameterTypes, params object[] arguments)
    {
        try
        {
            return instance.GetType().GetMethod(name, Internal, null, parameterTypes, null)!.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            throw inner;
        }
    }

    /// <summary>Finds an internal type of the text object model.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType($"System.Windows.Documents.{name}", true)!;

    /// <summary>Gets the type of the positions of the text object model.</summary>
    /// <returns>The type.</returns>
    private static Type PointerType() => FrameworkType("ITextPointer");

    /// <summary>Gets the type of a range of fixed text.</summary>
    /// <returns>The type.</returns>
    private static Type RangeType() => FrameworkType("FixedTextRange");

    /// <summary>Gets a movement of the text by name.</summary>
    /// <param name="name">The name of the movement.</param>
    /// <returns>The value.</returns>
    private static object MovementOf(string name) => Enum.Parse(FrameworkType("FixedTextMovement"), name);

    /// <summary>Gets the search flags of a case insensitive search.</summary>
    /// <param name="reverse">Whether the search goes backward.</param>
    /// <returns>The flags.</returns>
    private static object FlagsOf(bool reverse) => Enum.Parse(FrameworkType("FindFlags"), reverse ? "FindInReverse" : "None");

    /// <summary>Gets the text container of a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The container.</returns>
    private static object SequenceContainer(FixedDocumentSequence sequence) => ((IServiceProvider)sequence).GetService(FrameworkType("ITextContainer"))!;

    /// <summary>Gets the text container that holds a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The container.</returns>
    private static object ContainerOf(object position) => PointerType().GetProperty("TextContainer", Internal)!.GetValue(position)!;

    /// <summary>Gets the reference of the document that a position of a sequence is in.</summary>
    /// <param name="position">The position of the sequence.</param>
    /// <returns>The reference.</returns>
    private static object ReferenceOf(object position) =>
        position.GetType().GetProperty("ChildBlock", Internal)?.GetValue(position) is { } block ? Read<object>(block, "DocRef") : $"not a position of a sequence: {position.GetType().Name}";

    /// <summary>Gets the text that follows a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text of the run that starts at the position.</returns>
    private static string TextInRun(object position) =>
        (string)PointerType().GetMethod("GetTextInRun", [typeof(LogicalDirection)])!.Invoke(position, [LogicalDirection.Forward])!;

    /// <summary>Gets the start of the range of a text range provider.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The position.</returns>
    private static object RangeStart(ITextRangeProvider range) => range.GetType().GetField("_start", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!;

    /// <summary>Gets the end of the range of a text range provider.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The position.</returns>
    private static object RangeEnd(ITextRangeProvider range) => range.GetType().GetField("_end", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(range)!;

    /// <summary>Shows a page of the sequence in the viewer, which shows one page at a time.</summary>
    /// <param name="fixture">The hosted sequence.</param>
    /// <param name="page">The index of the page.</param>
    private static void ShowPage(Fixture fixture, int page)
    {
        fixture.Viewer.GoToPage(page + 1);
        Layout(fixture.Grid);
    }

    /// <summary>Gets the text of the fixed document or sequence that a viewer shows.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text container.</returns>
    private static object TextOf(DocumentViewer viewer) => viewer.GetType().GetProperty("FixedText", Internal)!.GetValue(viewer)!;

    /// <summary>Gets the text pattern of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text provider.</returns>
    private static ITextProvider PatternOf(DocumentViewer viewer) => (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(viewer)!.GetPattern(PatternInterface.Text)!;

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
        FlowDocumentPageViewerStyleTests.Find<Button>(host, button => (button.ToolTip as string) == toolTip)!.RaiseEvent(new(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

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

    /// <summary>Asks the text view of a document page for the position at a point.</summary>
    /// <param name="page">The document page.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The position.</returns>
    private static object? PagePosition(DocumentPage page, Point point)
    {
        var viewType = FrameworkType("ITextView");
        var view = ((IServiceProvider)page).GetService(viewType)!;
        return viewType.GetMethod("GetTextPositionFromPoint")!.Invoke(view, [point, true]);
    }

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, Top);
        return glyphs;
    }

    /// <summary>Creates a document with one page for each text; a page of an empty text has no glyphs.</summary>
    /// <param name="texts">The text of each page.</param>
    /// <param name="pages">Receives the pages.</param>
    /// <param name="runs">Receives the glyph element of each page, null for an empty page.</param>
    /// <returns>The document.</returns>
    private static FixedDocument Document(string[] texts, out FixedPage[] pages, out Glyphs?[] runs)
    {
        pages = new FixedPage[texts.Length];
        runs = new Glyphs?[texts.Length];
        var document = new FixedDocument();
        for (var index = 0; index < texts.Length; index++)
        {
            pages[index] = new() { Width = PageWidth, Height = PageHeight };
            if (texts[index].Length > 0)
            {
                runs[index] = CreateGlyphs(texts[index]);
                _ = pages[index].Children.Add(runs[index]!);
            }

            _ = document.Pages.Add(new PageContent { Child = pages[index] });
        }

        return document;
    }

    /// <summary>Hosts a viewer of a sequence of documents and lays it out.</summary>
    /// <param name="texts">The text of each page of each document, or null for the default sequence.</param>
    /// <returns>The sequence and its parts.</returns>
    private static Fixture Host(string[][]? texts = null)
    {
        texts ??= PageTexts;
        var sequence = new FixedDocumentSequence();
        var documents = new FixedDocument[texts.Length];
        var pages = new FixedPage[texts.Length][];
        var runs = new Glyphs?[texts.Length][];
        for (var index = 0; index < texts.Length; index++)
        {
            documents[index] = Document(texts[index], out pages[index], out runs[index]);
            DocumentReference reference = new();
            reference.SetDocument(documents[index]);
            sequence.References.Add(reference);
        }

        var viewer = new DocumentViewer { Document = sequence };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return new(viewer, sequence, documents, pages, runs, grid);
    }

    /// <summary>The parts of a hosted sequence.</summary>
    /// <param name="Viewer">The viewer.</param>
    /// <param name="Sequence">The sequence.</param>
    /// <param name="Documents">The documents.</param>
    /// <param name="Pages">The pages of each document.</param>
    /// <param name="Runs">The glyph element of each page of each document.</param>
    /// <param name="Grid">The element that hosts the viewer.</param>
    private sealed record Fixture(DocumentViewer Viewer, FixedDocumentSequence Sequence, FixedDocument[] Documents, FixedPage[][] Pages, Glyphs?[][] Runs, Grid Grid);
}
#endif
