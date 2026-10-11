// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies figures: pixel and fractional widths and heights, the horizontal anchors, offsets, the wrap direction and the page anchors.</summary>
[NotInParallel]
public sealed class FlowFigureTests
{
    /// <summary>The width of the figures of most tests.</summary>
    private const double FigureWidth = 60;

    /// <summary>The offset of the first character after a figure that holds one paragraph of two characters.</summary>
    private const int AfterPair = PairLength;

    /// <summary>The number of characters of the text that wraps around the figure.</summary>
    private const int LongText = 100;

    /// <summary>The number of characters that fit beside a figure of sixty pixels in a column of 198 pixels.</summary>
    private const int BesideCount = 13;

    /// <summary>The number of lines that a figure of seventy pixels height takes beside the text.</summary>
    private const int BesideLines = 5;

    /// <summary>The left edge of a centered figure.</summary>
    private const double CenterLeft = (ContentWidth - FigureWidth) / 2;

    /// <summary>The distance a figure is moved by an offset.</summary>
    private const double Offset = 20;

    /// <summary>A height of five lines.</summary>
    private const double TallFigure = 70;

    /// <summary>A share of the width of the column.</summary>
    private const double Half = 0.5;

    /// <summary>A share of the width of the page.</summary>
    private const double Quarter = 0.25;

    /// <summary>The width of the page of the page anchor tests.</summary>
    private const double PageWidth = 300;

    /// <summary>The padding on the left and the right of the page of the page anchor tests.</summary>
    private const double SidePadding = 50;

    /// <summary>The width of a text of four characters.</summary>
    private const double FourCharacters = PairWidth + PairWidth;

    /// <summary>The number of different digits.</summary>
    private const int DigitCount = 10;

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

    /// <summary>A figure with a pixel width sits at the left of the content and the text flows beside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelWidthFigureWrapsTextBesideIt()
    {
        var editor = Create(Document(Anchored(MakeFigure(FigureWidth, "ab"), Digits(LongText))));

        var content = editor.GetCharacterRect(0);
        var beside = editor.GetCharacterRect(AfterPair);
        var below = editor.GetCharacterRect(AfterPair + BesideCount);

        await Assert.That(content.X).IsEqualTo(Inset);
        await Assert.That(beside.X).IsEqualTo(Inset + FigureWidth);
        await Assert.That(beside.Y).IsEqualTo(Inset);
        await Assert.That(below.X).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>The content of a figure is part of the text of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureContentIsPartOfTheDocumentText()
    {
        var document = Document(Anchored(MakeFigure(FigureWidth, "ab"), "xy"));
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).StartsWith("ab");
        await Assert.That(text.IndexOf("xy", StringComparison.Ordinal)).IsEqualTo(AfterPair);
    }

