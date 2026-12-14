// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the figures that leave no room beside them on a page with columns: the text of a column that holds a part of such a figure starts below it and never under it,
/// and a figure whose own width leaves no room beside it is placed in the column its anchor line moves to.
/// </summary>
[NotInParallel]
public sealed class FlowFigureNoRoomTests
{
    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The width of the pages of two columns.</summary>
    private const double TwoColumnPage = 200;

    /// <summary>The width of the pages of three columns.</summary>
    private const double ThreeColumnPage = 300;

    /// <summary>The width of a figure that reaches fifty pixels into the second column.</summary>
    private const double WideFigure = 150;

    /// <summary>The width of a figure that leaves ten pixels of room in the second column.</summary>
    private const double TooWideFigure = 190;

    /// <summary>The width of a figure that leaves twenty pixels of room in the second column.</summary>
    private const double LeavesTwentyPixels = 180;

    /// <summary>The width of a figure that reaches fifty pixels into the third column.</summary>
    private const double ThreeColumnFigure = 250;

    /// <summary>The height of a figure of two lines.</summary>
    private const double TwoLineFigure = 28;

    /// <summary>The height of a line.</summary>
    private const double OneLine = LineHeight;

    /// <summary>The number of lines of the text that follows a figure.</summary>
    private const int FollowingLines = 6;

    /// <summary>The number of lines that fill three columns of two lines.</summary>
    private const int ManyLines = 12;

    /// <summary>The number of characters of a line.</summary>
    private const int LineLength = 10;

    /// <summary>The number of lines of the paragraph in front of a figure, and of the lines that a column of the tests holds.</summary>
    private const int TwoLines = 2;

    /// <summary>The number of columns of a page of two columns.</summary>
    private const int TwoColumnCount = 2;

    /// <summary>The number of lines of the first column: the content of the figure and two lines of text.</summary>
    private const int ThreeLines = 3;

    /// <summary>The length of the break that ends a paragraph.</summary>
    private const int BreakLength = 2;

    /// <summary>The number of columns of a page of three columns.</summary>
    private const int ThreeColumns = 3;

    /// <summary>The offset of the left edge of the room beside the figure in the second column.</summary>
    private const double RoomLeft = 80;

    /// <summary>The offset of the first character of the figure that follows a paragraph of two lines.</summary>
    private const int FigureOffset = (TwoLines * LineLength) + BreakLength;

    /// <summary>The horizontal distance of the left edge of a page from the left edge of the second column.</summary>
    private const double PageLeftInSecondColumn = -ColumnWidth;

    /// <summary>The text of the content of the figures.</summary>
    private const string FigureText = "ab";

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

