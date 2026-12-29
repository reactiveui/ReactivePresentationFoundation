// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures pagination of paragraphs with competing keeps and line limits.</summary>
public class FlowParagraphKeepBenchmarks
{
    /// <summary>The paginator with its layout already computed.</summary>
    private DynamicDocumentPaginator _paginator = null!;

    /// <summary>The separate document with a page boundary inside a run.</summary>
    private DynamicDocumentPaginator _wrapped = null!;

    /// <summary>The backward position at that boundary.</summary>
    private TextPointer _edge = null!;

    /// <summary>The first word of the middle paragraph.</summary>
    private Run _run = null!;

    /// <summary>The two inputs used to force layout.</summary>
    private string[] _words = [];

    /// <summary>The current word index.</summary>
    private int _index;

    /// <summary>Gets or sets the number of lines in the middle paragraph.</summary>
    [Params(3, 32)]
    public int Lines { get; set; }

    /// <summary>Creates paragraphs with a heading and an indivisible successor.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int width = 200;
        const int height = 64;
        const int lineHeight = 16;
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
        const int minimum = 2;
        document.Blocks.Add(new Paragraph(new Run("heading")) { Margin = default, KeepWithNext = true });
        var paragraph = new Paragraph { Margin = default, KeepWithNext = true, MinOrphanLines = minimum };
        _words = ["abc", "def"];
        _run = new(_words[0]);
        paragraph.Inlines.Add(_run);
        for (var index = 1; index < Lines; index++)
        {
            paragraph.Inlines.Add(new LineBreak());
            paragraph.Inlines.Add(new Run("abc"));
        }

        document.Blocks.Add(paragraph);
        document.Blocks.Add(new Paragraph(new Run("abc\ndef")) { Margin = default, KeepTogether = true });
        _paginator = (DynamicDocumentPaginator)((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.IsBackgroundPaginationEnabled = false;
        _paginator.PageSize = new(width, height);
        _paginator.ComputePageCount();

        const int fontSize = 10;
        const int charactersPerPage = 160;
        var text = new Run(new string('x', charactersPerPage * Lines));
        var wrapped = new FlowDocument(new Paragraph(text) { Margin = default })
        {
            FontSize = fontSize,
            PageWidth = width,
            PageHeight = height,
            PagePadding = default,
            ColumnWidth = width,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        _wrapped = (DynamicDocumentPaginator)((IDocumentPaginatorSource)wrapped).DocumentPaginator;
        _wrapped.IsBackgroundPaginationEnabled = false;
        _wrapped.PageSize = new(width, height);
        _wrapped.ComputePageCount();
        _edge = text.ContentStart.GetPositionAtOffset(charactersPerPage, LogicalDirection.Backward)!;
    }

    /// <summary>Looks up a backward pointer at the first page break of a long run.</summary>
    /// <returns>The zero-based page number.</returns>
    [Benchmark]
    public int BoundaryPage() => _wrapped.GetPageNumber(_edge);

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
