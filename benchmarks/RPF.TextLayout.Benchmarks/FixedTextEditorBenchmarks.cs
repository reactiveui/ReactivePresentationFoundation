// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the selection of the text of a 24 page fixed document in a viewer through its entry points: the keyboard selection commands (line end, lines down
/// and up, line start, words), the highlights that a selection over three pages makes and their drawing, and a search from the start of the document for a
/// text of its last page, a click and a double click on a word of the first page, and the rectangles and end carets of an annotation over a paragraph
/// of the first page. The container is internal, so the benchmark reaches it through the service provider of the document.
/// </summary>
public class FixedTextEditorBenchmarks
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

    /// <summary>The number of lines of a paragraph.</summary>
    private const int LinesPerParagraph = 4;

    /// <summary>The number of paragraphs of a page.</summary>
    private const int ParagraphsPerPage = 6;

    /// <summary>The number of line moves down of the keyboard benchmark.</summary>
    private const int LinesDown = 6;

    /// <summary>The number of line moves up of the keyboard benchmark.</summary>
    private const int LinesUp = 2;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of characters of the caret selection on the second page.</summary>
    private const int CaretOffset = 5;

    /// <summary>The distance from the left edge of the text to the point that the click benchmarks press, inside the word "paragraph".</summary>
    private const double WordX = 72;

    /// <summary>Half the em size, which puts the pressed point in the middle of a line.</summary>
    private const double HalfEm = 5;

    /// <summary>The line of the first paragraph that the clicked word is on.</summary>
    private const int WordLine = 2;

    /// <summary>The number of clicks in a row that select a word.</summary>
    private const int DoubleClick = 2;

    /// <summary>The offset in its run of the start of the annotated range.</summary>
    private const int AnchorStartOffset = 2;

    /// <summary>The last line of the second paragraph, where the annotated range ends.</summary>
    private const int AnchorEndLine = (2 * LinesPerParagraph) - 1;

    /// <summary>The run of the last page of the selection where the highlighted selection ends.</summary>
    private const int SelectionEndRun = 2;

    /// <summary>The page where the highlighted selection ends.</summary>
    private const int LastSelectedPage = 3;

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

    /// <summary>The type of the positions of the text object model.</summary>
    private static readonly Type PointerType = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextPointer", true)!;

    /// <summary>The type of the places of the text of a page.</summary>
    private static readonly Type PlaceType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextPosition", true)!;

    /// <summary>The type of the adorner that draws the highlights of a page.</summary>
    private static readonly Type HighlightType = typeof(FixedPage).Assembly.GetType($"{Namespace}HighlightVisual", true)!;

    /// <summary>The method that makes a position of a place.</summary>
    private static readonly MethodInfo CreatePointerMethod = ContainerType.GetMethod("CreateFrozenPointer", Members, [PlaceType])!;

    /// <summary>The method that selects between an anchor and an active end.</summary>
    private static readonly MethodInfo SelectMethod = ContainerType.GetMethod("Select", Members, [PointerType, PointerType])!;

    /// <summary>The type of the options of a search.</summary>
    private static readonly Type FindFlagsType = typeof(FixedPage).Assembly.GetType($"{Namespace}FindFlags", true)!;

    /// <summary>The method that finds a text between two positions.</summary>
    private static readonly MethodInfo FindMethod = ContainerType.GetMethod("Find", Members, [typeof(string), FindFlagsType, typeof(CultureInfo), PointerType, PointerType])!;

    /// <summary>The search options without flags.</summary>
    private static readonly object NoFlags = Enum.ToObject(FindFlagsType, 0);

    /// <summary>The method that gives the page element of a page index.</summary>
    private static readonly MethodInfo PageMethod = ContainerType.GetMethod("GetPage", Members, [typeof(int)])!;

    /// <summary>The method that gives the highlight adorner of a page.</summary>
    private static readonly MethodInfo HighlightVisualMethod = HighlightType.GetMethod("GetHighlightVisual", Members, [typeof(FixedPage)])!;

    /// <summary>The method that draws an adorner.</summary>
    private static readonly MethodInfo RenderMethod = HighlightType.GetMethod("OnRender", Members, [typeof(DrawingContext)])!;

    /// <summary>The editor that a viewer selects fixed text with.</summary>
    private static readonly PropertyInfo EditorProperty = typeof(DocumentViewer).GetProperty("FixedTextEditor", Members)!;

    /// <summary>The method of the editor that handles a press of the mouse.</summary>
    private static readonly MethodInfo MouseDownMethod = EditorProperty.PropertyType.GetMethod("OnMouseDown", Members, [typeof(Point), typeof(int)])!;

    /// <summary>The method of the editor that handles a release of the mouse.</summary>
    private static readonly MethodInfo MouseUpMethod = EditorProperty.PropertyType.GetMethod("OnMouseUp", Members, Type.EmptyTypes)!;

    /// <summary>The type of a range of the text of a fixed document.</summary>
    private static readonly Type RangeType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextRange", true)!;

    /// <summary>The type of the anchor of an annotation over the text of a fixed document.</summary>
    private static readonly Type AnchorType = typeof(FixedPage).Assembly.GetType("MS.Internal.Annotations.FixedTextAnchor", true)!;

    /// <summary>The interface through which the annotation components measure an anchor.</summary>
    private static readonly Type AnchorRangeType = typeof(FixedPage).Assembly.GetType("MS.Internal.Annotations.IAnchorRange", true)!;

    /// <summary>The method that gives the rectangles of an anchor in the coordinates of an element.</summary>
    private static readonly MethodInfo RectanglesMethod = AnchorRangeType.GetMethod("GetRectangles", Members, [typeof(UIElement)])!;

    /// <summary>The method that gives the caret rectangle of the start of an anchor.</summary>
    private static readonly MethodInfo StartRectangleMethod = AnchorRangeType.GetMethod("GetStartRectangle", Members, [typeof(UIElement)])!;

    /// <summary>The method that gives the caret rectangle of the end of an anchor.</summary>
    private static readonly MethodInfo EndRectangleMethod = AnchorRangeType.GetMethod("GetEndRectangle", Members, [typeof(UIElement)])!;

    /// <summary>The viewer of the document.</summary>
    private DocumentViewer? _viewer;

    /// <summary>The host of the viewer.</summary>
    private Grid? _host;

    /// <summary>The text container of the document.</summary>
    private object? _container;

    /// <summary>The caret on the second page.</summary>
    private object? _caret;

    /// <summary>The start of the highlighted selection on the second page.</summary>
    private object? _selectionStart;

    /// <summary>The end of the highlighted selection on the fourth page.</summary>
    private object? _selectionEnd;

    /// <summary>The start of the document.</summary>
    private object? _documentStart;

    /// <summary>The end of the document.</summary>
    private object? _documentEnd;

    /// <summary>The drawing that the highlights are drawn into.</summary>
    private DrawingGroup? _drawing;

    /// <summary>The editor of the viewer.</summary>
    private object? _editor;

    /// <summary>A point inside a word of the third line of the first page, in the coordinates of the viewer.</summary>
    private Point _wordPoint;

    /// <summary>The anchor of an annotation over the second paragraph of the first page.</summary>
    private object? _anchor;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(24)]
    public int Pages { get; set; }

    /// <summary>Creates the document, shows it in a viewer and makes the positions of the workloads.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var document = new FixedDocument();
        for (var page = 0; page < Pages; page++)
        {
            _ = document.Pages.Add(new PageContent { Child = CreatePage(font, page) });
        }

        _viewer = new() { Document = document };
        _host = new() { Width = ViewerWidth, Height = ViewerHeight };
        _ = _host.Children.Add(new AdornerDecorator { Child = _viewer });
        Layout(LayoutPasses);
        _container = ((IServiceProvider)document).GetService(ContainerType)!;
        _caret = Place(1, 0, CaretOffset);
        _selectionStart = Place(1, 1, CaretOffset);
        _selectionEnd = Place(LastSelectedPage, SelectionEndRun, CaretOffset);
        _documentStart = Place(0, 0, 0);
        _documentEnd = Place(Pages - 1, (LinesPerParagraph * ParagraphsPerPage) - 1, CaretOffset);
        _drawing = new();
        _editor = EditorProperty.GetValue(_viewer);
        var firstPage = (FixedPage)PageMethod.Invoke(_container, [0])!;
        _wordPoint = firstPage.TransformToAncestor(_viewer).Transform(new(Left + WordX, FirstTop + (LinePitch * WordLine) + HalfEm));
        object[] ends = [Place(0, LinesPerParagraph, AnchorStartOffset), Place(0, AnchorEndLine, CaretOffset)];
        var range = Activator.CreateInstance(RangeType, BindingFlags.Instance | BindingFlags.NonPublic, null, ends, null)!;
        _anchor = Activator.CreateInstance(AnchorType, BindingFlags.Instance | BindingFlags.NonPublic, null, [_container, range], null)!;
    }

    /// <summary>Selects from a caret on the second page with the keyboard: to the line end, lines down and up, to the line start, and a word left and right.</summary>
    /// <returns>The vertical offset of the viewer after the moves.</returns>
    [Benchmark]
    public double SelectByKeyboard()
    {
        _viewer!.VerticalOffset = 0;
        _ = SelectMethod.Invoke(_container, [_caret, _caret]);
        EditingCommands.SelectToLineEnd.Execute(null, _viewer);
        for (var step = 0; step < LinesDown; step++)
        {
            EditingCommands.SelectDownByLine.Execute(null, _viewer);
        }

        for (var step = 0; step < LinesUp; step++)
        {
            EditingCommands.SelectUpByLine.Execute(null, _viewer);
        }

        EditingCommands.SelectToLineStart.Execute(null, _viewer);
        EditingCommands.SelectRightByWord.Execute(null, _viewer);
        EditingCommands.SelectLeftByWord.Execute(null, _viewer);
        Layout(1);
        return _viewer.VerticalOffset;
    }

    /// <summary>Selects from the second to the fourth page, which makes the highlights of three pages, draws the highlights of those pages and clears the selection.</summary>
    /// <returns>The number of pages whose highlights were drawn.</returns>
    [Benchmark]
    public int HighlightAfterSelectionChange()
    {
        _ = SelectMethod.Invoke(_container, [_selectionStart, _selectionEnd]);
        var drawn = 0;
        for (var page = 1; page <= LastSelectedPage; page++)
        {
            if (PageMethod.Invoke(_container, [page]) is not FixedPage element || HighlightVisualMethod.Invoke(null, [element]) is not { } visual)
            {
                continue;
            }

            using (var context = _drawing!.Open())
            {
                _ = RenderMethod.Invoke(visual, [context]);
            }

            drawn++;
        }

        _ = SelectMethod.Invoke(_container, [_selectionStart, _selectionStart]);
        return drawn;
    }

    /// <summary>Searches from the start of the document for a text that only the last page holds.</summary>
    /// <returns>1 when the text was found.</returns>
    [Benchmark]
    public int FindOnTheLastPage() =>
        FindMethod.Invoke(_container, [$"on page {Pages - 1} has", NoFlags, CultureInfo.InvariantCulture, _documentStart, _documentEnd]) is null ? 0 : 1;

    /// <summary>Clicks inside a word of the first page, which hit tests the page and puts the caret, and releases the mouse.</summary>
    /// <returns>1 when the editor ran.</returns>
    [Benchmark]
    public int ClickOnAPage()
    {
        _ = MouseDownMethod.Invoke(_editor, [_wordPoint, 1]);
        _ = MouseUpMethod.Invoke(_editor, null);
        return 1;
    }

    /// <summary>Double clicks inside a word of the first page, which hit tests the page twice and selects the word.</summary>
    /// <returns>1 when the editor ran.</returns>
    [Benchmark]
    public int DoubleClickAWord()
    {
        _ = MouseDownMethod.Invoke(_editor, [_wordPoint, 1]);
        _ = MouseUpMethod.Invoke(_editor, null);
        _ = MouseDownMethod.Invoke(_editor, [_wordPoint, DoubleClick]);
        _ = MouseUpMethod.Invoke(_editor, null);
        return 1;
    }

    /// <summary>Measures the annotation of a paragraph of the first page as its components do: its rectangles in the viewer and the carets of its ends.</summary>
    /// <returns>The number of rectangles.</returns>
    [Benchmark]
    public int AnnotationRectanglesOfAPage()
    {
        var rectangles = (System.Collections.ICollection)RectanglesMethod.Invoke(_anchor, [_viewer])!;
        var start = (Rect)StartRectangleMethod.Invoke(_anchor, [_viewer])!;
        var end = (Rect)EndRectangleMethod.Invoke(_anchor, [_viewer])!;
        return rectangles.Count + (start.IsEmpty ? 0 : 1) + (end.IsEmpty ? 0 : 1);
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

    /// <summary>Creates a page of paragraphs whose lines have different lengths.</summary>
    /// <param name="font">The URI of the font file.</param>
    /// <param name="page">The index of the page.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(Uri font, int page)
    {
        var element = new FixedPage { Width = PageWidth, Height = PageHeight };
        var top = FirstTop;
        for (var paragraph = 0; paragraph < ParagraphsPerPage; paragraph++)
        {
            for (var line = 0; line < LinesPerParagraph; line++)
            {
                var text = line == 1 ? $"Short {line}" : $"Line {line} of paragraph {paragraph} on page {page} has words";
                var glyphs = new Glyphs { FontUri = font, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
                FixedPage.SetLeft(glyphs, Left);
                FixedPage.SetTop(glyphs, top);
                _ = element.Children.Add(glyphs);
                top += LinePitch;
            }

            top += ParagraphPitch - LinePitch;
        }

        return element;
    }

    /// <summary>Makes a position of a place.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="run">The index of the run on the page.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The frozen position.</returns>
    private object Place(int page, int run, int offset) => CreatePointerMethod.Invoke(_container, [Activator.CreateInstance(PlaceType, page, run, offset)])!;

    /// <summary>Measures and arranges the host.</summary>
    /// <param name="passes">The number of passes.</param>
    private void Layout(int passes)
    {
        for (var pass = 0; pass < passes; pass++)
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
