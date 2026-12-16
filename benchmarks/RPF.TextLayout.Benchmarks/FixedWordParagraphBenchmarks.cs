// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the word and paragraph units of the text of a multi-page fixed document: the word and the paragraph around a position (a double and a triple
/// click), the moves by word and by paragraph (the keyboard selection commands), and, as controls that this work does not change, Find and Select All. The
/// text container and its members are internal, so the benchmark binds delegates to them through reflection; the same workload runs before and after a change
/// of the container. Each page has paragraphs of four lines, and the positions are on the last page, so a unit that reads the whole document pays for every page.
/// </summary>
[MemoryDiagnoser]
public class FixedWordParagraphBenchmarks
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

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

    /// <summary>The number of lines of a paragraph.</summary>
    private const int LinesPerParagraph = 4;

    /// <summary>The number of paragraphs of a page.</summary>
    private const int ParagraphsPerPage = 6;

    /// <summary>The number of moves of a move benchmark.</summary>
    private const int Steps = 8;

    /// <summary>The number of characters from the start of a line to the position inside its second word.</summary>
    private const int InsideSecondWord = 8;

    /// <summary>The divisor that gives the middle page.</summary>
    private const int MiddleDivisor = 2;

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

    /// <summary>The type of the search flags.</summary>
    private static readonly Type FlagsType = typeof(FixedPage).Assembly.GetType($"{Namespace}FindFlags", true)!;

    /// <summary>The type of the movements.</summary>
    private static readonly Type MovementType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextMovement", true)!;

    /// <summary>The type of the positions of the text object model.</summary>
    private static readonly Type PointerType = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextPointer", true)!;

    /// <summary>The type of the places of the text.</summary>
    private static readonly Type PlaceType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextPosition", true)!;

    /// <summary>The method that gives the range of all text.</summary>
    private static readonly MethodInfo AllRangeMethod = ContainerType.GetMethod("GetAllRange", Members)!;

    /// <summary>The method that finds a text between two positions.</summary>
    private static readonly MethodInfo FindMethod = ContainerType.GetMethod("Find", Members)!;

    /// <summary>The method that gives the word around a position.</summary>
    private static readonly MethodInfo WordRangeMethod = ContainerType.GetMethod("GetWordRange", Members, [PointerType])!;

    /// <summary>The method that gives the paragraph around a position.</summary>
    private static readonly MethodInfo ParagraphRangeMethod = ContainerType.GetMethod("GetParagraphRange", Members, [PointerType])!;

    /// <summary>The method that moves a position by a movement.</summary>
    private static readonly MethodInfo MoveMethod = ContainerType.GetMethod("Move", Members, [PointerType, MovementType])!;

    /// <summary>The method that creates a frozen position of a place.</summary>
    private static readonly MethodInfo FrozenMethod = ContainerType.GetMethod("CreateFrozenPointer", Members, [PlaceType])!;

    /// <summary>The method that selects a range, or clears the selection when it is given null.</summary>
    private static readonly MethodInfo SelectMethod = FindOneParameterMethod(ContainerType, "Select", "Nullable`1");

    /// <summary>The flags of a forward search that ignores the case.</summary>
    private static readonly object ForwardFlags = Enum.Parse(FlagsType, "None");

    /// <summary>The movement to the next word.</summary>
    private static readonly object NextWord = Enum.Parse(MovementType, "NextWord");

    /// <summary>The movement to the previous word.</summary>
    private static readonly object PreviousWord = Enum.Parse(MovementType, "PreviousWord");

    /// <summary>The movement to the next paragraph.</summary>
    private static readonly object NextParagraph = Enum.Parse(MovementType, "NextParagraph");

    /// <summary>The movement to the previous paragraph.</summary>
    private static readonly object PreviousParagraph = Enum.Parse(MovementType, "PreviousParagraph");

    /// <summary>The text container of the document.</summary>
    private object? _container;

    /// <summary>The start of the range of all text.</summary>
    private object? _start;

    /// <summary>The end of the range of all text.</summary>
    private object? _end;

    /// <summary>The position inside the second word of a line of the first paragraph of the first page.</summary>
    private object? _insideFirstPage;

    /// <summary>The position inside the second word of a line of the last page.</summary>
    private object? _insideLastPage;

    /// <summary>The position at the start of the second paragraph of the middle page.</summary>
    private object? _middleParagraph;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(4, 24)]
    public int Pages { get; set; }

    /// <summary>Creates the document and reads the text of all its pages.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var document = new FixedDocument();
        for (var page = 0; page < Pages; page++)
        {
            _ = document.Pages.Add(new PageContent { Child = CreatePage(font, page, page == Pages - 1) });
        }

        _container = ((IServiceProvider)document).GetService(ContainerType);
        var range = AllRangeMethod.Invoke(_container, null)!;
        _start = range.GetType().GetProperty("Start", Members)!.GetValue(range);
        _end = range.GetType().GetProperty("End", Members)!.GetValue(range);
        _insideFirstPage = Place(0, 0, InsideSecondWord);
        _insideLastPage = Place(Pages - 1, 0, InsideSecondWord);
        _middleParagraph = Place(Pages / MiddleDivisor, LinesPerParagraph, 0);
    }

    /// <summary>Gets the word around a position of the last page, as a double click selects it.</summary>
    /// <returns>1 when there is a word.</returns>
    [Benchmark]
    public int WordRangeOnTheLastPage() => WordRangeMethod.Invoke(_container, [_insideLastPage]) is null ? 0 : 1;

    /// <summary>Gets the paragraph around a position of the last page, as a triple click selects it.</summary>
    /// <returns>1 when there is a paragraph.</returns>
    [Benchmark]
    public int ParagraphRangeOnTheLastPage() => ParagraphRangeMethod.Invoke(_container, [_insideLastPage]) is null ? 0 : 1;

    /// <summary>Moves by words from the second word of the first page.</summary>
    /// <returns>The number of moves that gave a position.</returns>
    [Benchmark]
    public int NextWordMovesOnTheFirstPage() => Repeat(_insideFirstPage!, NextWord);

    /// <summary>Moves back by words from the second word of the last page.</summary>
    /// <returns>The number of moves that gave a position.</returns>
    [Benchmark]
    public int PreviousWordMovesOnTheLastPage() => Repeat(_insideLastPage!, PreviousWord);

    /// <summary>Moves by paragraphs from the start of the second paragraph of the middle page.</summary>
    /// <returns>The number of moves that gave a position.</returns>
    [Benchmark]
    public int NextParagraphMovesInTheMiddle() => Repeat(_middleParagraph!, NextParagraph);

    /// <summary>Moves back by paragraphs from the start of the second paragraph of the middle page.</summary>
    /// <returns>The number of moves that gave a position.</returns>
    [Benchmark]
    public int PreviousParagraphMovesInTheMiddle() => Repeat(_middleParagraph!, PreviousParagraph);

    /// <summary>Control, not changed by the word and paragraph work: searches for a text that only the last paragraph holds.</summary>
    /// <returns>1 when the search found the text.</returns>
    [Benchmark]
    public int FindOnTheLastPage() =>
        FindMethod.Invoke(_container, [Needle, ForwardFlags, CultureInfo.InvariantCulture, _start, _end]) is null ? 0 : 1;

    /// <summary>Control, not changed by the word and paragraph work: selects all text and clears the selection.</summary>
    /// <returns>1 when a range was selected.</returns>
    [Benchmark]
    public int SelectAll()
    {
        var range = AllRangeMethod.Invoke(_container, null);
        _ = SelectMethod.Invoke(_container, [range]);
        _ = SelectMethod.Invoke(_container, [null]);
        return range is null ? 0 : 1;
    }

    /// <summary>Finds the method of a type that takes one parameter of a type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterTypeName">The name of the type of the one parameter.</param>
    /// <returns>The method.</returns>
    private static MethodInfo FindOneParameterMethod(Type type, string name, string parameterTypeName)
    {
        foreach (var method in type.GetMethods(Members))
        {
            if (method.Name == name && method.GetParameters() is [var parameter] && parameter.ParameterType.Name == parameterTypeName)
            {
                return method;
            }
        }

        throw new MissingMethodException(type.Name, name);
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
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(Uri font, int page, bool last)
    {
        var element = new FixedPage { Width = PageWidth, Height = PageHeight };
        var top = FirstTop;
        for (var paragraph = 0; paragraph < ParagraphsPerPage; paragraph++)
        {
            for (var line = 0; line < LinesPerParagraph; line++)
            {
                var isNeedle = last && paragraph == ParagraphsPerPage - 1 && line == LinesPerParagraph - 1;
                _ = element.Children.Add(Label(font, isNeedle ? Needle : LineText(page, paragraph, line), top));
                top += LinePitch;
            }

            top += ParagraphPitch - LinePitch;
        }

        return element;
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

    /// <summary>Creates a position of a place of the text of the document.</summary>
    /// <param name="page">The index of the page.</param>
    /// <param name="run">The index of the run on the page.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The position.</returns>
    private object Place(int page, int run, int offset) => FrozenMethod.Invoke(_container, [Activator.CreateInstance(PlaceType, page, run, offset)])!;

    /// <summary>Moves a position by one movement a number of times, each from the position that the move before it gave.</summary>
    /// <param name="from">The position to start from.</param>
    /// <param name="movement">The movement.</param>
    /// <returns>The number of moves that gave a position.</returns>
    private int Repeat(object from, object movement)
    {
        var moves = 0;
        var position = from;
        for (var step = 0; step < Steps; step++)
        {
            if (MoveMethod.Invoke(_container, [position, movement]) is { } next)
            {
                position = next;
                moves++;
            }
        }

        return moves;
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
