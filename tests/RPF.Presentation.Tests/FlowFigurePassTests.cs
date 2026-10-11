// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the passes of a pagination that moves figures lay out one copy of the document again and do not copy it again.</summary>
[NotInParallel]
public sealed class FlowFigurePassTests
{
    /// <summary>The number of paragraphs of the document.</summary>
    private const int Paragraphs = 24;

    /// <summary>The number of paragraphs between two figures.</summary>
    private const int FigureEvery = 4;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int ParagraphLines = 3;

    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The gap between two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>The width of a page of two columns.</summary>
    private const double PageWidth = 210;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The width of a figure, which is wider than a column.</summary>
    private const double FigureWidth = 150;

    /// <summary>The height of a figure.</summary>
    private const double FigureHeight = 60;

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

    /// <summary>A pagination in which figures move lays the blocks out more than once and makes the copy of the document once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigurePassesShareOneCopyOfTheDocument()
    {
        var document = CreateDocument();
        var paginator = Paginate(document, PageWidth, PageHeight);
        var hosts = FlowInternals.DocumentHostCount;
        var blocks = FlowInternals.LaidOutBlockCount;

        var pages = paginator.PageCount;

        await Assert.That(pages).IsGreaterThan(1);
        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsGreaterThan(Paragraphs);
        await Assert.That(FlowInternals.DocumentHostCount - hosts).IsEqualTo(1);
    }

    /// <summary>Creates a document of two columns with figures that are wider than a column.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument()
    {
        var document = new FlowDocument { ColumnWidth = ColumnWidth, ColumnGap = ColumnGap };
        for (var index = 0; index < Paragraphs; index++)
        {
            var paragraph = new Paragraph { Margin = default };
            if (index % FigureEvery == 0)
            {
                var figure = new Figure
                {
                    Width = new(FigureWidth),
                    Height = new(FigureHeight),
                    HorizontalAnchor = FigureHorizontalAnchor.ContentLeft,
                    WrapDirection = WrapDirection.Both,
                };
                figure.Blocks.Add(TextParagraph("fig"));
                paragraph.Inlines.Add(figure);
            }

            paragraph.Inlines.Add(new Run(Lines(ParagraphLines, (char)('a' + (index % ParagraphLines)))));
            document.Blocks.Add(paragraph);
        }

        return document;
    }
}
