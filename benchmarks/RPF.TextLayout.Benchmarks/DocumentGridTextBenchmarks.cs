// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the text of the document grid of a viewer of a 24 page fixed document through its entry points: a zoom with the selection in view, which keeps
/// the selection in the middle; the keyboard selection of the next lines, which brings the caret into view; the query whether Select All can run, which
/// each selection command asks; the page of a text position, which the paginator and the text view of the grid ask for each position; and the text of a page
/// read again after the text was forgotten, which lays the page out first.
/// </summary>
[MemoryDiagnoser]
public class DocumentGridTextBenchmarks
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

    /// <summary>The number of keyboard moves of the line benchmark.</summary>
    private const int Steps = 8;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of layout passes that follow a change.</summary>
    private const int ChangePasses = 2;

    /// <summary>The zoom that the zoom benchmark changes to, in percent.</summary>
    private const double ZoomedPercent = 150;

    /// <summary>The zoom of the viewer, in percent.</summary>
    private const double NormalPercent = 100;

    /// <summary>The number of characters of the selection.</summary>
    private const int SelectedCharacters = 4;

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

    /// <summary>The method that makes a position of a place.</summary>
    private static readonly MethodInfo CreatePointerMethod = ContainerType.GetMethod("CreateFrozenPointer", Members, [PlaceType])!;

    /// <summary>The method that selects between an anchor and an active end.</summary>
    private static readonly MethodInfo SelectMethod = ContainerType.GetMethod(nameof(Select), Members, [PointerType, PointerType])!;

    /// <summary>The method that gives the page of a position.</summary>
    private static readonly MethodInfo PageNumberMethod = ContainerType.GetMethod("GetPageNumber", Members, [PointerType])!;

    /// <summary>The method that forgets the text that was read.</summary>
    private static readonly MethodInfo InvalidateMethod = ContainerType.GetMethod("Invalidate", Members, Type.EmptyTypes)!;

    /// <summary>The method that reads the runs of a page.</summary>
    private static readonly MethodInfo RunsMethod = ContainerType.GetMethod("GetRuns", Members, [typeof(int)])!;

    /// <summary>The viewer of the document.</summary>
    private DocumentViewer? _viewer;

    /// <summary>The host of the viewer.</summary>
    private Grid? _host;

    /// <summary>The text container of the document.</summary>
    private object? _container;

    /// <summary>The anchor of the selection on the second page.</summary>
    private object? _anchor;

    /// <summary>The active end of the selection on the second page.</summary>
    private object? _active;

    /// <summary>The arguments of the page lookup of a position on the last page.</summary>
    private object?[] _lastPagePosition = [];

    /// <summary>The arguments of the read of the runs of the second page.</summary>
    private object?[] _secondPage = [];

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(24)]
    public int Pages { get; set; }

    /// <summary>Creates the document, shows it in a viewer and makes the selection on the second page.</summary>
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
        _anchor = Place(1, 0, 0);
        _active = Place(1, 0, SelectedCharacters);
        _lastPagePosition = [Place(Pages - 1, LinesPerParagraph, 1)];
        _secondPage = [1];
    }

    /// <summary>Zooms in and back with a selection on the second page, which the grid keeps in view.</summary>
    /// <returns>The vertical offset after the zoom.</returns>
    [Benchmark]
    public double ZoomWithTheSelectionInView()
    {
        Select();
        _viewer!.Zoom = ZoomedPercent;
        Layout(ChangePasses);
        var offset = _viewer.VerticalOffset;
        _viewer.Zoom = NormalPercent;
        Layout(ChangePasses);
        return offset + _viewer.VerticalOffset;
    }

    /// <summary>Selects the next lines with the keyboard from the selection on the second page, one line at a time.</summary>
    /// <returns>The vertical offset after the moves.</returns>
    [Benchmark]
    public double SelectDownByLines()
    {
        Select();
        for (var step = 0; step < Steps; step++)
        {
            EditingCommands.SelectDownByLine.Execute(null, _viewer);
        }

        Layout(1);
        return _viewer!.VerticalOffset;
    }

    /// <summary>Asks whether Select All can run, as the command manager does for each selection command.</summary>
    /// <returns>1 when it can.</returns>
    [Benchmark]
    public int SelectAllCanExecute() => ApplicationCommands.SelectAll.CanExecute(null, _viewer) ? 1 : 0;

    /// <summary>Gets the page of a position on the last page.</summary>
    /// <returns>The page index.</returns>
    [Benchmark]
    public int PageNumberOfAPosition() => (int)PageNumberMethod.Invoke(_container, _lastPagePosition)!;

    /// <summary>Forgets the text that was read and reads the text of the second page again.</summary>
    /// <returns>The hash of the runs.</returns>
    [Benchmark]
    public int ReadAPageAgain()
    {
        _ = InvalidateMethod.Invoke(_container, null);
        return RunsMethod.Invoke(_container, _secondPage)!.GetHashCode();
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

    /// <summary>Creates a page of paragraphs.</summary>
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
                var glyphs = new Glyphs { FontUri = font, UnicodeString = $"Line {line} of paragraph {paragraph} on page {page} has words", FontRenderingEmSize = Em, Fill = Brushes.Black };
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

    /// <summary>Selects the characters on the second page and scrolls back to the top.</summary>
    private void Select()
    {
        _viewer!.VerticalOffset = 0;
        _ = SelectMethod.Invoke(_container, [_anchor, _active]);
        Layout(1);
    }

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
