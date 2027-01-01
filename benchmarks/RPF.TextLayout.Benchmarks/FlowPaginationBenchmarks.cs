// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the pagination of a flow document and the building of its pages with deterministic character measurement.</summary>
public class FlowPaginationBenchmarks
{
    /// <summary>The number of characters of a paragraph.</summary>
    private const int ParagraphLength = 190;

    /// <summary>The font size of the document.</summary>
    private const double TextSize = 10;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The words that fill a paragraph.</summary>
    private const string Filler = "lorem ipsum ";

    /// <summary>The divisor that gives the middle, and the factor that makes a column wider than a page.</summary>
    private const int Halves = 2;

    /// <summary>The number of leading characters that an edit replaces.</summary>
    private const int EditedPrefixLength = 10;

    /// <summary>The divisor that gives the tenth of the document at its end.</summary>
    private const int Tenths = 10;

    /// <summary>The document.</summary>
    private FlowDocument _document = new();

    /// <summary>The paginator of the document.</summary>
    private DocumentPaginator _paginator = null!;

    /// <summary>The paragraph that the edit benchmark changes.</summary>
    private Run _edited = new();

    /// <summary>The paragraph at the start, whose edit leaves nothing to reuse and so measures a full pagination.</summary>
    private Run _first = new();

    /// <summary>The paragraph near the end, whose edit leaves nearly all of the earlier pagination to reuse.</summary>
    private Run _late = new();

    /// <summary>Whether the comparison workload has installed its listener.</summary>
    private bool _listening;

    /// <summary>Alternates a single digit so repeated edits preserve the paragraph length.</summary>
    private int _editDigit;

    /// <summary>Gets or sets the number of paragraphs of the document.</summary>
    [Params(100, 500)]
    public int Paragraphs { get; set; }

    /// <summary>Creates the document and installs the measurement service.</summary>
    [GlobalSetup]
    public void Setup() => SetupDocument(false);

