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
/// Reads the text of the pages of a fixed document, which puts each page in the flow order of the text container, with deterministic character
/// measurement. The container is internal, so the benchmark reaches it through the document's service provider and forgets what it read before each
/// operation with its <c>Invalidate</c> method, which only the framework calls.
/// </summary>
[MemoryDiagnoser]
public class FixedPageStructureBenchmarks
{
    /// <summary>The number of lines of a page.</summary>
    private const int LinesPerPage = 20;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 800;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 20;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 20;

    /// <summary>The distance between the tops of two lines.</summary>
    private const double LinePitch = 20;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The name of the internal type of the text container.</summary>
    private const string ContainerTypeName = "System.Windows.Documents.FixedTextContainer";

    /// <summary>The name of the method that forgets the text that was read.</summary>
    private const string InvalidateMethod = "Invalidate";

    /// <summary>The name of the method that reads a page and gives its text runs, which the flow order of the page is made with; the state before the flow order had it too.</summary>
    private const string ReadPageMethod = "GetRuns";

    /// <summary>The paths of the font files that the glyph runs of the pages name, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The viewer that holds the document.</summary>
    private DocumentViewer _viewer = new();

    /// <summary>The method of the container that forgets the text that was read.</summary>
    private Action _invalidate = static () => { };

    /// <summary>The method of the container that reads a page.</summary>
    private Func<int, object?> _readPage = static _ => null;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(10, 50, 200)]
    public int Pages { get; set; }

    /// <summary>Creates the document, shows it in a viewer and reaches its text container.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var document = new FixedDocument();
        for (var index = 0; index < Pages; index++)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            for (var line = 0; line < LinesPerPage; line++)
            {
                _ = page.Children.Add(Label(font, $"Line {line} of page {index}", FirstTop + (line * LinePitch)));
            }

            _ = document.Pages.Add(new PageContent { Child = page });
        }

        _viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = _viewer });
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            grid.InvalidateMeasure();
            grid.Measure(new(ViewerWidth, ViewerHeight));
            grid.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            grid.UpdateLayout();
        }

        var type = typeof(FixedPage).Assembly.GetType(ContainerTypeName, true)!;
        var container = ((IServiceProvider)document).GetService(type)!;
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        _invalidate = (Action)Delegate.CreateDelegate(typeof(Action), container, type.GetMethod(InvalidateMethod, Flags)!);
        _readPage = (Func<int, object?>)Delegate.CreateDelegate(typeof(Func<int, object?>), container, type.GetMethod(ReadPageMethod, Flags)!);
    }

    /// <summary>Forgets the text that was read, so that each operation reads the pages again.</summary>
    [IterationSetup(Targets = [nameof(ReadAllPagesThroughCommand), nameof(ReadPagesBackToFront)])]
    public void Forget() => _invalidate();

    /// <summary>
    /// Asks whether the select-all command can run, which reads every page in order to find the first and last text; the first read of a page puts its
    /// nodes in the flow order.
    /// </summary>
    /// <returns>Whether the command can run.</returns>
    [Benchmark]
    public bool ReadAllPagesThroughCommand() => ApplicationCommands.SelectAll.CanExecute(null, _viewer);

    /// <summary>Reads the pages from the last to the first, which replaces the nodes before every node that was added so far.</summary>
    /// <returns>The text runs of the first page.</returns>
    [Benchmark]
    public object? ReadPagesBackToFront()
    {
        object? first = null;
        for (var page = Pages - 1; page >= 0; page--)
        {
            first = _readPage(page);
        }

        return first;
    }

    /// <summary>Gets the text runs of a page that was read before.</summary>
    /// <returns>The text runs.</returns>
    [Benchmark]
    public object? ReadPageAgain()
    {
        _ = _readPage(0);
        return _readPage(0);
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

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
