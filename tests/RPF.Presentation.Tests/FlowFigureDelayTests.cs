// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies figures that do not fit the rest of their column: a delayable figure moves to the next column, the others stay with the anchor.</summary>
[NotInParallel]
public sealed class FlowFigureDelayTests
{
    /// <summary>The width of the pages of the tests: room for one column of twenty characters.</summary>
    private const double PageWidth = 200;

    /// <summary>The width of the figures.</summary>
    private const double FigureWidth = 60;

    /// <summary>The height of the figure that moves to the next column: two lines.</summary>
    private const double TwoLineFigure = 28;

    /// <summary>The number of characters of three full lines of the page.</summary>
    private const int ThreeLinesOfText = 60;

    /// <summary>The number of pages of the document in which the figure moves to the next column.</summary>
    private const int TwoPages = 2;

    /// <summary>The length of the break that ends a paragraph.</summary>
    private const int BreakLength = 2;

    /// <summary>The offset of the first character of the figure that follows three lines of text and their paragraph break.</summary>
    private const int FigureOffset = ThreeLinesOfText + BreakLength;

    /// <summary>The offset of the first character of the text after the figure.</summary>
    private const int AfterFigure = FigureOffset + PairLength;

    /// <summary>The top of the line that holds the anchor of the figure in the tests of the next column.</summary>
    private const double AnchorLine = 42;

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

    /// <summary>A figure that does not fit what is left of its column moves to the top of the next column while the text goes on in the first one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADelayableFigureMovesToTheNextColumn()
    {
        var document = Document(TextParagraph(new('a', ThreeLinesOfText)), Anchored(MakeTwoLineFigure(true), "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(host.GetCharacterRect(AfterFigure).Y).IsEqualTo(AnchorLine);
        await Assert.That(host.GetCharacterRect(FigureOffset).Y).IsEqualTo(FourLinePage);
    }

    /// <summary>A figure that cannot be delayed stays beside its anchor even when it reaches below the column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFigureThatCannotBeDelayedStaysWithItsAnchor()
    {
        var document = Document(TextParagraph(new('a', ThreeLinesOfText)), Anchored(MakeTwoLineFigure(false), "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(paginator.PageCount).IsEqualTo(1);
        await Assert.That(host.GetCharacterRect(FigureOffset).Y).IsEqualTo(AnchorLine);
    }

    /// <summary>Creates a figure without margin, border and padding that is anchored vertically.</summary>
    /// <param name="height">The height of the figure.</param>
    /// <param name="anchor">The vertical anchor.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(double height, FigureVerticalAnchor anchor)
    {
        var figure = new Figure
        {
            Width = new(FigureWidth),
            Height = new(height),
            Margin = default,
            Padding = default,
            VerticalAnchor = anchor,
        };
        figure.Blocks.Add(TextParagraph("ab"));
        return figure;
    }

    /// <summary>Creates a figure of two lines that is anchored to its paragraph.</summary>
    /// <param name="canDelay">Whether the figure may move to the next column.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeTwoLineFigure(bool canDelay)
    {
        var figure = MakeFigure(TwoLineFigure, FigureVerticalAnchor.ParagraphTop);
        figure.CanDelayPlacement = canDelay;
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
