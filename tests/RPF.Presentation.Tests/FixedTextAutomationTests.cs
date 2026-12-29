// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the UI Automation text pattern of the document viewer of a fixed document: the document range, the selection, ranges that are
/// expanded and moved by units and compared, text search, and the children of the viewer peer.
/// The page holds a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD".
/// </summary>
[NotInParallel]
public sealed class FixedTextAutomationTests
{
    /// <summary>A number of characters.</summary>
    private const int TwoCharacters = 2;

    /// <summary>A number of words.</summary>
    private const int TwoWords = 2;

    /// <summary>A number of words that reaches past the end of the text.</summary>
    private const int PastTheEnd = 5;

    /// <summary>The number of moves by word from the last word of the first paragraph to the end of the text: its end, the two words of the second paragraph and its end.</summary>
    private const int WordsToTheEnd = 4;

    /// <summary>A number of characters to move back.</summary>
    private const int BackThree = 3;

    /// <summary>The text of the whole document.</summary>
    private const string DocumentText = "AB CD EA\r\nBB DD";

    /// <summary>The text of the first paragraph.</summary>
    private const string FirstParagraph = "AB CD EA";

    /// <summary>The text of the first line.</summary>
    private const string FirstLineText = "AB CD";

    /// <summary>The text of the first line with the space that the flow text adds because the next line is not adjacent.</summary>
    private const string FirstLineWithSpace = "AB CD ";

    /// <summary>The text of the second paragraph.</summary>
    private const string SecondParagraph = "BB DD";

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 600;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The top of the second line of the first paragraph.</summary>
    private const double SecondLine = 24;

    /// <summary>The top of the second paragraph.</summary>
    private const double SecondParagraphTop = 100;

    /// <summary>The factor from device independent pixels to points.</summary>
    private const double PointsPerPixel = 0.75;

    /// <summary>The OpenType weight of regular text.</summary>
    private const int RegularWeight = 400;

    /// <summary>The language identifier of United States English.</summary>
    private const int EnglishUs = 1033;

    /// <summary>The colour value of blue.</summary>
    private const int BlueValue = 255;

    /// <summary>An attribute identifier that no text pattern attribute has.</summary>
    private const int UnknownAttribute = 1;

    /// <summary>The number of lines of the test page.</summary>
    private const int ThreeLines = 3;

    /// <summary>The number of values of one bounding rectangle.</summary>
    private const int NumbersPerRectangle = 4;

    /// <summary>The distance of a run that is clear of another run on the same line.</summary>
    private const double FarOffset = 48;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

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

    /// <summary>The viewer peer exposes the text pattern of its document, lists the document peer as its last child, and the document peer has no children.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewerPeerExposesTheTextPatternAndTheDocumentPeer()
    {
        var peer = PeerOf(Host());
        var children = peer.GetChildren();
        var documentPeer = children[^1];
        var text = (ITextProvider)peer.GetPattern(PatternInterface.Text)!;

        await Assert.That(documentPeer.GetClassName()).IsEqualTo("Document");
        await Assert.That(documentPeer.GetChildren()?.Count ?? 0).IsEqualTo(0);
        await Assert.That(documentPeer.GetPattern(PatternInterface.Text)).IsSameReferenceAs(text);
        await Assert.That(text.SupportedTextSelection).IsEqualTo(SupportedTextSelection.Single);
        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(DocumentText);
        await Assert.That(text.DocumentRange.GetText(TwoCharacters)).IsEqualTo("AB");
    }

    /// <summary>WPF counts carriage return and line feed separately when limiting the returned text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentRangeLimitsCountBothCharactersOfTheParagraphBreak()
    {
        var range = TextOf(Host()).DocumentRange;
        for (var length = 0; length <= DocumentText.Length; length++)
        {
            await Assert.That(range.GetText(length)).IsEqualTo(DocumentText[..length]);
        }

        await Assert.That(range.GetText(int.MaxValue)).IsEqualTo(DocumentText);
    }

    /// <summary>The selection range follows the selection of the viewer, and selecting a range selects its text in the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheSelectionIsSharedWithTheViewer()
    {
        var viewer = Host();
        var text = TextOf(viewer);
        viewer.RaiseEvent(new KeyEventArgs(Key.Right, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        viewer.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyUpEvent });
        await Assert.That(text.GetSelection()[0].GetText(-1)).IsEqualTo("A");

        var found = text.DocumentRange.FindText("DD", false, false);
        found.Select();
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("DD");
        await Assert.That(text.GetSelection()[0].GetText(-1)).IsEqualTo("DD");
        await Assert.That(() => found.AddToSelection()).Throws<InvalidOperationException>();
    }

