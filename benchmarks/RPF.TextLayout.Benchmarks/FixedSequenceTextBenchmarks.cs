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
/// Measures the text that a document viewer works on when it shows a document sequence: reading all text and selecting it, a search that has to look through
/// the documents to reach its match, and the position at a point of a page of the last document. The text container of a sequence and its members are internal,
/// so the benchmark reaches them through the service provider of the sequence and binds delegates to their members; the same workload runs before and after
/// a change of the container.
/// </summary>
[MemoryDiagnoser]
public class FixedSequenceTextBenchmarks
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

    /// <summary>The distance between the tops of two lines.</summary>
    private const double LinePitch = 14;

    /// <summary>The distance of the third line of a page from its first line.</summary>
    private const double ThirdLine = 2 * LinePitch;

    /// <summary>The number of lines of a page.</summary>
    private const int LinesPerPage = 20;

    /// <summary>The number of pages of a document.</summary>
    private const int PagesPerDocument = 4;

    /// <summary>The number of characters from the end of the last word to the position inside it.</summary>
    private const int WordTail = 2;

    /// <summary>The number of word moves of a word benchmark.</summary>
    private const int WordSteps = 8;

    /// <summary>The text that only the last page of the last document holds.</summary>
    private const string Needle = "needle in the last document";

    /// <summary>The namespace of the internal types of the text object model.</summary>
    private const string Namespace = "System.Windows.Documents.";

    /// <summary>The flags of the static members of the text object model.</summary>
    private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The flags of the internal members of the text object model.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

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
    private static readonly Type FlowContainerType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextContainer", true)!;

    /// <summary>The type of the search flags.</summary>
    private static readonly Type FlagsType = typeof(FixedPage).Assembly.GetType($"{Namespace}FindFlags", true)!;

    /// <summary>The method that gives the range of all text.</summary>
    private static readonly MethodInfo AllRangeMethod = FlowContainerType.GetMethod("GetAllRange", Members)!;

    /// <summary>The method that finds a text between two positions.</summary>
    private static readonly MethodInfo FindMethod = FlowContainerType.GetMethod("Find", Members)!;

    /// <summary>The method that gives the text view of a page.</summary>
    private static readonly MethodInfo TextViewMethod = FlowContainerType.GetMethod("GetDocumentPageTextView", Members)!;

    /// <summary>The method that reads the text of a range.</summary>
    private static readonly MethodInfo? TextMethod = FindOneParameterMethod(FlowContainerType, "GetText", "FixedTextRange");

    /// <summary>The method that selects a range or clears the selection.</summary>
    private static readonly MethodInfo? SelectMethod = FindOneParameterMethod(FlowContainerType, "Select", "Nullable`1");

    /// <summary>The method of the text view interface that gives the next caret unit.</summary>
    private static readonly MethodInfo? NextCaretUnitMethod = FindViewMethod("GetNextCaretUnitPosition");

    /// <summary>The method of the text view interface that gives the backspace caret unit; null before the view had one.</summary>
    private static readonly MethodInfo? BackspaceUnitMethod = FindViewMethod("GetBackspaceCaretUnitPosition");

    /// <summary>The method that creates a pointer that a place of the text names.</summary>
    private static readonly MethodInfo? FrozenMethod = FindOneParameterMethod(FlowContainerType, "CreateFrozenPointer", "FixedTextPosition");

    /// <summary>The method that moves a pointer to the next word boundary; null before the units over pointers existed.</summary>
    private static readonly MethodInfo? WordBoundaryMethod =
        typeof(FixedPage).Assembly.GetType($"{Namespace}TextPointerBase", true)!.GetMethod("MoveToNextWordBoundary", StaticMembers);

    /// <summary>The method that creates a pointer that a pointer names.</summary>
    private static readonly MethodInfo CreatePointerMethod = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextPointer", true)!.GetMethod("CreatePointer", Type.EmptyTypes)!;

    /// <summary>The flags of a forward search that ignores the case.</summary>
    private static readonly object ForwardFlags = Enum.Parse(FlagsType, "None");

    /// <summary>The text container of the sequence.</summary>
    private object? _container;

    /// <summary>The start of the range of all text.</summary>
    private object? _start;

    /// <summary>The end of the range of all text.</summary>
    private object? _end;

    /// <summary>The text view of the first page of the last document, as the paginator of the sequence gives it.</summary>
    private object? _lastDocumentView;

    /// <summary>The method of the text view that gives the position at a point; null when the view has none.</summary>
    private MethodInfo? _pointerMethod;

    /// <summary>The view of the text container of the sequence.</summary>
    private object? _containerView;

    /// <summary>The position at the end of the last run of the last page of the first document.</summary>
    private object? _endOfFirstDocument;

    /// <summary>The position at the start of the first run of the first page of the second document.</summary>
    private object? _startOfSecondDocument;

    /// <summary>The position in the middle of a word of the last run of the last page of the first document.</summary>
    private object? _insideLastWord;

    /// <summary>Gets or sets the number of documents of the sequence.</summary>
    [Params(3, 8)]
    public int Documents { get; set; }

    /// <summary>Creates the sequence and reads the text of all its pages.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var sequence = new FixedDocumentSequence();
        for (var index = 0; index < Documents; index++)
        {
            var document = new FixedDocument();
            for (var page = 0; page < PagesPerDocument; page++)
            {
                var last = index == Documents - 1 && page == PagesPerDocument - 1;
                _ = document.Pages.Add(new PageContent { Child = CreatePage(font, index, page, last) });
            }

            DocumentReference reference = new();
            reference.SetDocument(document);
            sequence.References.Add(reference);
        }

        _container = ((IServiceProvider)sequence).GetService(FlowContainerType);
        var range = AllRangeMethod.Invoke(_container, null)!;
        _start = range.GetType().GetProperty("Start", Members)!.GetValue(range);
        _end = range.GetType().GetProperty("End", Members)!.GetValue(range);
        var textContainer = ((IServiceProvider)sequence).GetService(typeof(FixedPage).Assembly.GetType($"{Namespace}ITextContainer", true)!)!;
        _containerView = textContainer.GetType().GetProperty("TextView", Members)!.GetValue(textContainer);
        var lastLength = LastLine(0).Length;
        _endOfFirstDocument = Place(PagesPerDocument - 1, LinesPerPage - 1, lastLength);
        _startOfSecondDocument = Place(PagesPerDocument, 0, 0);
        _insideLastWord = Place(PagesPerDocument - 1, LinesPerPage - 1, lastLength - WordTail);
        _lastDocumentView = TextViewMethod.Invoke(_container, [(Documents - 1) * PagesPerDocument]);
        _pointerMethod = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextView", true)!.GetMethod("GetTextPositionFromPoint");
        _ = ReadAllText();
    }

    /// <summary>Gives the range of all text and reads its text.</summary>
    /// <returns>The number of characters.</returns>
    [Benchmark(Baseline = true)]
    public int ReadAllText() => TextMethod?.Invoke(_container, [AllRangeMethod.Invoke(_container, null)]) is string text ? text.Length : 0;

    /// <summary>Selects all text, reads the selected text and clears the selection, which updates the highlights of every page of every document.</summary>
    /// <returns>The number of characters of the selection.</returns>
    [Benchmark]
    public int SelectAllAcrossTheDocuments()
    {
        var range = AllRangeMethod.Invoke(_container, null);
        _ = SelectMethod?.Invoke(_container, [range]);
        var length = TextMethod?.Invoke(_container, [range]) is string text ? text.Length : 0;
        _ = SelectMethod?.Invoke(_container, [null]);
        return length;
    }

    /// <summary>Searches forward from the start of the first document for a text that only the last document holds.</summary>
    /// <returns>1 when the search found the text.</returns>
    [Benchmark]
    public int FindInTheLastDocument() =>
        FindMethod.Invoke(_container, [Needle, ForwardFlags, CultureInfo.InvariantCulture, _start, _end]) is null ? 0 : 1;

    /// <summary>Gets the position at a point of the first page of the last document.</summary>
    /// <returns>1 when the page gave a position.</returns>
    [Benchmark]
    public int PositionAtAPointOfTheLastDocument() =>
        _pointerMethod?.Invoke(_lastDocumentView, [new Point(Left + 1, FirstTop + ThirdLine), true]) is null ? 0 : 1;

    /// <summary>Searches for a text that runs from the last line of the first document to the first line of the second document.</summary>
    /// <returns>1 when the search found the text; a search that cannot span documents finds nothing.</returns>
    [Benchmark]
    public int FindAcrossTheDocumentBoundary() =>
        FindMethod.Invoke(_container, [$"{LastLine(0)} {FirstLine(1)}", ForwardFlags, CultureInfo.InvariantCulture, _start, _end]) is null ? 0 : 1;

    /// <summary>Gets the next caret unit after the end of the first document, which is the first position of the second document.</summary>
    /// <returns>1 when the unit is another position than the one it started from.</returns>
    [Benchmark]
    public int NextCaretUnitAcrossTheDocumentBoundary() =>
        NextCaretUnitMethod?.Invoke(_containerView, [_endOfFirstDocument, LogicalDirection.Forward]) is { } next && !ReferenceEquals(next, _endOfFirstDocument) ? 1 : 0;

    /// <summary>Gets the previous caret unit before the start of the second document, which is the last position of the first document.</summary>
    /// <returns>1 when the unit is another position than the one it started from.</returns>
    [Benchmark]
    public int PreviousCaretUnitAcrossTheDocumentBoundary() =>
        NextCaretUnitMethod?.Invoke(_containerView, [_startOfSecondDocument, LogicalDirection.Backward]) is { } previous && !ReferenceEquals(previous, _startOfSecondDocument) ? 1 : 0;

    /// <summary>Gets the unit that a backspace deletes up to, inside a run of the first document.</summary>
    /// <returns>1 when the container view gave a position; the view had none before.</returns>
    [Benchmark]
    public int BackspaceUnitInsideARun() =>
        BackspaceUnitMethod?.Invoke(_containerView, [_insideLastWord]) is null ? 0 : 1;

    /// <summary>Moves a pointer by words from the middle of the last word of the first document over the document boundary to the first word of the second document.</summary>
    /// <returns>The number of moves that moved the pointer.</returns>
    [Benchmark]
    public int WordBoundariesAcrossTheDocumentBoundary()
    {
        if (WordBoundaryMethod is null)
        {
            return 0;
        }

        var pointer = CreatePointerMethod.Invoke(_insideLastWord, null)!;
        var moves = 0;
        for (var step = 0; step < WordSteps; step++)
        {
            moves += WordBoundaryMethod.Invoke(null, [pointer, LogicalDirection.Forward]) is true ? 1 : 0;
        }

        return moves;
    }

    /// <summary>Finds the method of a type that takes one parameter of a type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterTypeName">The name of the type of the one parameter.</param>
    /// <returns>The method; null when there is none.</returns>
    private static MethodInfo? FindOneParameterMethod(Type type, string name, string parameterTypeName)
    {
        foreach (var method in type.GetMethods(Members))
        {
            if (method.Name == name && method.GetParameters() is [var parameter] && parameter.ParameterType.Name == parameterTypeName)
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Creates a page of lines of text.</summary>
    /// <param name="font">The URI of the font file.</param>
    /// <param name="document">The index of the document.</param>
    /// <param name="page">The index of the page in the document.</param>
    /// <param name="last">Whether the page is the last page of the last document, which holds the text to find.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(Uri font, int document, int page, bool last)
    {
        var element = new FixedPage { Width = PageWidth, Height = PageHeight };
        for (var line = 0; line < LinesPerPage; line++)
        {
            var text = last && line == LinesPerPage - 1 ? Needle : LineText(line, page, document);
            _ = element.Children.Add(Label(font, text, FirstTop + (line * LinePitch)));
        }

        return element;
    }

    /// <summary>Gets the text of the last line of the last page of a document.</summary>
    /// <param name="document">The index of the document.</param>
    /// <returns>The text.</returns>
    private static string LastLine(int document) => LineText(LinesPerPage - 1, PagesPerDocument - 1, document);

    /// <summary>Gets the text of the first line of the first page of a document.</summary>
    /// <param name="document">The index of the document.</param>
    /// <returns>The text.</returns>
    private static string FirstLine(int document) => LineText(0, 0, document);

    /// <summary>Gets the text of a line of a page of a document.</summary>
    /// <param name="line">The index of the line.</param>
    /// <param name="page">The index of the page in the document.</param>
    /// <param name="document">The index of the document.</param>
    /// <returns>The text.</returns>
    private static string LineText(int line, int page, int document) => $"Line {line} of page {page} of document {document}";

    /// <summary>Gets the method of the text view interface of a name.</summary>
    /// <param name="name">The name of the method.</param>
    /// <returns>The method; null when the interface has none.</returns>
    private static MethodInfo? FindViewMethod(string name) => typeof(FixedPage).Assembly.GetType($"{Namespace}ITextView", true)!.GetMethod(name, Members);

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

    /// <summary>Creates a position of a place of the text of the sequence.</summary>
    /// <param name="page">The index of the page across the documents.</param>
    /// <param name="run">The index of the run on the page.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The position.</returns>
    private object Place(int page, int run, int offset) =>
        FrozenMethod!.Invoke(_container, [Activator.CreateInstance(typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextPosition", true)!, page, run, offset)])!;

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
