// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a floater that continues in the next column is formatted again there: each piece has its own width, edges and place, and no text is lost or repeated.</summary>
[NotInParallel]
public sealed class FlowFloaterPieceTests
{
    /// <summary>The width of the pages: ten characters per line.</summary>
    private const double PageWidth = HundredWide;

    /// <summary>The number of pages of the floater that continues twice.</summary>
    private const int ThreePages = 3;

    /// <summary>The width of a text of two characters.</summary>
    private const double TwoCharacters = PairWidth;

    /// <summary>The width of a text of three characters.</summary>
    private const double ThreeCharacters = 30;

    /// <summary>The width of a text of four characters.</summary>
    private const double FourCharacters = 40;

    /// <summary>The width of a text of five characters.</summary>
    private const double FiveCharacters = 50;

    /// <summary>The text of the widest line of the floaters of the width tests.</summary>
    private const string WideLine = "abcdef";

    /// <summary>The number of pages of the width tests.</summary>
    private const int TwoPages = 2;

    /// <summary>The distance in paragraphs between two floaters of the edit tests.</summary>
    private const int FloaterPeriod = 5;

    /// <summary>The position in the period at which a paragraph holds a floater.</summary>
    private const int FloaterSlot = 1;

    /// <summary>The width of a text of six characters.</summary>
    private const double SixCharacters = 60;

    /// <summary>The padding above and below the content of the floater of the edge test: one line, so that the lines of the floater stay on the grid of the text.</summary>
    private const double VerticalPadding = LineHeight;

    /// <summary>The number of paragraphs of the document of the edit tests.</summary>
    private const int EditParagraphs = 20;

    /// <summary>The index of the paragraph that the edit tests change.</summary>
    private const int EditedParagraph = 17;

