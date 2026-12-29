// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies figures that are taller than the page. WPF never splits a figure across pages (<c>FigureParagraph</c> formats the content as one subpage of finite height and
/// destroys the break record) and limits its height to the content area of the page (<c>FigureParagraph.LimitTotalHeightFromAnchor</c>), so the content that does not fit is clipped.
/// </summary>
[NotInParallel]
public sealed class FlowFigureTallTests
{
    /// <summary>The width of the pages of the tests: room for one column of twenty characters.</summary>
    private const double PageWidth = 200;

    /// <summary>The width of the figures.</summary>
    private const double FigureWidth = 60;

    /// <summary>The number of paragraphs in the figure: ten lines, which is more than a page of four lines holds.</summary>
    private const int FigureLines = 10;

    /// <summary>The number of characters of the text that follows the figure.</summary>
    private const int FollowingCharacters = 80;

    /// <summary>The number of UTF-16 units of a paragraph of the figure: three characters and a paragraph break.</summary>
    private const int ParagraphUnits = 5;

    /// <summary>The number of UTF-16 units of the content of the figure.</summary>
    private const int FigureTextLength = FigureLines * ParagraphUnits;

    /// <summary>The offset of the first character of the text that follows the figure.</summary>
    private const int AfterFigure = FigureTextLength;

    /// <summary>The number of characters of a line beside the figure in a column of twenty characters.</summary>
    private const int BesideCount = 14;

    /// <summary>The number of lines of a page.</summary>
    private const int PageLines = 4;

    /// <summary>The offset of the first character of the text that returns to the left edge when the figure ends at the bottom of a page of four lines.</summary>
    private const int BelowTheFigure = AfterFigure + (PageLines * BesideCount);

    /// <summary>The height of the margin above and below the figure of the margin test.</summary>
    private const double FigureMargin = 7;

    /// <summary>The number of lines of the long figure of the editor test, which is taller than the 1056 pixels that a document without pages assumes.</summary>
    private const int LongFigureLines = 80;

    /// <summary>The number of characters of the text beside the long figure of the editor test: more lines than the figure has.</summary>
    private const int LongText = 1300;

    /// <summary>The height of a line.</summary>
    private const double Line = 14;

    /// <summary>The number of pages of a document whose text goes on below the figure.</summary>
    private const int TwoPages = 2;

    /// <summary>The number of paragraphs of the small figure.</summary>
    private const int SmallFigureLines = 2;

    /// <summary>The number of paragraphs of the figure that is delayed.</summary>
    private const int DelayedFigureLines = 3;

    /// <summary>The number of characters of three full lines of the page.</summary>
    private const int ThreeLinesOfText = 60;

    /// <summary>The length of the break that ends a paragraph.</summary>
    private const int BreakLength = 2;

    /// <summary>The position of the first offset of a column among the values that the description of a column lists.</summary>
    private const int StartValue = 2;

    /// <summary>The position of the bottom of a column among the values that the description of a column lists.</summary>
    private const int BottomValue = 1;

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

