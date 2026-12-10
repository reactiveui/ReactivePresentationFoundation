// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies figures wider than a column on a page with columns: the anchors refer to the page, and the text of the columns the figure reaches into flows around it.</summary>
[NotInParallel]
public sealed class FlowFigureSpanTests
{
    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The width of the pages: two columns without a gap.</summary>
    private const double PageWidth = 200;

    /// <summary>The width of the figures that reach into the second column.</summary>
    private const double WideFigure = 150;

    /// <summary>The height of a figure of one line.</summary>
    private const double OneLine = 14;

    /// <summary>The height of the figures that reach into the next column: two lines.</summary>
    private const double TwoLineFigure = 28;

    /// <summary>The offset of the first character after the figure and the paragraph of its content.</summary>
    private const int AfterFigure = PairLength;

    /// <summary>The number of lines of the text that follows the figure.</summary>
    private const int FollowingLines = 6;

    /// <summary>The number of characters of a line.</summary>
    private const int LineLength = 10;

    /// <summary>The number of characters of a line beside the part of the figure in the second column.</summary>
    private const int ShortLength = 5;

    /// <summary>The number of columns of a page.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of lines of two lines of text.</summary>
    private const int TwoLineCount = 2;

    /// <summary>The number of lines of the second column.</summary>
    private const int ThreeLineCount = 3;

    /// <summary>The divisor that gives half.</summary>
    private const double Halves = 2;

    /// <summary>The length of the break that ends a paragraph.</summary>
    private const int BreakLength = 2;

    /// <summary>The number of lines of the text in front of the column break.</summary>
    private const int LinesBeforeBreak = 3;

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

    /// <summary>The text of the second column flows beside the part of the figure that reaches into it, at the same height as the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextOfTheNextColumnFlowsBesideTheReachingFigure()
    {
        var paginator = Paginate(MakeDocument(), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);
        var host = HostOf(columns[1]);
        var top = -Canvas.GetTop(host);

        var first = host.GetCharacterRect(AfterFigure + (LineLength * TwoLineCount));
        var second = host.GetCharacterRect(AfterFigure + (LineLength * TwoLineCount) + ShortLength);
        var below = host.GetCharacterRect(AfterFigure + (LineLength * ThreeLineCount));

        await Assert.That(columns.Count).IsEqualTo(ColumnCount);
        await Assert.That(first.X).IsEqualTo(WideFigure - ColumnWidth);
        await Assert.That(first.Y - top).IsEqualTo(0);
        await Assert.That(second.X).IsEqualTo(WideFigure - ColumnWidth);
        await Assert.That(second.Y - top).IsEqualTo(LineHeight);
        await Assert.That(below.X).IsEqualTo(0);
        await Assert.That(below.Y - top).IsEqualTo(TwoLineFigure);
        await Assert.That(ColumnText(columns[1])).IsEqualTo(Lines(ThreeLineCount, 'e'));
    }

    /// <summary>A figure that leaves no room beside it in its column moves with its text to the next column, and nothing is lost.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureWithNoRoomBesideItKeepsItsTextWithIt()
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(MakeFigure(FigureHorizontalAnchor.ContentLeft, TwoLineFigure, WideFigure));
        paragraph.Inlines.Add(new Run(Lines(FollowingLines - TwoLineCount, 'c')));
        var paginator = Paginate(TwoColumns(Document(LinesParagraph(TwoLineCount), paragraph)), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(ColumnText(columns[1])).IsEqualTo(FigureText + Lines(TwoLineCount, 'c'));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLineCount, 'e'));
    }

    /// <summary>The figure is drawn over the width it has, also where it reaches past its column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFigureIsNotClippedAtItsColumn()
    {
        var paginator = Paginate(MakeDocument(), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(columns[0].Clip is not null).IsTrue();
        await Assert.That(columns[0].Clip!.Bounds.Right >= WideFigure).IsTrue();
        await Assert.That(columns[0].Clip!.Bounds.Left <= 0).IsTrue();
    }

    /// <summary>A figure anchored to the right edge of the content, in the second column, reaches into the first one and sits below the text that column already holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureReachingBackStaysBelowTheTextOfTheEarlierColumn()
    {
        var second = TextParagraph(Lines(1, 'x'));
        second.BreakColumnBefore = true;
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(MakeFigure(FigureHorizontalAnchor.ContentRight, OneLine, WideFigure));
        paragraph.Inlines.Add(new Run(Lines(1, 'c')));
        var paginator = Paginate(TwoColumns(Document(LinesParagraph(LinesBeforeBreak), second, paragraph)), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);
        var host = HostOf(columns[1]);
        var top = -Canvas.GetTop(host);
        var figure = host.GetCharacterRect((LineLength * LinesBeforeBreak) + BreakLength + LineLength + BreakLength);

        await Assert.That(figure.Y - top).IsEqualTo(LinesBeforeBreak * LineHeight);
        await Assert.That(figure.X).IsEqualTo(PageWidth - WideFigure - ColumnWidth);
    }

    /// <summary>A figure anchored to the left edge of the content, in the second column, is placed at the left edge of the page and not of its column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentAnchorsReferToTheWholeContentArea()
    {
        var second = TextParagraph(Lines(1, 'x'));
        second.BreakColumnBefore = true;
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(MakeFigure(FigureHorizontalAnchor.ContentLeft, OneLine, ColumnWidth / Halves));
        paragraph.Inlines.Add(new Run(Lines(1, 'c')));
        var paginator = Paginate(TwoColumns(Document(LinesParagraph(LinesBeforeBreak), second, paragraph)), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[1]);

        var figure = host.GetCharacterRect((LineLength * LinesBeforeBreak) + BreakLength + LineLength + BreakLength);

        await Assert.That(figure.X).IsEqualTo(-ColumnWidth);
    }

    /// <summary>Creates a document whose only paragraph starts with a figure that is wider than a column and holds six lines of text, on pages with two columns.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument MakeDocument()
    {
        var paragraph = new Paragraph { Margin = default, MinOrphanLines = 1, MinWidowLines = 1 };
        paragraph.Inlines.Add(MakeFigure(FigureHorizontalAnchor.ContentLeft, TwoLineFigure, WideFigure));
        paragraph.Inlines.Add(new Run(Lines(FollowingLines, 'c')));
        return TwoColumns(Document(paragraph));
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

    /// <summary>Creates a figure without margin, border and padding that text flows around on both sides.</summary>
    /// <param name="anchor">The horizontal anchor of the figure.</param>
    /// <param name="height">The height of the figure.</param>
    /// <param name="width">The width of the figure.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(FigureHorizontalAnchor anchor, double height, double width)
    {
        var figure = new Figure
        {
            Width = new(width),
            Height = new(height),
            HorizontalAnchor = anchor,
            WrapDirection = WrapDirection.Both,
            Margin = default,
            Padding = default,
        };
        figure.Blocks.Add(TextParagraph(FigureText));
        return figure;
    }
}