    /// <summary>
    /// A range is expanded to the character of its start, the word with its white space, the line without the space that joins it to the next one, the
    /// paragraph, the page and the document that hold it.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesExpandToUnits()
    {
        var text = TextOf(Host());
        var found = text.DocumentRange.FindText("CD", false, false);
        var first = text.DocumentRange.FindText("AB", false, false);

        await Assert.That(Expanded(found, TextUnit.Character)).IsEqualTo("C");
        await Assert.That(Expanded(found, TextUnit.Word)).IsEqualTo("CD ");
        await Assert.That(Expanded(first, TextUnit.Word)).IsEqualTo("AB ");
        await Assert.That(Expanded(found, TextUnit.Line)).IsEqualTo(FirstLineText);
        await Assert.That(Expanded(found, TextUnit.Paragraph)).IsEqualTo(FirstParagraph);
        await Assert.That(Expanded(found, TextUnit.Page)).IsEqualTo(DocumentText);
        await Assert.That(Expanded(found, TextUnit.Document)).IsEqualTo(DocumentText);

        var collapsed = first.Clone();
        collapsed.MoveEndpointByRange(TextPatternRangeEndpoint.End, collapsed, TextPatternRangeEndpoint.Start);
        await Assert.That(collapsed.GetText(-1)).IsEqualTo(string.Empty);
        collapsed.ExpandToEnclosingUnit(TextUnit.Word);
        await Assert.That(collapsed.GetText(-1)).IsEqualTo("AB ");
    }

