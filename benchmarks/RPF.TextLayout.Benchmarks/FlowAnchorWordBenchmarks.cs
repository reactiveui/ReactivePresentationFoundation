// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures pagination of words beside a figure or centered floater.</summary>
public class FlowAnchorWordBenchmarks
{
    /// <summary>The paginator with its layout already computed.</summary>
    private DynamicDocumentPaginator _paginator = null!;

    /// <summary>The word following the anchor.</summary>
    private Run _run = null!;

    /// <summary>The two inputs used to force layout.</summary>
    private string[] _words = [];

    /// <summary>The current word index.</summary>
    private int _index;

    /// <summary>Gets or sets whether to center a floater instead of placing a figure at the side.</summary>
    [Params(false, true)]
    public bool Center { get; set; }

    /// <summary>Gets or sets the length of the word.</summary>
    [Params(8, 32)]
    public int Length { get; set; }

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
        AnchoredBlock figure = Center ? new Floater { Width = figureWidth, HorizontalAlignment = HorizontalAlignment.Center, Margin = default, Padding = default } : new Figure
        {
            Width = new(figureWidth),
            Height = new(height),
            VerticalAnchor = FigureVerticalAnchor.ParagraphTop,
            CanDelayPlacement = false,
            Margin = new(0),
            Padding = new(0)
        };
        for (var index = 0; index < height / lineHeight; index++)
        {
            var run = new Run("abc");
            figure.Blocks.Add(new Paragraph(run) { Margin = new(0) });
        }

        var paragraph = new Paragraph { Margin = new(0) };
        paragraph.Inlines.Add(figure);
        _words = [new('x', Length), new('y', Length)];
        _run = new(_words[0]);
        paragraph.Inlines.Add(_run);
        document.Blocks.Add(paragraph);
        _paginator = (DynamicDocumentPaginator)((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.IsBackgroundPaginationEnabled = false;
        _paginator.PageSize = new(width, height);
        _paginator.ComputePageCount();
    }

    /// <summary>Changes one word and paginates the document.</summary>
    /// <returns>The page count.</returns>
    [Benchmark]
    public int Paginate()
    {
        _index ^= 1;
        _run.Text = _words[_index];
        _paginator.ComputePageCount();
        return _paginator.PageCount;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
