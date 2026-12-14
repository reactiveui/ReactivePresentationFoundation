// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the pagination of a document with columns whose figures are wider than a column, with text beside them or with none, with deterministic character measurement.</summary>
[MemoryDiagnoser]
public class FlowFigureColumnBenchmarks
{
    /// <summary>The number of characters of a paragraph.</summary>
    private const int ParagraphLength = 190;

    /// <summary>The font size of the document.</summary>
    private const double TextSize = 10;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The width of a column: two columns and their gap fill a page.</summary>
    private const double ColumnWidth = 380;

    /// <summary>The gap between the columns.</summary>
    private const double ColumnGap = 16;

    /// <summary>The height of a figure.</summary>
    private const double FigureHeight = 120;

    /// <summary>The number of paragraphs between two figures.</summary>
    private const int FigureEvery = 5;

    /// <summary>The words that fill a paragraph.</summary>
    private const string Filler = "lorem ipsum ";

    /// <summary>The divisor that gives the middle.</summary>
    private const int Halves = 2;

    /// <summary>The number of leading characters that an edit replaces.</summary>
    private const int EditedPrefixLength = 10;

    /// <summary>The document.</summary>
    private FlowDocument _document = new();

    /// <summary>The paginator of the document.</summary>
    private DocumentPaginator _paginator = null!;

    /// <summary>The paragraph that the edit benchmark changes.</summary>
    private Run _edited = new();

    /// <summary>The counter that makes every edit a change.</summary>
    private int _edits;

    /// <summary>Gets or sets the number of paragraphs of the document.</summary>
    [Params(100, 500)]
    public int Paragraphs { get; set; }

    /// <summary>Gets or sets the width of a figure: 500 leaves room for text beside its part in the second column, 780 leaves none.</summary>
    [Params(500, 780)]
    public double FigureWidth { get; set; }

    /// <summary>Gets or sets the sides of a figure that text flows around.</summary>
    [Params(WrapDirection.Both, WrapDirection.None)]
    public WrapDirection Wrap { get; set; }

    /// <summary>Creates the document and installs the measurement service.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        _document = new FlowDocument { FontSize = TextSize, ColumnWidth = ColumnWidth, ColumnGap = ColumnGap };
        for (var index = 0; index < Paragraphs; index++)
        {
            var text = new StringBuilder(ParagraphLength + Filler.Length);
            _ = text.Append(CultureInfo.InvariantCulture, $"Paragraph {index} ");
            while (text.Length < ParagraphLength)
            {
                _ = text.Append(Filler);
            }

            var run = new Run(text.ToString(0, ParagraphLength));
            var paragraph = new Paragraph();
            if (index % FigureEvery == 0)
            {
                paragraph.Inlines.Add(MakeFigure());
            }

            paragraph.Inlines.Add(run);
            _document.Blocks.Add(paragraph);
            if (index == Paragraphs / Halves)
            {
                _edited = run;
            }
        }

        _paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
        _paginator.PageSize = new(PageWidth, PageHeight);
        _paginator.ComputePageCount();
    }

    /// <summary>Changes one paragraph in the middle and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditAndPaginate()
    {
        _edits++;
        _edited.Text = string.Create(CultureInfo.InvariantCulture, $"Changed {_edits} ") + _edited.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Builds every page of the document.</summary>
    /// <returns>The number of pages that were built.</returns>
    [Benchmark]
    public int BuildEveryPage()
    {
        var count = _paginator.PageCount;
        for (var number = 0; number < count; number++)
        {
            _paginator.GetPage(number).Dispose();
        }

        return count;
    }

    /// <summary>Creates a figure that is wider than a column and anchored to the content area.</summary>
    /// <returns>The figure.</returns>
    private Figure MakeFigure()
    {
        var figure = new Figure
        {
            Width = new(FigureWidth),
            Height = new(FigureHeight),
            HorizontalAnchor = FigureHorizontalAnchor.ContentLeft,
            WrapDirection = Wrap,
        };
        figure.Blocks.Add(new Paragraph(new Run("figure")));
        return figure;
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
