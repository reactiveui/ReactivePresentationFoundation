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

/// <summary>Measures the pagination of columns with floaters that continue in the next column, with deterministic character measurement.</summary>
public class FlowFloaterColumnBenchmarks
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

    /// <summary>The width of a floater.</summary>
    private const double FloaterWidth = 150;

    /// <summary>The number of paragraphs of the content of a floater, which has one line each.</summary>
    private const int FloaterParagraphs = 24;

    /// <summary>The number of paragraphs between two floaters.</summary>
    private const int FloaterEvery = 7;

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

    /// <summary>Gets or sets whether floaters wrap on both sides.</summary>
    [Params(false, true)]
    public bool Centered { get; set; }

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
            if (index % FloaterEvery == 0)
            {
                paragraph.Inlines.Add(MakeFloater(index));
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

    /// <summary>Creates a floater that is taller than what is left of a column most of the time.</summary>
    /// <param name="index">The index of the paragraph that holds the floater.</param>
    /// <returns>The floater.</returns>
    private Floater MakeFloater(int index)
    {
        var floater = new Floater { Width = FloaterWidth, HorizontalAlignment = Centered ? HorizontalAlignment.Center : HorizontalAlignment.Left };
        for (var line = 0; line < FloaterParagraphs; line++)
        {
            floater.Blocks.Add(new Paragraph(new Run(string.Create(CultureInfo.InvariantCulture, $"Floater {index} line {line}"))) { Margin = default });
        }

        return floater;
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
