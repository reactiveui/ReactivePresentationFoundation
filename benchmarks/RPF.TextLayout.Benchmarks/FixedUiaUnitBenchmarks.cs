// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the word and paragraph units of the UI Automation text pattern of a multi-page fixed document through its public entry points: a text range of the
/// document viewer expands to the word and to the paragraph that hold its start, moves by words and by paragraphs, and moves one end by words and by
/// paragraphs. The ranges are on the last page, in the middle and on the first page, so a unit that reads the whole document pays for every page. Searching for
/// a text is a control that this work does not change.
/// </summary>
[MemoryDiagnoser]
public class FixedUiaUnitBenchmarks
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The width of the host of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the host of the viewer.</summary>
    private const double ViewerHeight = 1200;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 20;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 20;

    /// <summary>The distance between the tops of two lines of one paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The distance between the tops of the last line of a paragraph and the first line of the next one.</summary>
    private const double ParagraphPitch = 40;

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int LinesPerParagraph = 4;

    /// <summary>The number of paragraphs of a page.</summary>
    private const int ParagraphsPerPage = 6;

    /// <summary>The number of moves of a move benchmark.</summary>
    private const int Steps = 8;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The divisor that gives the middle page.</summary>
    private const int MiddleDivisor = 2;

    /// <summary>The number of words that an end moves by.</summary>
    private const int EndpointWords = 4;

    /// <summary>The number of paragraphs that an end moves by.</summary>
    private const int EndpointParagraphs = 2;

    /// <summary>The text that only the last paragraph of the last page holds.</summary>
    private const string Needle = "needle in the last paragraph";

    /// <summary>The paths of the font files that the glyph runs of the pages name, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The first glyph run of each page, which positions the ranges.</summary>
    private Glyphs[] _runs = [];

    /// <summary>The viewer of the document.</summary>
    private DocumentViewer? _viewer;

    /// <summary>The host of the viewer.</summary>
    private Grid? _host;

    /// <summary>The text pattern of the viewer.</summary>
    private ITextProvider? _text;

    /// <summary>The range inside the second word of the first line of the first page.</summary>
    private ITextRangeProvider? _onFirstPage;

    /// <summary>The range inside the second word of the first line of the middle page.</summary>
    private ITextRangeProvider? _onMiddlePage;

    /// <summary>The range inside the second word of the first line of the last page.</summary>
    private ITextRangeProvider? _onLastPage;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(4, 24)]
    public int Pages { get; set; }

    /// <summary>Gets the automation range for the populated document.</summary>
    internal ITextRangeProvider DocumentRange => _text!.DocumentRange;

    /// <summary>Creates the document, shows it in a viewer and makes the ranges on the first, the middle and the last page.</summary>
    [GlobalSetup]
    public void Setup()
    {
        SetupDocument();
        _onFirstPage = RangeOnPage(0);
        _onMiddlePage = RangeOnPage(Pages / MiddleDivisor);
        _onLastPage = RangeOnPage(Pages - 1);
    }

    /// <summary>Expands a range on the last page to the word that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToWordOnTheLastPage()
    {
        var range = _onLastPage!.Clone();
        range.ExpandToEnclosingUnit(TextUnit.Word);
        return range.GetText(-1).Length;
    }

    /// <summary>Expands a range on the last page to the paragraph that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToParagraphOnTheLastPage()
    {
        var range = _onLastPage!.Clone();
        range.ExpandToEnclosingUnit(TextUnit.Paragraph);
        return range.GetText(-1).Length;
    }

    /// <summary>Moves a range on the first page by words, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByWordsOnTheFirstPage() => MoveBy(_onFirstPage!, TextUnit.Word, 1);

    /// <summary>Moves a range on the last page back by words, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveBackByWordsOnTheLastPage() => MoveBy(_onLastPage!, TextUnit.Word, -1);

    /// <summary>Moves a range in the middle of the document by paragraphs, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByParagraphsInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Paragraph, 1);

    /// <summary>Moves a range in the middle of the document back by paragraphs, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveBackByParagraphsInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Paragraph, -1);

    /// <summary>Moves the end of a range on the last page by words.</summary>
    /// <returns>The number of units that the end moved by.</returns>
    [Benchmark]
    public int MoveEndByWordsOnTheLastPage() => _onLastPage!.Clone().MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Word, EndpointWords);

    /// <summary>Moves the start of a range in the middle of the document back by paragraphs.</summary>
    /// <returns>The number of units that the start moved by.</returns>
    [Benchmark]
    public int MoveStartBackByParagraphsInTheMiddle() =>
        _onMiddlePage!.Clone().MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Paragraph, -EndpointParagraphs);

    /// <summary>Control, not changed by the unit work: searches for a text that only the last paragraph holds.</summary>
    /// <returns>1 when the search found the text.</returns>
    [Benchmark]
    public int FindTheNeedle() => _text!.DocumentRange.FindText(Needle, false, false) is null ? 0 : 1;

    /// <summary>Prepares the viewer without scrolling to individual pages.</summary>
    /// <param name="explicitOrigins">Whether to use overlapping layout boxes with explicit glyph baselines.</param>
    internal void SetupDocument(bool explicitOrigins = false)
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var document = new FixedDocument();
        _runs = new Glyphs[Pages];
        for (var page = 0; page < Pages; page++)
        {
            var content = CreatePage(font, page, page == Pages - 1, out _runs[page]);
            if (explicitOrigins)
            {
                foreach (Glyphs glyphs in content.Children)
                {
                    glyphs.OriginX = FixedPage.GetLeft(glyphs);
                    glyphs.OriginY = FixedPage.GetTop(glyphs) + Em;
                    FixedPage.SetLeft(glyphs, 0);
                    FixedPage.SetTop(glyphs, 0);
                }
            }

            _ = document.Pages.Add(new PageContent { Child = content });
        }

        _viewer = new() { Document = document };
        _host = new() { Width = ViewerWidth, Height = ViewerHeight };
        _ = _host.Children.Add(new AdornerDecorator { Child = _viewer });
        Layout();
        _text = (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(_viewer)!.GetPattern(PatternInterface.Text)!;
    }

    /// <summary>Locates text below an overlapping layout rectangle.</summary>
    /// <returns>The hit range.</returns>
    internal ITextRangeProvider HitFirstLine() => _text!.RangeFromPoint(_runs[0].PointToScreen(new(Left + 1, FirstTop + MiddleOfLine)));

    /// <summary>Moves a range by one unit a number of times, each from the range that the move before it gave.</summary>
    /// <param name="start">The range to start from, which stays as it is.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="direction">One to move forward, minus one to move back.</param>
    /// <returns>The number of units that the range moved by.</returns>
    private static int MoveBy(ITextRangeProvider start, TextUnit unit, int direction)
    {
        var range = start.Clone();
        var moved = 0;
        for (var step = 0; step < Steps; step++)
        {
            moved += range.Move(unit, direction);
        }

        return moved;
    }

    /// <summary>Finds the font of the glyph runs.</summary>
    /// <returns>The URI of the font file.</returns>
    private static Uri FindFont()
    {
        for (var index = 0; index < FontPaths.Length; index++)
        {
            if (File.Exists(FontPaths[index]))
            {
                return new(FontPaths[index]);
            }
        }

        throw new FileNotFoundException("No font file for the glyph runs was found.");
    }

    /// <summary>Gets the text of a line.</summary>
    /// <param name="page">The index of the page.</param>
    /// <param name="paragraph">The index of the paragraph on the page.</param>
    /// <param name="line">The index of the line in the paragraph.</param>
    /// <returns>The text.</returns>
    private static string LineText(int page, int paragraph, int line) => $"Line {line} of paragraph {paragraph} on page {page} has words";

    /// <summary>Creates a page of paragraphs.</summary>
    /// <param name="font">The URI of the font file.</param>
    /// <param name="page">The index of the page.</param>
    /// <param name="last">Whether the page is the last page, which holds the text to find.</param>
    /// <param name="first">Receives the first glyph run of the page.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(Uri font, int page, bool last, out Glyphs first)
    {
        var element = new FixedPage { Width = PageWidth, Height = PageHeight };
        first = null!;
        var top = FirstTop;
        for (var paragraph = 0; paragraph < ParagraphsPerPage; paragraph++)
        {
            for (var line = 0; line < LinesPerParagraph; line++)
            {
                var isNeedle = last && paragraph == ParagraphsPerPage - 1 && line == LinesPerParagraph - 1;
                var glyphs = Label(font, isNeedle ? Needle : LineText(page, paragraph, line), top);
                first ??= glyphs;
                _ = element.Children.Add(glyphs);
                top += LinePitch;
            }

            top += ParagraphPitch - LinePitch;
        }

        return element;
    }

    /// <summary>Creates a glyph run element of a page.</summary>
    /// <param name="font">The URI of the font file.</param>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(Uri font, string text, double top)
    {
        var glyphs = new Glyphs { FontUri = font, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Shows a page in the viewer and makes a range at a point of its first line.</summary>
    /// <param name="page">The index of the page.</param>
    /// <returns>The empty range at the point.</returns>
    private ITextRangeProvider RangeOnPage(int page)
    {
        _viewer!.GoToPage(page + 1);
        Layout();
        return _text!.RangeFromPoint(_runs[page].PointToScreen(new(Em, MiddleOfLine)));
    }

    /// <summary>Measures and arranges the host until the viewer has settled.</summary>
    private void Layout()
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            _host!.InvalidateMeasure();
            _host.Measure(new(ViewerWidth, ViewerHeight));
            _host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            _host.UpdateLayout();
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