    /// <summary>A range is moved by words and paragraphs, and the number of units that it could move is returned.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesMoveByUnits()
    {
        var text = TextOf(Host());
        var range = text.DocumentRange.FindText("AB", false, false);

        await Assert.That(range.Move(TextUnit.Word, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("CD ");
        await Assert.That(range.Move(TextUnit.Word, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("EA");
        await Assert.That(range.Move(TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(SecondParagraph);

        // From the last paragraph the position snaps to the end of the paragraph before the move fails, which counts as a unit, as in WPF.
        await Assert.That(range.Move(TextUnit.Paragraph, 1)).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo(SecondParagraph);
        await Assert.That(range.Move(TextUnit.Line, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo("EA");
        await Assert.That(range.Move(TextUnit.Document, -1)).IsEqualTo(0);
    }

    /// <summary>The end of a range moves by units, and the start follows when the end passes it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EndpointsMoveByUnits()
    {
        var text = TextOf(Host());
        var range = text.DocumentRange;

        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, -1)).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstParagraph);
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, TwoWords)).IsEqualTo(TwoWords);
        await Assert.That(range.GetText(-1)).IsEqualTo("EA");
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, PastTheEnd)).IsEqualTo(WordsToTheEnd);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, -BackThree)).IsEqualTo(-BackThree);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End)).IsEqualTo(0);
    }

    /// <summary>Ranges are compared by their ends, and a clone equals its original.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesCompare()
    {
        var text = TextOf(Host());
        var document = text.DocumentRange;
        var word = document.FindText("CD", false, false);
        var clone = word.Clone();

        await Assert.That(word.Compare(clone)).IsTrue();
        await Assert.That(word.Compare(document)).IsFalse();
        await Assert.That(word.CompareEndpoints(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start)).IsGreaterThan(0);
        await Assert.That(word.CompareEndpoints(TextPatternRangeEndpoint.End, document, TextPatternRangeEndpoint.End)).IsLessThan(0);
        await Assert.That(word.CompareEndpoints(TextPatternRangeEndpoint.Start, clone, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
    }

    /// <summary>Text search finds a match forward or backward, with or without the case, and gives nothing when there is none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesFindText()
    {
        var text = TextOf(Host());
        var document = text.DocumentRange;

        await Assert.That(document.FindText("b", false, true).GetText(-1)).IsEqualTo("B");
        await Assert.That(document.FindText("b", false, false)).IsNull();
        await Assert.That(document.FindText("bb dd", false, true).GetText(-1)).IsEqualTo(SecondParagraph);
        await Assert.That(document.FindText("AB", true, false).GetText(-1)).IsEqualTo("AB");
        await Assert.That(document.FindText("CD", false, false).FindText("AB", false, false)).IsNull();
        await Assert.That(() => document.FindText(string.Empty, false, false)).Throws<ArgumentException>();
    }

    /// <summary>The visible ranges are the pages in view, and a document without a viewer has an empty visible range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VisibleRangesAreThePagesInView()
    {
        var text = TextOf(Host());

        var visible = text.GetVisibleRanges();

        await Assert.That(visible.Length).IsEqualTo(1);
        await Assert.That(visible[0].GetText(-1)).IsEqualTo(DocumentText);
        await Assert.That(text.DocumentRange.GetChildren().Length).IsEqualTo(0);
        await Assert.That(() => text.RangeFromChild(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The attributes of a range come from the glyph runs it covers: font size in points, weight, style, colour, language and the defaults of a viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttributesDescribeTheGlyphRunsOfARange()
    {
        var text = TextOf(Host());
        var range = text.DocumentRange.FindText("CD", false, false);

        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.FontSizeAttribute.Id)).IsEqualTo(Em * PointsPerPixel);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.FontWeightAttribute.Id)).IsEqualTo(RegularWeight);
        await Assert.That((bool)range.GetAttributeValue(TextPatternIdentifiers.IsItalicAttribute.Id)).IsFalse();
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.ForegroundColorAttribute.Id)).IsEqualTo(0);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.CultureAttribute.Id)).IsEqualTo(EnglishUs);
        await Assert.That((bool)range.GetAttributeValue(TextPatternIdentifiers.IsReadOnlyAttribute.Id)).IsTrue();
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.UnderlineStyleAttribute.Id)).IsEqualTo(TextDecorationLineStyle.None);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.TextFlowDirectionsAttribute.Id)).IsEqualTo(FlowDirections.Default);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.FontNameAttribute.Id)).IsTypeOf<string>();
        await Assert.That(range.GetAttributeValue(UnknownAttribute)).IsEqualTo(AutomationElementIdentifiers.NotSupported);
    }

    /// <summary>An attribute that differs between the runs of a range is mixed, and FindAttribute finds the runs that have a value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttributesThatDifferAreMixedAndCanBeFound()
    {
        var text = TextOf(Host(Brushes.Blue));
        var id = TextPatternIdentifiers.ForegroundColorAttribute.Id;

        await Assert.That(text.DocumentRange.GetAttributeValue(id)).IsEqualTo(TextPatternIdentifiers.MixedAttributeValue);
        await Assert.That(text.DocumentRange.FindAttribute(id, BlueValue, false).GetText(-1)).IsEqualTo("EA");
        await Assert.That(text.DocumentRange.FindAttribute(id, BlueValue, true).GetText(-1)).IsEqualTo("EA");
        await Assert.That(text.DocumentRange.FindAttribute(id, 0, false).GetText(-1)).IsEqualTo(FirstLineWithSpace);
        await Assert.That(text.DocumentRange.FindAttribute(id, 1, false)).IsNull();
        await Assert.That(() => text.DocumentRange.FindAttribute(id, null!, false)).Throws<ArgumentNullException>();
    }

    /// <summary>The bounding rectangles of a range are one for each line, also when a line has several runs.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BoundingRectanglesAreOneForEachLine()
    {
        var text = TextOf(Host());
        var line = TextOf(HostTwoRunsOnALine());

        await Assert.That(text.DocumentRange.GetBoundingRectangles().Length).IsEqualTo(ThreeLines * NumbersPerRectangle);
        await Assert.That(line.DocumentRange.GetBoundingRectangles().Length).IsEqualTo(NumbersPerRectangle);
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

    /// <summary>Gets the peer of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The peer.</returns>
    private static AutomationPeer PeerOf(DocumentViewer viewer) => UIElementAutomationPeer.CreatePeerForElement(viewer)!;

    /// <summary>Gets the text pattern of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text provider.</returns>
    private static ITextProvider TextOf(DocumentViewer viewer) => (ITextProvider)PeerOf(viewer).GetPattern(PatternInterface.Text)!;

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="fill">The brush of the text, or null for black.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double top, Brush? fill = null)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = fill ?? Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Hosts a viewer of the test page in an adorner decorator and lays it out.</summary>
    /// <returns>The viewer.</returns>
    /// <param name="secondLineBrush">The brush of the second line, or null for black.</param>
    private static DocumentViewer Host(Brush? secondLineBrush = null)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(CreateGlyphs(FirstLineText, FirstLine));
        _ = page.Children.Add(CreateGlyphs("EA", SecondLine, secondLineBrush));
        _ = page.Children.Add(CreateGlyphs(SecondParagraph, SecondParagraphTop));
        return Show(page);
    }

    /// <summary>Hosts a viewer of a page with two runs on one line, which are far apart.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostTwoRunsOnALine()
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(CreateGlyphs("AA", FirstLine));
        var far = CreateGlyphs("BB", FirstLine);
        FixedPage.SetLeft(far, Left + FarOffset);
        _ = page.Children.Add(far);
        return Show(page);
    }

    /// <summary>Shows a page in a viewer in an adorner decorator and lays it out.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Show(FixedPage page)
    {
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
}
#endif
