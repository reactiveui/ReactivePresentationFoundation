// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures page lookup inside a figure anchored to a paragraph spanning pages.</summary>
public class FlowFigurePageBenchmarks
{
    /// <summary>The paginator with its layout already computed.</summary>
    private DynamicDocumentPaginator _paginator = null!;

    /// <summary>The last run in the figure.</summary>
    private TextPointer _position = null!;

    /// <summary>Gets or sets the paragraph count for visible and clipped content.</summary>
    [Params(2, 10)]
    public int Lines { get; set; }

    /// <summary>Creates the figure and paginates the surrounding paragraph.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int width = 200;
        const int height = 64;
        const int lineHeight = 16;
        const int figureWidth = 60;
        TextServices.Measurer = new CharacterMeasurer();
        var document = new FlowDocument
        {
            PageWidth = width,
            PageHeight = height,
            PagePadding = new(0),
            ColumnWidth = width,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        var figure = new Figure
        {
            Width = new(figureWidth),
            Height = new(height),
            VerticalAnchor = FigureVerticalAnchor.ParagraphTop,
            CanDelayPlacement = false,
            Margin = new(0),
            Padding = new(0)
        };
        for (var index = 0; index < Lines; index++)
        {
            var run = new Run("abc");
            figure.Blocks.Add(new Paragraph(run) { Margin = new(0) });
        }

        var paragraph = new Paragraph { Margin = new(0) };
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run("a\nb\nc\nd\ne\nf"));
        document.Blocks.Add(paragraph);
        _position = ((Run)((Paragraph)figure.Blocks.LastBlock!).Inlines.LastInline!).ContentStart;
        _paginator = (DynamicDocumentPaginator)((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.IsBackgroundPaginationEnabled = false;
        _paginator.PageSize = new(width, height);
        _paginator.ComputePageCount();
    }

    /// <summary>Gets the page of the last run.</summary>
    /// <returns>The page number or -1 when clipped.</returns>
    [Benchmark]
    public int Lookup() => _paginator.GetPageNumber(_position);

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