    /// <summary>Changes one paragraph in the middle and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditAndPaginate()
    {
        _editDigit ^= 1;
        _edited.Text = string.Create(CultureInfo.InvariantCulture, $"Changed {_editDigit} ") + _edited.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Changes the first paragraph and paginates again, which is a full pagination because no block is left to reuse.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditFirstAndPaginate()
    {
        _editDigit ^= 1;
        _first.Text = string.Create(CultureInfo.InvariantCulture, $"Changed {_editDigit} ") + _first.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Recomputes changed pages with a subscriber after an edit at the start.</summary>
    /// <returns>The number of published pages.</returns>
    [Benchmark]
    public int CompareEditedPages()
    {
        if (!_listening)
        {
            _paginator.PagesChanged += static (_, _) => { };
            _listening = true;
        }

        return EditFirstAndPaginate();
    }

    /// <summary>Compares painted sections whose backgrounds span many pages.</summary>
    /// <returns>The number of published pages.</returns>
    [Benchmark]
    public int CompareNestedPages()
    {
        if (!_listening)
        {
            SetupDocument(true);
        }

        return CompareEditedPages();
    }

    /// <summary>Changes a paragraph at nine tenths of the document and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditNearTheEndAndPaginate()
    {
        _editDigit ^= 1;
        _late.Text = string.Create(CultureInfo.InvariantCulture, $"Changed {_editDigit} ") + _late.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Paginates a fresh copy on the dispatcher, including the initial column plan.</summary>
    /// <returns>The number of pages computed asynchronously.</returns>
    [Benchmark]
    public int PaginateInBackground() => PaginateInBackground(false);

    /// <summary>Groups many short pages after each paragraph requests a new page.</summary>
    /// <returns>The asynchronously computed page count.</returns>
    [Benchmark]
    public int GroupForcedPages() => PaginateInBackground(true);

    /// <summary>Copies and lays out a section containing a numbered list in dispatcher slices.</summary>
    /// <returns>The asynchronously computed page count.</returns>
    [Benchmark]
    public int CopyNestedBlocks() => PaginateInBackground(false, true);

    /// <summary>Copies and paginates formatted paragraphs inside table cells.</summary>
    /// <returns>The resulting page count.</returns>
    [Benchmark]
    public int CopyRichTable()
    {
        var table = new Table { CellSpacing = 0, Margin = default };
        table.Columns.Add(new() { Width = new(PageWidth * Halves, GridUnitType.Pixel) });
        var group = new TableRowGroup();
        for (var i = 0; i < Paragraphs; i++)
        {
            var bold = new Bold(new Run("first"));
            bold.Inlines.Add(new Run(" second"));
            var paragraph = new Paragraph(new Italic(bold));
            paragraph.Inlines.Add(new Run(" third"));
            var row = new TableRow();
            row.Cells.Add(new(paragraph));
            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        var document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        document.Blocks.Add(table);
        return ComputePages(document);
    }

    /// <summary>Builds the page in the middle of the document.</summary>
    /// <returns>The size of the page.</returns>
    [Benchmark]
    public Size BuildOnePage()
    {
        using var page = _paginator.GetPage(_paginator.PageCount / Halves);
        return page.Size;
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

    /// <summary>Runs repeated page comparisons for allocation and CPU sampling.</summary>
    /// <param name="nested">Whether to exercise painted sections.</param>
    /// <returns>The accumulated page count.</returns>
    internal static int ProfileComparison(bool nested = false)
    {
        const int ParagraphCount = 100;
        const int Repetitions = 40;
        var workload = new FlowPaginationBenchmarks { Paragraphs = ParagraphCount };
        workload.Setup();
        var pages = 0;
        for (var index = 0; index < Repetitions; index++)
        {
            pages += nested ? workload.CompareNestedPages() : workload.CompareEditedPages();
        }

        return pages;
    }

    /// <summary>Repeats fresh pagination for the allocation and CPU traces.</summary>
    /// <param name="breakPages">Whether the trace should include forced page boundaries.</param>
    /// <param name="nested">Whether to copy a nested list.</param>
    /// <param name="table">Whether to trace formatted table cells.</param>
    /// <returns>The number of pages produced.</returns>
    internal static int ProfileBackground(bool breakPages = false, bool nested = false, bool table = false)
    {
        const int ParagraphCount = 100;
        const int Repetitions = 40;
        var workload = new FlowPaginationBenchmarks { Paragraphs = ParagraphCount };
        workload.Setup();
        var pages = 0;
        for (var i = 0; i < Repetitions; i++)
        {
            pages += table ? workload.CopyRichTable() : workload.PaginateInBackground(breakPages, nested);
        }

        return pages;
    }

    /// <summary>Drives the dispatcher until background pagination completes.</summary>
    /// <param name="document">The unpaginated document.</param>
    /// <returns>The resulting page count.</returns>
    private static int ComputePages(FlowDocument document)
    {
        var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        paginator.PageSize = new(PageWidth, PageHeight);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, e) =>
        {
            if (e.Cancelled || e.Error is not null)
            {
                throw new InvalidOperationException("Background pagination failed.", e.Error);
            }

            frame.Continue = false;
        };
        paginator.ComputePageCountAsync(frame);
        Dispatcher.PushFrame(frame);
        return paginator.PageCount;
    }

    /// <summary>Paginates a fresh document with optional explicit page breaks.</summary>
    /// <param name="breakPages">Whether to force a page boundary before every subsequent paragraph.</param>
    /// <param name="nested">Whether to create a nested list.</param>
    /// <returns>The page count.</returns>
    private int PaginateInBackground(bool breakPages, bool nested = false)
    {
        var document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        var items = nested ? new List { MarkerStyle = TextMarkerStyle.Decimal } : null;
        for (var i = 0; i < Paragraphs; i++)
        {
            var paragraph = new Paragraph(new Run(_first.Text));
            if (breakPages && i != 0)
            {
                paragraph.BreakPageBefore = true;
            }

            if (items is null)
            {
                document.Blocks.Add(paragraph);
            }
            else
            {
                items.ListItems.Add(new(paragraph));
            }
        }

        if (items is not null)
        {
            var section = new Section();
            section.Blocks.Add(items);
            document.Blocks.Add(section);
        }

        return ComputePages(document);
    }

    /// <summary>Installs the measurer and creates the document for the selected comparison.</summary>
    /// <param name="nested">Whether to wrap paragraphs in painted nested sections.</param>
    private void SetupDocument(bool nested)
    {
        TextServices.Measurer = new CharacterMeasurer();
        _document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        var blocks = _document.Blocks;
        if (nested)
        {
            var outer = new Section { Background = Brushes.Blue };
            var inner = new Section { Background = Brushes.White };
            outer.Blocks.Add(inner);
            blocks.Add(outer);
            blocks = inner.Blocks;
        }

        for (var index = 0; index < Paragraphs; index++)
        {
            var text = new StringBuilder(ParagraphLength + Filler.Length);
            _ = text.Append(CultureInfo.InvariantCulture, $"Paragraph {index} ");
            while (text.Length < ParagraphLength)
            {
                _ = text.Append(Filler);
            }

            var run = new Run(text.ToString(0, ParagraphLength));
            blocks.Add(new Paragraph(run));
            if (index == Paragraphs / Halves)
            {
                _edited = run;
            }

            if (index == 0)
            {
                _first = run;
            }

            if (index == Paragraphs - (Paragraphs / Tenths))
            {
                _late = run;
            }
        }

        _paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
        _paginator.PageSize = new(PageWidth, PageHeight);
        _paginator.ComputePageCount();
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
