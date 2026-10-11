// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the pagination after an edit or a new page height, and the building of the pages, for documents with figures, block or inline containers and cut floaters.</summary>
public class FlowIncrementalElementsBenchmarks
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

    /// <summary>The number of edits after which the number in the prefix of an edit starts again, so that the prefix keeps its length.</summary>
    private const int EditNumbers = 10_000;

    /// <summary>The divisor that gives the tenth of the document at its end.</summary>
    private const int Tenths = 10;

    /// <summary>The number of paragraphs up to and including the first one that holds an element.</summary>
    private const int FirstElement = 2;

    /// <summary>The number of paragraphs between two elements.</summary>
    private const int ElementSpacing = 25;

    /// <summary>The width of a figure.</summary>
    private const double FigureWidth = 100;

    /// <summary>The height of a figure that moves.</summary>
    private const double FigureHeight = 60;

    /// <summary>The width of the element of a block container.</summary>
    private const double ElementWidth = 200;

    /// <summary>The height of the element of a block container.</summary>
    private const double ElementHeight = 40;

    /// <summary>The width of the element of an inline container.</summary>
    private const double InlineElementWidth = 30;

    /// <summary>The height of the element of an inline container.</summary>
    private const double InlineElementHeight = 14;

    /// <summary>The width of a floater.</summary>
    private const double FloaterWidth = 200;

    /// <summary>The number of characters of the text of a floater, which makes it taller than a page so that it is cut.</summary>
    private const int FloaterLength = 4000;

    /// <summary>The height that the page alternates to.</summary>
    private const double OtherPageHeight = 900;

    /// <summary>The paginator of the document.</summary>
    private DocumentPaginator _paginator = null!;

    /// <summary>The run in the middle that the edit changes.</summary>
    private Run _edited = new();

    /// <summary>The run near the start that the early edit changes.</summary>
    private Run _early = new();

    /// <summary>The run near the end that the late edit changes.</summary>
    private Run _late = new();

    /// <summary>The counter that makes every edit a change.</summary>
    private int _edits;

    /// <summary>The counter that alternates the height of the page.</summary>
    private int _resizes;

    /// <summary>The kinds of elements that the documents of the benchmark hold.</summary>
    public enum ElementKind
    {
        /// <summary>Paragraphs only.</summary>
        Plain,

        /// <summary>Figures that stay at their anchor line.</summary>
        StaticFigures,

        /// <summary>Figures that are placed at the bottom of the content.</summary>
        MovingFigures,

        /// <summary>Block containers that hold elements.</summary>
        BlockContainers,

        /// <summary>Inline containers that hold elements in the text of paragraphs.</summary>
        InlineContainers,

        /// <summary>Floaters that are taller than a page, so that the pagination cuts them.</summary>
        CutFloaters,
    }

    /// <summary>Gets or sets the number of paragraphs of the document.</summary>
    [Params(100, 500)]
    public int Paragraphs { get; set; }

    /// <summary>Gets or sets what the document holds besides paragraphs.</summary>
    [Params(ElementKind.Plain, ElementKind.StaticFigures, ElementKind.MovingFigures, ElementKind.BlockContainers, ElementKind.InlineContainers, ElementKind.CutFloaters)]
    public ElementKind Kind { get; set; }

    /// <summary>Creates the document and installs the measurement service.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        var untilElement = FirstElement;
        for (var index = 0; index < Paragraphs; index++)
        {
            var text = new StringBuilder(ParagraphLength + Filler.Length);
            _ = text.Append(CultureInfo.InvariantCulture, $"Paragraph {index} ");
            while (text.Length < ParagraphLength)
            {
                _ = text.Append(Filler);
            }

            var run = new Run(text.ToString(0, ParagraphLength));
            var paragraph = new Paragraph(run);
            untilElement--;
            if (untilElement == 0)
            {
                untilElement = ElementSpacing;
                AddElement(document, paragraph);
            }

            document.Blocks.Add(paragraph);
            if (index == Paragraphs / Halves)
            {
                _edited = run;
            }

            if (index == Paragraphs / Tenths)
            {
                _early = run;
            }

            if (index == Paragraphs - (Paragraphs / Tenths))
            {
                _late = run;
            }
        }

        _paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.PageSize = new(PageWidth, PageHeight);
        _paginator.ComputePageCount();
    }

    /// <summary>Changes a paragraph at one tenth of the document and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditNearTheStartAndPaginate()
    {
        _edits++;
        _early.Text = Prefix(_edits) + _early.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Changes one paragraph in the middle and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditAndPaginate()
    {
        _edits++;
        _edited.Text = Prefix(_edits) + _edited.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Changes a paragraph at nine tenths of the document and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int EditNearTheEndAndPaginate()
    {
        _edits++;
        _late.Text = Prefix(_edits) + _late.Text[EditedPrefixLength..];
        return _paginator.PageCount;
    }

    /// <summary>Alternates the height of the pages and paginates again.</summary>
    /// <returns>The number of pages.</returns>
    [Benchmark]
    public int NewPageHeightAndPaginate()
    {
        _resizes++;
        _paginator.PageSize = new(PageWidth, (_resizes & 1) == 0 ? PageHeight : OtherPageHeight);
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

    /// <summary>Runs one of the edits of the benchmark many times outside BenchmarkDotNet, so that an EventPipe trace of the process holds the edits and little else.</summary>
    /// <param name="kind">The name of the kind of document.</param>
    /// <param name="place">Where the edit is: start, middle or end.</param>
    /// <param name="paragraphs">The number of paragraphs of the document.</param>
    /// <param name="edits">The number of edits.</param>
    /// <param name="output">Receives the number of pages after the last edit.</param>
    internal static void RepeatEdit(string kind, string place, int paragraphs, int edits, TextWriter output)
    {
        var benchmark = new FlowIncrementalElementsBenchmarks { Paragraphs = paragraphs, Kind = Enum.Parse<ElementKind>(kind) };
        benchmark.Setup();
        var pages = 0;
        for (var edit = 0; edit < edits; edit++)
        {
            pages = place switch
            {
                "start" => benchmark.EditNearTheStartAndPaginate(),
                "middle" => benchmark.EditAndPaginate(),
                _ => benchmark.EditNearTheEndAndPaginate(),
            };
        }

        output.WriteLine(pages.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Creates the text that an edit puts in front of a paragraph instead of its first characters; it has their number, so the paragraph keeps its length.</summary>
    /// <param name="edit">The number of the edit.</param>
    /// <returns>The text of <see cref="EditedPrefixLength"/> characters.</returns>
    private static string Prefix(int edit) => string.Create(CultureInfo.InvariantCulture, $"Edit {edit % EditNumbers:D4} ");

    /// <summary>Gives a figure its width and a text.</summary>
    /// <param name="figure">The figure.</param>
    /// <returns>The same figure, ready to be anchored.</returns>
    private static Figure CreateFigure(Figure figure)
    {
        figure.Width = new(FigureWidth);
        figure.Blocks.Add(new Paragraph(new Run("figure")));
        return figure;
    }

    /// <summary>Creates a text of the filler words.</summary>
    /// <param name="length">The number of characters of the text.</param>
    /// <returns>The text.</returns>
    private static string CreateText(int length)
    {
        var text = new StringBuilder(length + Filler.Length);
        while (text.Length < length)
        {
            _ = text.Append(Filler);
        }

        return text.ToString(0, length);
    }

    /// <summary>Puts an element of the kind in a paragraph, or before it as a block.</summary>
    /// <param name="document">The document that receives block containers.</param>
    /// <param name="paragraph">The paragraph.</param>
    private void AddElement(FlowDocument document, Paragraph paragraph)
    {
        if (Kind == ElementKind.StaticFigures)
        {
            paragraph.Inlines.InsertBefore(paragraph.Inlines.FirstInline, CreateFigure(new() { HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft }));
        }
        else if (Kind == ElementKind.MovingFigures)
        {
            paragraph.Inlines.InsertBefore(
                paragraph.Inlines.FirstInline,
                CreateFigure(new() { VerticalAnchor = FigureVerticalAnchor.ContentBottom, HorizontalAnchor = FigureHorizontalAnchor.ColumnRight, Height = new(FigureHeight) }));
        }
        else if (Kind == ElementKind.BlockContainers)
        {
            document.Blocks.Add(new BlockUIContainer(new Border { Width = ElementWidth, Height = ElementHeight }));
        }
        else if (Kind == ElementKind.InlineContainers)
        {
            paragraph.Inlines.InsertBefore(paragraph.Inlines.FirstInline, new InlineUIContainer(new Border { Width = InlineElementWidth, Height = InlineElementHeight }));
        }
        else if (Kind == ElementKind.CutFloaters)
        {
            var floater = new Floater { Width = FloaterWidth };
            floater.Blocks.Add(new Paragraph(new Run(CreateText(FloaterLength))));
            paragraph.Inlines.InsertBefore(paragraph.Inlines.FirstInline, floater);
        }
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