    /// <summary>The number of lines of the floater of the edit tests.</summary>
    private const int EditFloaterLines = 12;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A floater without a width is as wide in each column as the widest line it shows there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachPieceTakesTheWidthOfItsWidestLine()
    {
        var floater = MakeFloater(double.NaN, HorizontalAlignment.Left, "ab", WideLine, "abcd");
        var paginator = Paginate(Document(TextParagraph("p0"), TextParagraph("p1"), TextParagraph("p2"), Anchored(floater, "xy"), TextParagraph("zz")), PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(XOf(paginator, "xy")).IsEqualTo(TwoCharacters);
        await Assert.That(XOf(paginator, "zz")).IsEqualTo(SixCharacters);
    }

    /// <summary>A floater with a width keeps it in every column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitWidthIsKeptInEveryColumn()
    {
        var floater = MakeFloater(SixCharacters, HorizontalAlignment.Left, "ab", WideLine, "abcd");
        var paginator = Paginate(Document(TextParagraph("p0"), TextParagraph("p1"), TextParagraph("p2"), Anchored(floater, "xy"), TextParagraph("zz")), PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(XOf(paginator, "xy")).IsEqualTo(SixCharacters);
        await Assert.That(XOf(paginator, "zz")).IsEqualTo(SixCharacters);
    }

    /// <summary>A floater that is aligned to the right is flush right in every column, whatever the width of the piece.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAlignedPiecesAreFlushRight()
    {
        var floater = MakeFloater(double.NaN, HorizontalAlignment.Right, "ab", WideLine, "abcd");
        var paginator = Paginate(Document(TextParagraph("p0"), TextParagraph("p1"), TextParagraph("p2"), Anchored(floater, "xy"), TextParagraph("zz")), PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(XOf(paginator, "ab")).IsEqualTo(PageWidth - TwoCharacters);
        await Assert.That(XOf(paginator, WideLine)).IsEqualTo(PageWidth - SixCharacters);
        await Assert.That(XOf(paginator, "abcd")).IsEqualTo(PageWidth - SixCharacters);
    }

    /// <summary>Each piece has the padding of the floater: the content of a piece in the next column starts below the top padding of its own box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachPieceHasItsOwnEdges()
    {
        var floater = MakeFloater(SixCharacters, HorizontalAlignment.Left, "f1", "f2", "f3");
        floater.Padding = new(0, VerticalPadding, 0, VerticalPadding);
        var paginator = Paginate(Document(TextParagraph("p0"), Anchored(floater, "xy")), PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(YOf(paginator, "f1") - TopOfLineOf(paginator, "xy")).IsEqualTo(VerticalPadding);
        await Assert.That(YOf(paginator, "f2") - BandTop(paginator, 1)).IsEqualTo(VerticalPadding);
        await Assert.That(YOf(paginator, "f3") - YOf(paginator, "f2")).IsEqualTo(LineHeight);
    }

    /// <summary>A floater that continues twice has three pieces, each with the width of its own lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFloaterThatContinuesTwiceHasThreePieces()
    {
        var floater = MakeFloater(
            double.NaN,
            HorizontalAlignment.Right,
            "aa",
            "bb",
            "ccc",
            "ddd",
            "eee",
            "fff",
            "ggggg",
            "hhhhh",
            "iiiii",
            "jjjjj");
        var paginator = Paginate(Document(TextParagraph("p0"), TextParagraph("p1"), Anchored(floater, "xy")), PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(ThreePages);
        await Assert.That(XOf(paginator, "aa")).IsEqualTo(PageWidth - TwoCharacters);
        await Assert.That(XOf(paginator, "bb")).IsEqualTo(PageWidth - TwoCharacters);
        await Assert.That(XOf(paginator, "ccc")).IsEqualTo(PageWidth - ThreeCharacters);
        await Assert.That(XOf(paginator, "fff")).IsEqualTo(PageWidth - ThreeCharacters);
        await Assert.That(XOf(paginator, "ggggg")).IsEqualTo(PageWidth - FiveCharacters);
        await Assert.That(XOf(paginator, "jjjjj")).IsEqualTo(PageWidth - FiveCharacters);
        await Assert.That(BandTop(paginator, ThreePages - 1)).IsGreaterThan(BandTop(paginator, 1));
    }

    /// <summary>No text is lost or repeated by the pages of a floater that continues.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoTextIsLostOrRepeated()
    {
        var floater = MakeFloater(double.NaN, HorizontalAlignment.Left, "a1", "b2", "c3", "d4", "e5", "f6", "g7", "h8");
        var document = Document(TextParagraph("p0"), TextParagraph("p1"), Anchored(floater, "xy"), TextParagraph("z1"), TextParagraph("z2"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        var shown = new System.Text.StringBuilder();
        for (var number = 0; number < paginator.PageCount; number++)
        {
            _ = shown.Append(PageText(paginator, number));
        }

        const string expected = "p0p1a1b2c3d4e5f6g7h8xyz1z2";

        await Assert.That(paginator.PageCount).IsGreaterThan(1);
        await Assert.That(SortedCharacters(shown.ToString())).IsEqualTo(SortedCharacters(expected));
    }

    /// <summary>A floater that fits what is left of its column is laid out once and not cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFloaterThatFitsIsNotCut()
    {
        var floater = MakeFloater(double.NaN, HorizontalAlignment.Left, "ab", WideLine);
        var document = Document(TextParagraph("p0"), Anchored(floater, "xy"), TextParagraph("zz"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        var before = FlowInternals.LaidOutBlockCount;

        var pages = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;

        await Assert.That(pages).IsEqualTo(1);
        await Assert.That(laidOut).IsEqualTo(document.Blocks.Count);
        await Assert.That(XOf(paginator, "xy")).IsEqualTo(SixCharacters);
    }

    /// <summary>An edit after the cut floaters takes the blocks before it from the pagination before, and gives the pages of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterCutFloatersReusesBlocksAndMatchesAFullPagination()
    {
        var document = MakeEditDocument();
        var paginator = Paginate(document, PageWidth, FourLinePage);
        _ = paginator.PageCount;

        ParagraphText(document, EditedParagraph, "zzzzzzzzzz");
        var before = FlowInternals.LaidOutBlockCount;
        var pages = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;
        var fresh = FlowInternals.CreateFreshPaginator(document);
        fresh.PageSize = new(PageWidth, FourLinePage);
        var freshPages = fresh.PageCount;

        await Assert.That(pages).IsGreaterThan(ThreePages);
        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsGreaterThan(0);
        await Assert.That(laidOut).IsLessThan(document.Blocks.Count);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(fresh));
        await Assert.That(freshPages).IsEqualTo(pages);
    }

    /// <summary>Gets the horizontal position of the first character of a text in the layout of the pages.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="text">The text.</param>
    /// <returns>The left edge of the character.</returns>
    private static double XOf(DocumentPaginator paginator, string text) => RectOf(paginator, text).X;

    /// <summary>Gets the vertical position of the first character of a text in the layout of the pages.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="text">The text.</param>
    /// <returns>The top edge of the character in the coordinates of the document laid out in one column.</returns>
    private static double YOf(DocumentPaginator paginator, string text) => RectOf(paginator, text).Y;

    /// <summary>Gets the top of the line of a text.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="text">The text.</param>
    /// <returns>The top of the line.</returns>
    private static double TopOfLineOf(DocumentPaginator paginator, string text) => RectOf(paginator, text).Y;

    /// <summary>Gets the top of a column of the first page that has one.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="number">The zero based number of the page.</param>
    /// <returns>The top of the part of the document that the first column of the page shows.</returns>
    private static double BandTop(DocumentPaginator paginator, int number)
    {
        using var page = paginator.GetPage(number);
        return -Canvas.GetTop(HostOf(ColumnsOf(page)[0]));
    }

    /// <summary>Gets the rectangle of the first character of a text in the layout of the pages.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="text">The text.</param>
    /// <returns>The rectangle.</returns>
    private static Rect RectOf(DocumentPaginator paginator, string text)
    {
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);
        var all = new TextRange(host.Document.ContentStart, host.Document.ContentEnd).Text;
        return host.GetCharacterRect(all.IndexOf(text, StringComparison.Ordinal));
    }

    /// <summary>Sorts the characters of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The characters in order.</returns>
    private static string SortedCharacters(string text)
    {
        var characters = text.ToCharArray();
        Array.Sort(characters);
        return new(characters);
    }

    /// <summary>Creates a floater that holds one paragraph for each text.</summary>
    /// <param name="width">The width of the floater, or NaN to follow its content.</param>
    /// <param name="alignment">The side of the column the floater sits on.</param>
    /// <param name="texts">The texts of the paragraphs.</param>
    /// <returns>The floater.</returns>
    private static Floater MakeFloater(double width, HorizontalAlignment alignment, params string[] texts)
    {
        var floater = new Floater { Width = width, HorizontalAlignment = alignment };
        foreach (var text in texts)
        {
            floater.Blocks.Add(TextParagraph(text));
        }

        return floater;
    }

    /// <summary>Creates a paragraph that starts with a floater and goes on with a text.</summary>
    /// <param name="floater">The floater.</param>
    /// <param name="text">The text that follows the anchor.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Anchored(Floater floater, string text)
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(floater);
        paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }

    /// <summary>Creates a document of paragraphs of one line in which every fifth paragraph holds a floater of twelve lines, so that floaters continue in the next column.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument MakeEditDocument()
    {
        var document = Document();
        var slot = 0;
        for (var index = 0; index < EditParagraphs; index++)
        {
            var text = $"t{index:00}";
            var holdsFloater = slot == FloaterSlot;
            slot = slot + 1 == FloaterPeriod ? 0 : slot + 1;
            if (holdsFloater)
            {
                var texts = new string[EditFloaterLines];
                for (var line = 0; line < texts.Length; line++)
                {
                    texts[line] = $"f{index:00}{line:00}";
                }

                document.Blocks.Add(Anchored(MakeFloater(double.NaN, HorizontalAlignment.Left, texts), text));
            }
            else
            {
                document.Blocks.Add(TextParagraph(text));
            }
        }

        return document;
    }

    /// <summary>Replaces the text of the last run of a paragraph of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The index of the top level block.</param>
    /// <param name="text">The new text.</param>
    private static void ParagraphText(FlowDocument document, int index, string text)
    {
        var paragraph = ParagraphAt(document, index);
        var run = (Run)paragraph.Inlines.LastInline;
        run.Text = text;
    }
}
