// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks page lookup in a figure against the finite WPF subpage.</summary>
[NotInParallel]
public sealed class FlowFigurePageTests
{
    /// <summary>The number of lines on a page.</summary>
    private const int PageLines = 4;

    /// <summary>The previous text service.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Uses deterministic glyph widths for pagination.</summary>
    [Before(Test)]
    public void SetUp()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the previous measurer.</summary>
    [After(Test)]
    public void TearDown() => TextServices.Measurer = _previous;

    /// <summary>Checks WPF page lookup for clipped lines when the anchor paragraph continues onto another page.</summary>
    /// <param name="visible">The number of complete lines that fit inside the figure.</param>
    /// <param name="split">Whether the anchor paragraph continues.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(2, true)]
    [Arguments(3, true)]
    [Arguments(PageLines, true)]
    [Arguments(1, false)]
    [Arguments(PageLines, false)]
    public async Task PageLookupDistinguishesClippedRunsFromFigureBoundaries(int visible, bool split)
    {
        const int lineHeight = 16;
        const int width = 200;
        const int height = PageLines * lineHeight;
        const int fontSize = 12;
        var figure = MakeFigure(visible == PageLines ? PageLines * height : Math.Max(1, visible * lineHeight));
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run(split ? "a\nb\nc\nd\ne\nf" : "a\nb\nc\nd"));
        var document = new FlowDocument
        {
            FontSize = fontSize,
            PageWidth = width,
            PageHeight = height,
            ColumnWidth = width,
            PagePadding = default,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        document.Blocks.Add(paragraph);
        document.Blocks.Add(new Paragraph(new Run("next")) { BreakPageBefore = true });
        var paginator = (DynamicDocumentPaginator)((IDocumentPaginatorSource)document).DocumentPaginator;
        paginator.PageSize = new(width, height);
        paginator.IsBackgroundPaginationEnabled = false;
        paginator.ComputePageCount();

        var index = 0;
        foreach (var block in figure.Blocks)
        {
            var expected = split && index >= Math.Max(1, visible) ? -1 : 0;
            var run = (Run)((Paragraph)block).Inlines.FirstInline!;
            await Assert.That(paginator.GetPageNumber(run.ContentStart)).IsEqualTo(expected).Because($"start of line {index}");
            await Assert.That(paginator.GetPageNumber(run.ContentEnd)).IsEqualTo(expected).Because($"end of line {index}");
            index++;
        }

        await Assert.That(paginator.GetPageNumber(figure.ContentEnd)).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(figure.ElementEnd)).IsEqualTo(0);
        if (!split)
        {
            const int completePages = 2;
            await Assert.That(paginator.PageCount).IsEqualTo(completePages);
            document.LineHeight = height;
            paginator.ComputePageCount();
            await Assert.That(paginator.PageCount).IsGreaterThan(completePages);
            document.LineHeight = lineHeight;
            paginator.ComputePageCount();
            await Assert.That(paginator.PageCount).IsEqualTo(completePages);
        }
    }

    /// <summary>Creates a figure containing ten paragraphs.</summary>
    /// <param name="height">The requested height.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(int height)
    {
        const int figureWidth = 60;
        const int figureLines = 10;
        var figure = new Figure
        {
            Width = new(figureWidth),
            Height = new(height),
            Margin = default,
            Padding = default,
            VerticalAnchor = FigureVerticalAnchor.ParagraphTop,
            CanDelayPlacement = false,
        };
        for (var line = 0; line < figureLines; line++)
        {
            figure.Blocks.Add(new Paragraph(new Run("abc")) { Margin = default });
        }

        return figure;
    }
}