    /// <summary>A figure anchored to the right of the content sits at the right edge and the text flows to its left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentRightAnchorPlacesTheFigureAtTheRightEdge()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalAnchor = FigureHorizontalAnchor.ContentRight;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + ContentWidth - FigureWidth);
        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset);
    }

    /// <summary>A figure anchored to the center of the content sits in the middle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentCenterAnchorPlacesTheFigureInTheMiddle()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalAnchor = FigureHorizontalAnchor.ContentCenter;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + CenterLeft);
    }

    /// <summary>With one column, the column anchors place a figure where the content anchors do.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnAnchorsMatchContentAnchorsInOneColumn()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalAnchor = FigureHorizontalAnchor.ColumnRight;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + ContentWidth - FigureWidth);
    }

    /// <summary>The horizontal offset moves the figure and the area text flows around.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalOffsetMovesTheFigure()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalOffset = Offset;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + Offset);
        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset + Offset + FigureWidth);
    }

    /// <summary>The vertical offset moves the figure down from the line of its anchor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalOffsetMovesTheFigureDown()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.VerticalOffset = LineHeight;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset + LineHeight);
        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset);
        await Assert.That(editor.GetCharacterRect(AfterPair).Y).IsEqualTo(Inset);
    }

    /// <summary>A figure that text does not flow around keeps the text below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapNoneKeepsTheTextBelowTheFigure()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.WrapDirection = WrapDirection.None;
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        var below = editor.GetCharacterRect(AfterPair);

        await Assert.That(below.X).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>Text that flows around the left side only has no room beside a figure at the left edge, and some beside one at the right edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapLeftUsesOnlyTheLeftSide()
    {
        var atLeft = MakeFigure(FigureWidth, "ab");
        atLeft.WrapDirection = WrapDirection.Left;
        var atRight = MakeFigure(FigureWidth, "ab");
        atRight.WrapDirection = WrapDirection.Left;
        atRight.HorizontalAnchor = FigureHorizontalAnchor.ContentRight;
        var leftEditor = Create(Document(Anchored(atLeft, Digits(LongText))));
        var rightEditor = Create(Document(Anchored(atRight, Digits(LongText))));

        await Assert.That(leftEditor.GetCharacterRect(AfterPair).Y).IsEqualTo(Inset + LineHeight);
        await Assert.That(rightEditor.GetCharacterRect(AfterPair).Y).IsEqualTo(Inset);
        await Assert.That(rightEditor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset);
    }

    /// <summary>A width that is a share of the content is that share of the width of the column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentFractionIsAShareOfTheContentWidth()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.Width = new(Half, FigureUnitType.Content);
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset + (ContentWidth * Half));
    }

    /// <summary>A width that is a share of a column is that share of the width of the column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnFractionIsAShareOfTheColumnWidth()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.Width = new(Half, FigureUnitType.Column);
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset + (ContentWidth * Half));
    }

    /// <summary>A width that is a share of the page is that share of the width of the page, which is the width of the column in a document that has no pages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageFractionIsAShareOfThePageWidth()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.Width = new(Quarter, FigureUnitType.Page);
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect(AfterPair).X).IsEqualTo(Inset + (ContentWidth * Quarter));
    }

    /// <summary>A figure without a width is as wide as its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticWidthShrinksToTheContent()
    {
        var figure = new Figure();
        figure.Blocks.Add(TextParagraph("abcd"));
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        await Assert.That(editor.GetCharacterRect("abcd".Length + "\r\n".Length).X).IsEqualTo(Inset + FourCharacters);
    }

    /// <summary>A pixel height keeps the text beside the figure for that height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelHeightExtendsTheArea()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.Height = new(TallFigure);
        var editor = Create(Document(Anchored(figure, Digits(LongText))));

        var last = editor.GetCharacterRect(AfterPair + (BesideLines * BesideCount) - 1);
        var below = editor.GetCharacterRect(AfterPair + (BesideLines * BesideCount));

        await Assert.That(last.X).IsGreaterThanOrEqualTo(Inset + FigureWidth);
        await Assert.That(below.X).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + TallFigure);
    }

    /// <summary>A figure anchored to the left of the page sits in the left margin of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageLeftAnchorSitsInTheMarginOfThePage()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalAnchor = FigureHorizontalAnchor.PageLeft;
        var document = Document(Anchored(figure, "xy"));
        document.PagePadding = new(SidePadding, 0, SidePadding, 0);
        var paginator = PaginatorOf(document);
        paginator.PageSize = new(PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(host.GetCharacterRect(0).X).IsEqualTo(-SidePadding);
        await Assert.That(host.GetCharacterRect(AfterPair).X).IsEqualTo(FigureWidth - SidePadding);
    }

    /// <summary>A figure anchored to the right of the page sits in the right margin of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageRightAnchorSitsAtTheRightEdgeOfThePage()
    {
        var figure = MakeFigure(FigureWidth, "ab");
        figure.HorizontalAnchor = FigureHorizontalAnchor.PageRight;
        var document = Document(Anchored(figure, "xy"));
        document.PagePadding = new(SidePadding, 0, SidePadding, 0);
        var paginator = PaginatorOf(document);
        paginator.PageSize = new(PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(host.GetCharacterRect(0).X).IsEqualTo(PageWidth - SidePadding - FigureWidth);
        await Assert.That(host.GetCharacterRect(AfterPair).X).IsEqualTo(0);
    }

    /// <summary>Creates a figure that holds one paragraph for each text.</summary>
    /// <param name="width">The width of the figure in pixels.</param>
    /// <param name="texts">The texts of the paragraphs.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(double width, params string[] texts)
    {
        var figure = new Figure { Width = new(width) };
        foreach (var text in texts)
        {
            figure.Blocks.Add(TextParagraph(text));
        }

        return figure;
    }

    /// <summary>Creates a paragraph that starts with a figure and goes on with a text.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="text">The text that follows the anchor.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Anchored(Figure figure, string text)
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }

    /// <summary>Creates a text of digits without spaces.</summary>
    /// <param name="count">The number of characters.</param>
    /// <returns>The text.</returns>
    private static string Digits(int count)
    {
        var builder = new System.Text.StringBuilder();
        for (var index = 0; index < count; index++)
        {
            _ = builder.Append((char)('0' + (index % DigitCount)));
        }

        return builder.ToString();
    }
}
