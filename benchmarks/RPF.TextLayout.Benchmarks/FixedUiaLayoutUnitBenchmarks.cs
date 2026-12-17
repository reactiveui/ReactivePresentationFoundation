// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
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
/// Measures the character, line, page, format and document units, the comparisons and the moves of an end to another range of the UI Automation text pattern
/// of a 24 page fixed document through its public entry points, and the keyboard moves of the selection by character, line and document through the internal
/// move of the text container (the command handlers of the viewer read the whole document to decide whether they can run, which this work does not change).
/// The ranges are on the last page and in the middle, so a call that reads the whole document pays for every page. Searching for a text is a control that this
/// work does not change.
/// </summary>
[MemoryDiagnoser]
public class FixedUiaLayoutUnitBenchmarks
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

    /// <summary>The number of characters that an end moves by.</summary>
    private const int EndpointCharacters = 4;

    /// <summary>The number of lines that an end moves by.</summary>
    private const int EndpointLines = 2;

    /// <summary>The text that only the last paragraph of the last page holds.</summary>
    private const string Needle = "needle in the last paragraph";

    /// <summary>The namespace of the internal types of the text object model.</summary>
    private const string Namespace = "System.Windows.Documents.";

    /// <summary>The flags of the internal members of the text object model.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The paths of the font files that the glyph runs of the pages name, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The type of the text container that a document viewer reads fixed text from.</summary>
    private static readonly Type ContainerType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextContainer", true)!;

    /// <summary>The type of the movements.</summary>
    private static readonly Type MovementType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextMovement", true)!;

    /// <summary>The type of the positions of the text object model.</summary>
    private static readonly Type PointerType = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextPointer", true)!;

    /// <summary>The method that moves a position by a movement.</summary>
    private static readonly MethodInfo MoveMethod = ContainerType.GetMethod("Move", Members, [PointerType, MovementType])!;

    /// <summary>The field of a text range that holds its start.</summary>
    private static readonly FieldInfo RangeStartField = typeof(FixedPage).Assembly.GetType("MS.Internal.Automation.FixedTextRangeAdaptor", true)!.GetField("_start", Members)!;

    /// <summary>The movement to the next character.</summary>
    private static readonly object NextCharacter = Enum.Parse(MovementType, "NextCharacter");

    /// <summary>The movement to the next line.</summary>
    private static readonly object NextLine = Enum.Parse(MovementType, "NextLine");

    /// <summary>The movement to the end of the document.</summary>
    private static readonly object DocumentEnd = Enum.Parse(MovementType, "DocumentEnd");

    /// <summary>The first glyph run of each page, which positions the ranges.</summary>
    private Glyphs[] _runs = [];

    /// <summary>The viewer of the document.</summary>
    private DocumentViewer? _viewer;

    /// <summary>The host of the viewer.</summary>
    private Grid? _host;

    /// <summary>The text pattern of the viewer.</summary>
    private ITextProvider? _text;

    /// <summary>The text container of the document.</summary>
    private object? _container;

    /// <summary>The range inside the second word of the first line of the middle page.</summary>
    private ITextRangeProvider? _onMiddlePage;

    /// <summary>The range inside the second word of the first line of the last page.</summary>
    private ITextRangeProvider? _onLastPage;

    /// <summary>The range of the word that holds the start of the range on the last page.</summary>
    private ITextRangeProvider? _wordOnLastPage;

    /// <summary>The position of the start of the range in the middle.</summary>
    private object? _middlePosition;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(24)]
    public int Pages { get; set; }

    /// <summary>Creates the document, shows it in a viewer and makes the ranges in the middle and on the last page.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var document = new FixedDocument();
        _runs = new Glyphs[Pages];
        for (var page = 0; page < Pages; page++)
        {
            _ = document.Pages.Add(new PageContent { Child = CreatePage(font, page, page == Pages - 1, out _runs[page]) });
        }

        _viewer = new() { Document = document };
        _host = new() { Width = ViewerWidth, Height = ViewerHeight };
        _ = _host.Children.Add(new AdornerDecorator { Child = _viewer });
        Layout();
        _text = (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(_viewer)!.GetPattern(PatternInterface.Text)!;
        _container = ((IServiceProvider)document).GetService(ContainerType)!;
        _onMiddlePage = RangeOnPage(Pages / MiddleDivisor);
        _onLastPage = RangeOnPage(Pages - 1);
        _wordOnLastPage = _onLastPage.Clone();
        _wordOnLastPage.ExpandToEnclosingUnit(TextUnit.Word);
        _middlePosition = RangeStartField.GetValue(_onMiddlePage);
    }

    /// <summary>Expands a range on the last page to the character that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToCharacterOnTheLastPage() => Expand(_onLastPage!, TextUnit.Character);

    /// <summary>Expands a range on the last page to the line that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToLineOnTheLastPage() => Expand(_onLastPage!, TextUnit.Line);

    /// <summary>Expands a range on the last page to the formatting run that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToFormatOnTheLastPage() => Expand(_onLastPage!, TextUnit.Format);

    /// <summary>Expands a range on the last page to the page that holds its start.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int ExpandToPageOnTheLastPage() => Expand(_onLastPage!, TextUnit.Page);

    /// <summary>Expands a range in the middle to the whole document, without reading its text.</summary>
    /// <returns>The result of the comparison of the start with the end.</returns>
    [Benchmark]
    public int ExpandToDocumentInTheMiddle()
    {
        var range = _onMiddlePage!.Clone();
        range.ExpandToEnclosingUnit(TextUnit.Document);
        return range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End);
    }

    /// <summary>Moves a range in the middle by characters, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByCharactersInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Character, 1);

    /// <summary>Moves a range in the middle by lines, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByLinesInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Line, 1);

    /// <summary>Moves a range in the middle back by lines, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveBackByLinesInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Line, -1);

    /// <summary>Moves a range in the middle by pages, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByPagesInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Page, 1);

    /// <summary>Moves a range in the middle by formatting runs, one at a time.</summary>
    /// <returns>The number of units that the range moved by.</returns>
    [Benchmark]
    public int MoveByFormatsInTheMiddle() => MoveBy(_onMiddlePage!, TextUnit.Format, 1);

    /// <summary>Moves the end of a range on the last page by characters.</summary>
    /// <returns>The number of units that the end moved by.</returns>
    [Benchmark]
    public int MoveEndByCharactersOnTheLastPage() => _onLastPage!.Clone().MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, EndpointCharacters);

    /// <summary>Moves the end of a range on the last page by lines.</summary>
    /// <returns>The number of units that the end moved by.</returns>
    [Benchmark]
    public int MoveEndByLinesOnTheLastPage() => _onLastPage!.Clone().MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Line, EndpointLines);

    /// <summary>Compares a range on the last page with the word around it.</summary>
    /// <returns>1 when the ranges are the same.</returns>
    [Benchmark]
    public int CompareOnTheLastPage() => _onLastPage!.Compare(_wordOnLastPage!) ? 1 : 0;

    /// <summary>Compares the start of a range on the last page with the end of the word around it.</summary>
    /// <returns>The result of the comparison.</returns>
    [Benchmark]
    public int CompareEndpointsOnTheLastPage() => _onLastPage!.CompareEndpoints(TextPatternRangeEndpoint.Start, _wordOnLastPage!, TextPatternRangeEndpoint.End);

    /// <summary>Moves the end of a range on the last page to the end of the word around it.</summary>
    /// <returns>The length of the text of the range.</returns>
    [Benchmark]
    public int MoveEndpointByRangeOnTheLastPage()
    {
        var range = _onLastPage!.Clone();
        range.MoveEndpointByRange(TextPatternRangeEndpoint.End, _wordOnLastPage!, TextPatternRangeEndpoint.End);
        return range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End);
    }

    /// <summary>Moves a position in the middle by characters, one at a time, as the keyboard selection does.</summary>
    /// <returns>A value that depends on the positions.</returns>
    [Benchmark]
    public int KeyboardCharactersInTheMiddle() => KeyboardMoves(NextCharacter, Steps);

    /// <summary>Moves a position in the middle by lines, one at a time, as the keyboard selection does.</summary>
    /// <returns>A value that depends on the positions.</returns>
    [Benchmark]
    public int KeyboardLinesInTheMiddle() => KeyboardMoves(NextLine, Steps);

    /// <summary>Moves a position in the middle to the end of the document, as the keyboard selection does.</summary>
    /// <returns>A value that depends on the position.</returns>
    [Benchmark]
    public int KeyboardDocumentEndInTheMiddle() => KeyboardMoves(DocumentEnd, 1);

    /// <summary>Control, not changed by the unit work: searches for a text that only the last paragraph holds.</summary>
    /// <returns>1 when the search found the text.</returns>
    [Benchmark]
    public int FindTheNeedle() => _text!.DocumentRange.FindText(Needle, false, false) is null ? 0 : 1;

    /// <summary>Expands a copy of a range to a unit.</summary>
    /// <param name="start">The range, which stays as it is.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The length of the text of the copy.</returns>
    private static int Expand(ITextRangeProvider start, TextUnit unit)
    {
        var range = start.Clone();
        range.ExpandToEnclosingUnit(unit);
        return range.GetText(-1).Length;
    }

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

    /// <summary>Moves the position in the middle by a movement a number of times, each from the position that the move before it gave.</summary>
    /// <param name="movement">The movement.</param>
    /// <param name="count">The number of moves.</param>
    /// <returns>The hash of the last position, which depends on the moves.</returns>
    private int KeyboardMoves(object movement, int count)
    {
        var position = _middlePosition!;
        for (var step = 0; step < count; step++)
        {
            position = MoveMethod.Invoke(_container, [position, movement])!;
        }

        return position.GetHashCode();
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