    /// <summary>A figure whose height is larger than the content area is limited to the content area: the text goes back to the left edge below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureWithALargeHeightIsLimitedToTheContentArea()
    {
        var document = Document(Anchored(MakeFigure(new(FigureLines * FourLinePage), FigureLines, 0), BreakableText(FollowingCharacters, BesideCount)));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(host.GetCharacterRect(AfterFigure).X).IsEqualTo(FigureWidth);
        await Assert.That(host.GetCharacterRect(AfterFigure).X).IsGreaterThan(0);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).X).IsEqualTo(0);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).Y).IsEqualTo(FourLinePage);
        await Assert.That(FirstBandBottom(paginator)).IsEqualTo(FourLinePage);
    }

    /// <summary>A figure never continues on the next page: no column after the first shows the text of its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureIsNotSplitAcrossPages()
    {
        var document = Document(Anchored(MakeFigure(new(FigureLines * FourLinePage), FigureLines, 0), BreakableText(FollowingCharacters, BesideCount)));
        var paginator = Paginate(document, PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsGreaterThan(1);
        var starts = BandTextStarts(paginator);
        for (var band = 0; band < starts.Length; band++)
        {
            await Assert.That(starts[band]).IsGreaterThanOrEqualTo(AfterFigure).Because($"the band {band} starts inside the content of the figure");
        }
    }

    /// <summary>A figure whose height follows its content is limited to the content area as well, so the column keeps the height of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureWhoseHeightFollowsItsContentIsLimitedToTheContentArea()
    {
        var document = Document(Anchored(MakeFigure(new(1, FigureUnitType.Auto), FigureLines, 0), BreakableText(FollowingCharacters, BesideCount)));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(FirstBandBottom(paginator)).IsEqualTo(FourLinePage);
        await Assert.That(host.GetCharacterRect(AfterFigure).X).IsEqualTo(FigureWidth);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).X).IsEqualTo(0);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).Y).IsEqualTo(FourLinePage);
        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
    }

    /// <summary>The margins of a figure that follows its content count against the content area: figure and margins together are as high as the column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheMarginsOfAFigureCountAgainstTheContentArea()
    {
        var document = Document(Anchored(MakeFigure(new(1, FigureUnitType.Auto), FigureLines, FigureMargin), BreakableText(FollowingCharacters, BesideCount)));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(FirstBandBottom(paginator)).IsEqualTo(FourLinePage);
        await Assert.That(host.GetCharacterRect(AfterFigure).X).IsEqualTo(FigureWidth);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).X).IsEqualTo(0);
        await Assert.That(host.GetCharacterRect(BelowTheFigure).Y).IsEqualTo(FourLinePage);
    }

    /// <summary>A figure that fits the content area and the text beside it is not changed by the limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureThatFitsTheContentAreaKeepsItsContentHeight()
    {
        var document = Document(Anchored(MakeFigure(new(1, FigureUnitType.Auto), SmallFigureLines, 0), BreakableText(FollowingCharacters, BesideCount)));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);
        const int figureText = SmallFigureLines * ParagraphUnits;
        const int below = figureText + (SmallFigureLines * BesideCount);

        await Assert.That(host.GetCharacterRect(below).X).IsEqualTo(0);
        await Assert.That(host.GetCharacterRect(below).Y).IsEqualTo(SmallFigureLines * Line);
    }

    /// <summary>A document that is not shown in pages does not limit a figure that follows its content to the height of a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADocumentWithoutPagesDoesNotLimitAFigureThatFollowsItsContent()
    {
        var document = Document(Anchored(MakeFigure(new(1, FigureUnitType.Auto), LongFigureLines, 0), BreakableText(LongText, BesideCount)));
        var editor = Create(document);
        const int after = LongFigureLines * ParagraphUnits;
        const int below = after + LongText;
        var left = editor.GetCharacterRect(0).X;
        var firstAtLeft = -1;
        for (var offset = after; offset < below; offset++)
        {
            if (Math.Abs(editor.GetCharacterRect(offset).X - left) < Tolerance)
            {
                firstAtLeft = offset;
                break;
            }
        }

        await Assert.That(firstAtLeft).IsGreaterThan(after);
        await Assert.That(editor.GetCharacterRect(firstAtLeft).Y).IsGreaterThanOrEqualTo(LongFigureLines * Line);
    }

    /// <summary>A figure that does not fit what is left of its column and may be delayed moves whole to the next column; it is not cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADelayedFigureMovesWholeToTheNextColumn()
    {
        var figure = MakeFigure(new(DelayedFigureLines * Line), DelayedFigureLines, 0);
        figure.CanDelayPlacement = true;
        var document = Document(TextParagraph(new('a', ThreeLinesOfText)), Anchored(figure, "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);
        const int figureOffset = ThreeLinesOfText + BreakLength;

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(host.GetCharacterRect(figureOffset).Y).IsEqualTo(FourLinePage);
        await Assert.That(host.GetCharacterRect(figureOffset + ParagraphUnits).Y).IsEqualTo(FourLinePage + Line);
    }

    /// <summary>Gets the bottom of the first column of a paginator.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The bottom of the first band in document coordinates.</returns>
    private static double FirstBandBottom(DocumentPaginator paginator)
    {
        _ = paginator.PageCount;
        var first = FlowInternals.DescribeColumns(paginator).Split('\n')[0].Split(' ');
        return double.Parse(first[BottomValue], CultureInfo.InvariantCulture);
    }

    /// <summary>Gets the first text offset of every column of a paginator.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The offsets in order.</returns>
    private static int[] BandTextStarts(DocumentPaginator paginator)
    {
        _ = paginator.PageCount;
        var lines = FlowInternals.DescribeColumns(paginator).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var starts = new int[lines.Length];
        for (var index = 0; index < lines.Length; index++)
        {
            starts[index] = int.Parse(lines[index].Split(' ')[StartValue], CultureInfo.InvariantCulture);
        }

        return starts;
    }

    /// <summary>Creates a figure without border and padding that holds paragraphs of three characters.</summary>
    /// <param name="height">The height of the figure.</param>
    /// <param name="lines">The number of paragraphs.</param>
    /// <param name="margin">The margin above and below the figure.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(FigureLength height, int lines, double margin)
    {
        var figure = new Figure
        {
            Width = new(FigureWidth),
            Height = height,
            Margin = new(0, margin, 0, margin),
            Padding = default,
            VerticalAnchor = FigureVerticalAnchor.ParagraphTop,
            CanDelayPlacement = false,
        };
        for (var index = 0; index < lines; index++)
        {
            figure.Blocks.Add(TextParagraph($"ab{(char)('a' + (index % FigureLines))}"));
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
}