    /// <summary>The text of the second column starts below the part of a figure that does not let text flow beside it, not under it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextStartsBelowThePartOfAFigureWithoutWrapping()
    {
        var paginator = Paginate(MakeDocument(WrapDirection.None, WideFigure), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);
        var second = LinesOf(columns[1]);

        await Assert.That(columns.Count).IsEqualTo(TwoColumnCount);
        await Assert.That(second.Count).IsEqualTo(TwoLines);
        await Assert.That(second[0].Y).IsEqualTo(TwoLineFigure);
        await Assert.That(second[0].X).IsEqualTo(0);
        await Assert.That(ColumnText(columns[1])).IsEqualTo(Lines(TwoLines, 'e'));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLines, 'g'));
    }

    /// <summary>The text of the first column does not change: it flows below the figure, which has no room beside it there either.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTextOfTheFiguresOwnColumnStaysBelowIt()
    {
        var paginator = Paginate(MakeDocument(WrapDirection.None, WideFigure), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var first = LinesOf(ColumnsOf(page)[0]);

        await Assert.That(first.Count).IsEqualTo(ThreeLines);
        await Assert.That(first[0].Text).IsEqualTo(FigureText);
        await Assert.That(first[1].Y).IsEqualTo(TwoLineFigure);
        await Assert.That(first[1].Text).IsEqualTo(Lines(1, 'c'));
    }

    /// <summary>A part with less than twenty pixels of room beside it is not given text: the text of the next column starts below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APartWithLessThanTwentyPixelsOfRoomKeepsTheTextBelowIt()
    {
        var paginator = Paginate(MakeDocument(WrapDirection.Both, TooWideFigure), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var second = LinesOf(ColumnsOf(page)[1]);

        await Assert.That(second.Count).IsEqualTo(TwoLines);
        await Assert.That(second[0].Y).IsEqualTo(TwoLineFigure);
        await Assert.That(second[0].X).IsEqualTo(0);
        await Assert.That(ColumnText(ColumnsOf(page)[1])).IsEqualTo(Lines(TwoLines, 'e'));
    }

    /// <summary>A part with twenty pixels of room beside it still holds text there, at the same height as the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APartWithTwentyPixelsOfRoomStillHoldsText()
    {
        var paginator = Paginate(MakeDocument(WrapDirection.Both, LeavesTwentyPixels), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var second = LinesOf(ColumnsOf(page)[1]);

        await Assert.That(second[0].Y).IsEqualTo(0);
        await Assert.That(second[0].X).IsEqualTo(RoomLeft);
        await Assert.That(second[0].Text.Length).IsEqualTo(TwoLines);
    }

    /// <summary>A part lower in the column leaves the lines above it where they are and moves the lines that would meet it below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APartLowerInTheColumnLeavesTheLinesAboveIt()
    {
        var paragraph = MakeParagraph(WrapDirection.None, WideFigure, FollowingLines);
        var document = TwoColumns(Document(LinesParagraph(1), paragraph));
        var paginator = Paginate(document, TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var second = LinesOf(ColumnsOf(page)[1]);

        await Assert.That(second.Count).IsEqualTo(TwoLines);
        await Assert.That(second[0].Y).IsEqualTo(0);
        await Assert.That(second[1].Y).IsEqualTo(OneLine + TwoLineFigure);
    }

    /// <summary>A figure that reaches into two later columns keeps the text of both of them below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryReachedColumnKeepsItsTextBelowTheFigure()
    {
        var paginator = Paginate(MakeDocument(WrapDirection.None, ThreeColumnFigure, ManyLines), ThreeColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(columns.Count).IsEqualTo(ThreeColumns);
        await Assert.That(LinesOf(columns[1])[0].Y).IsEqualTo(TwoLineFigure);
        await Assert.That(LinesOf(columns[ThreeColumns - 1])[0].Y).IsEqualTo(TwoLineFigure);
    }

    /// <summary>A figure with no room beside it in its own column moves its anchor line to the next column and is placed there, below the text the first column holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureWithNoRoomBesideItIsPlacedInTheColumnOfItsAnchorLine()
    {
        var paginator = Paginate(MakeAfterTextDocument(WrapDirection.Both, WideFigure), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);
        var host = HostOf(columns[1]);
        var top = -Canvas.GetTop(host);
        var figure = host.GetCharacterRect(FigureOffset);
        var first = LinesOf(columns[0]);
        var second = LinesOf(columns[1]);

        await Assert.That(first.Count).IsEqualTo(TwoLines);
        await Assert.That(figure.X).IsEqualTo(PageLeftInSecondColumn);
        await Assert.That(figure.Y - top).IsEqualTo(TwoLineFigure);
        await Assert.That(second[0].Y).IsEqualTo(0);
        await Assert.That(second[0].X).IsEqualTo(0);
        await Assert.That(second[0].Text).IsEqualTo(Lines(1, 'c'));
    }

    /// <summary>A figure that is wider than two columns and leaves no room in the second one either is placed in the column of its anchor line as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureWiderThanTwoColumnsIsPlacedInTheColumnOfItsAnchorLine()
    {
        var paginator = Paginate(MakeAfterTextDocument(WrapDirection.Both, TooWideFigure), TwoColumnPage, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);
        var host = HostOf(columns[1]);
        var top = -Canvas.GetTop(host);
        var figure = host.GetCharacterRect(FigureOffset);

        await Assert.That(LinesOf(columns[0]).Count).IsEqualTo(TwoLines);
        await Assert.That(figure.X).IsEqualTo(PageLeftInSecondColumn);
        await Assert.That(figure.Y - top).IsEqualTo(TwoLineFigure);
        await Assert.That(LinesOf(columns[1])[0].Text).IsEqualTo(Lines(1, 'c'));
    }

    /// <summary>Creates a document whose first paragraph starts with a figure that is wider than a column, on pages with columns.</summary>
    /// <param name="wrap">The sides of the figure that text flows around.</param>
    /// <param name="width">The width of the figure.</param>
    /// <param name="lines">The number of lines of the text that follows the figure.</param>
    /// <returns>The document.</returns>
    private static FlowDocument MakeDocument(WrapDirection wrap, double width, int lines = FollowingLines) =>
        TwoColumns(Document(MakeParagraph(wrap, width, lines)));

    /// <summary>Creates a document with a paragraph of two lines in front of the paragraph with the figure.</summary>
    /// <param name="wrap">The sides of the figure that text flows around.</param>
    /// <param name="width">The width of the figure.</param>
    /// <returns>The document.</returns>
    private static FlowDocument MakeAfterTextDocument(WrapDirection wrap, double width) =>
        TwoColumns(Document(LinesParagraph(TwoLines), MakeParagraph(wrap, width, FollowingLines)));

    /// <summary>Creates a paragraph that starts with a figure anchored to the left edge of the content.</summary>
    /// <param name="wrap">The sides of the figure that text flows around.</param>
    /// <param name="width">The width of the figure.</param>
    /// <param name="lines">The number of lines of the text that follows the figure.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph MakeParagraph(WrapDirection wrap, double width, int lines)
    {
        var paragraph = new Paragraph { Margin = default, MinOrphanLines = 1, MinWidowLines = 1 };
        var figure = new Figure
        {
            Width = new(width),
            Height = new(TwoLineFigure),
            HorizontalAnchor = FigureHorizontalAnchor.ContentLeft,
            WrapDirection = wrap,
            Margin = default,
            Padding = default,
        };
        figure.Blocks.Add(TextParagraph(FigureText));
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run(Lines(lines, 'c')));
        return paragraph;
    }

    /// <summary>Gives a document columns of one hundred pixels without a gap.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The document that was given.</returns>
    private static FlowDocument TwoColumns(FlowDocument document)
    {
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = 0;
        return document;
    }

    /// <summary>Records the visual lines a column shows: where each starts, relative to the top of the column, and what it holds.</summary>
    /// <param name="column">The column view.</param>
    /// <returns>The lines from top to bottom.</returns>
    private static List<DrawnLine> LinesOf(Canvas column)
    {
        var host = HostOf(column);
        var text = new TextRange(host.Document.ContentStart, host.Document.ContentEnd).Text;
        var top = -Canvas.GetTop(host);
        var bottom = top + column.Height;
        var lines = new List<DrawnLine>();
        var builder = new System.Text.StringBuilder();
        var lineY = double.NaN;
        var lineX = 0.0;
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] is '\r' or '\n')
            {
                continue;
            }

            var rect = host.GetCharacterRect(index);
            if (rect.Y < top - Tolerance || rect.Bottom > bottom + Tolerance)
            {
                continue;
            }

            if (double.IsNaN(lineY) || Math.Abs(rect.Y - lineY) > Tolerance)
            {
                Flush(lines, builder, lineX, lineY - top);
                lineY = rect.Y;
                lineX = rect.X;
            }

            _ = builder.Append(text[index]);
        }

        Flush(lines, builder, lineX, lineY - top);
        lines.Sort(static (first, second) => Math.Abs(first.Y - second.Y) > Tolerance ? first.Y.CompareTo(second.Y) : first.X.CompareTo(second.X));
        return lines;
    }

    /// <summary>Adds the text collected for a line.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="builder">The text of the line, which is emptied.</param>
    /// <param name="x">The left edge of the line.</param>
    /// <param name="y">The top of the line relative to the top of the column.</param>
    private static void Flush(List<DrawnLine> lines, System.Text.StringBuilder builder, double x, double y)
    {
        if (builder.Length == 0)
        {
            return;
        }

        lines.Add(new(x, y, builder.ToString()));
        _ = builder.Clear();
    }

    /// <summary>A visual line of a column.</summary>
    /// <param name="X">The left edge of the line.</param>
    /// <param name="Y">The top of the line relative to the top of the column.</param>
    /// <param name="Text">The text of the line.</param>
    private readonly record struct DrawnLine(double X, double Y, string Text);
}
