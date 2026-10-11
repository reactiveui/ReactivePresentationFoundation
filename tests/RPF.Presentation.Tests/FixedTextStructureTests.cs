// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that the ruling lines of a fixed page shape its reading order as WPF reads it (<c>FixedSOMLineCollection</c>, <c>FixedSOMTable</c>):
/// a line separates paragraphs and the cells of a ruled table are read cell by cell, row by row.
/// </summary>
[NotInParallel]
public sealed class FixedTextStructureTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 300;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 700;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The distance between the tops of two lines of one paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The y value of a rule between the first and the second line.</summary>
    private const double RuleBetweenLines = 23;

    /// <summary>The left edge of the first column of the table.</summary>
    private const double TableLeft = 10;

    /// <summary>The x value of the line in the middle of the table.</summary>
    private const double TableMiddle = 110;

    /// <summary>The right edge of the table.</summary>
    private const double TableRight = 210;

    /// <summary>The top of the table.</summary>
    private const double TableTop = 20;

    /// <summary>The y value of the line in the middle of the table.</summary>
    private const double TableCenter = 60;

    /// <summary>The bottom of the table.</summary>
    private const double TableBottom = 100;

    /// <summary>The distance of the text from the left edge of its cell.</summary>
    private const double CellPadding = 10;

    /// <summary>The distance of the text from the top edge of its cell.</summary>
    private const double CellTop = 15;

    /// <summary>The x value in the middle of the wide space of the test run.</summary>
    private const double WideSpaceMiddle = 37;

    /// <summary>The left end of a rule that lies beside the text.</summary>
    private const double FarLeft = 300;

    /// <summary>The right end of a rule that lies beside the text.</summary>
    private const double FarRight = 400;

    /// <summary>The height of a thin filled rectangle.</summary>
    private const double BarHeight = 2;

    /// <summary>A scale factor error that is far below the tolerance of the layout comparisons.</summary>
    private const double ScaleRounding = 1e-15;

    /// <summary>The text of two lines of one paragraph.</summary>
    private const string Joined = "AAA BBB";

    /// <summary>The text of two paragraphs.</summary>
    private const string Separated = "AAA\nBBB";

    /// <summary>The width and the height of the test image.</summary>
    private const double ImageSize = 40;

    /// <summary>The top of the test image.</summary>
    private const double ImageTop = 100;

    /// <summary>The top of the text below the test image.</summary>
    private const double BelowImage = 200;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Two lines of text that a horizontal rule divides are two paragraphs; without the rule they are one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ARuleBetweenTwoLinesSeparatesThemIntoParagraphs()
    {
        var withoutRule = Host(Text("AAA", Left, FirstLine), Text("BBB", Left, FirstLine + LinePitch));
        var withRule = Host(
            Text("AAA", Left, FirstLine),
            Text("BBB", Left, FirstLine + LinePitch),
            Rule(0, RuleBetweenLines, TableRight, RuleBetweenLines));

        await Assert.That(CopyAll(withoutRule)).IsEqualTo(Joined);
        await Assert.That(CopyAll(withRule)).IsEqualTo(Separated);
    }

    /// <summary>WPF compares the rotation and scale of two lines exactly, so a line whose scale differs by a rounding error is another paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinesWhoseScaleDiffersByARoundingErrorAreTwoParagraphs()
    {
        var second = Text("BBB", Left, FirstLine + LinePitch);
        second.RenderTransform = new MatrixTransform(1 + ScaleRounding, 0, 0, 1, 0, 0);
        var viewer = Host(Text("AAA", Left, FirstLine), second);

        await Assert.That(CopyAll(viewer)).IsEqualTo(Separated);
    }

    /// <summary>A rule that does not lie between the lines does not separate them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ARuleBesideTheTextDoesNotSeparateIt()
    {
        var viewer = Host(
            Text("AAA", Left, FirstLine),
            Text("BBB", Left, FirstLine + LinePitch),
            Rule(FarLeft, RuleBetweenLines, FarRight, RuleBetweenLines));

        await Assert.That(CopyAll(viewer)).IsEqualTo(Joined);
    }

    /// <summary>A thin filled rectangle is a rule as a stroked line is.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AThinFilledRectangleIsARule()
    {
        var bar = new Path { Data = new RectangleGeometry(new(0, RuleBetweenLines - 1, TableRight, BarHeight)), Fill = Brushes.Black };
        var viewer = Host(Text("AAA", Left, FirstLine), Text("BBB", Left, FirstLine + LinePitch), bar);

        await Assert.That(CopyAll(viewer)).IsEqualTo(Separated);
    }

    /// <summary>The cells of a ruled table are read cell by cell and row by row, whatever the markup order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ACellOfARuledTableIsReadRowByRow()
    {
        var viewer = Host(
            Text("DD", TableMiddle + CellPadding, TableCenter + CellTop),
            Text("AA", TableLeft + CellPadding, TableTop + CellTop),
            Text("CC", TableLeft + CellPadding, TableCenter + CellTop),
            Text("BB", TableMiddle + CellPadding, TableTop + CellTop),
            Rule(TableLeft, TableTop, TableRight, TableTop),
            Rule(TableLeft, TableCenter, TableRight, TableCenter),
            Rule(TableLeft, TableBottom, TableRight, TableBottom),
            Rule(TableLeft, TableTop, TableLeft, TableBottom),
            Rule(TableMiddle, TableTop, TableMiddle, TableBottom),
            Rule(TableRight, TableTop, TableRight, TableBottom));

        await Assert.That(CopyAll(viewer)).IsEqualTo("AA\nBB\nCC\nDD");
    }

    /// <summary>The cells of a table that is drawn as one path of outlines and a path of two lines are found as well.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ATableThatIsDrawnWithPathFiguresIsFound()
    {
        var outline = new PathGeometry();
        outline.Figures.Add(Rectangle(TableLeft, TableTop, TableRight, TableBottom));
        var inner = new PathGeometry();
        inner.Figures.Add(Segment(TableLeft, TableCenter, TableRight, TableCenter));
        inner.Figures.Add(Segment(TableMiddle, TableTop, TableMiddle, TableBottom));
        var viewer = Host(
            Text("DD", TableMiddle + CellPadding, TableCenter + CellTop),
            Text("AA", TableLeft + CellPadding, TableTop + CellTop),
            Text("CC", TableLeft + CellPadding, TableCenter + CellTop),
            Text("BB", TableMiddle + CellPadding, TableTop + CellTop),
            new Path { Data = outline, Stroke = Brushes.Black },
            new Path { Data = inner, Stroke = Brushes.Black });

        await Assert.That(CopyAll(viewer)).IsEqualTo("AA\nBB\nCC\nDD");
    }

    /// <summary>The lines of a canvas count as lines of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheLinesOfACanvasCount()
    {
        var canvas = new Canvas();
        _ = canvas.Children.Add(Rule(0, RuleBetweenLines, TableRight, RuleBetweenLines));
        var viewer = Host(Text("AAA", Left, FirstLine), Text("BBB", Left, FirstLine + LinePitch), canvas);

        await Assert.That(CopyAll(viewer)).IsEqualTo(Separated);
    }

    /// <summary>A wide space of a glyph run that a vertical line crosses splits the run into two runs that are read as two paragraphs.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AWideSpaceThatALineCrossesSplitsTheRun()
    {
        var withoutLine = Host(WideRun());
        var withLine = Host(WideRun(), Rule(WideSpaceMiddle, 0, WideSpaceMiddle, TableBottom));

        await Assert.That(CopyAll(withoutLine)).IsEqualTo("AA BB");
        await Assert.That(CopyAll(withLine)).IsEqualTo("AA\nBB");
    }

    /// <summary>An image element or a path with an image brush is one embedded object in the text of its own paragraph, read as a space.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnImageIsOneEmbeddedObject()
    {
        var image = new Image { Width = ImageSize, Height = ImageSize };
        FixedPage.SetLeft(image, Left);
        FixedPage.SetTop(image, ImageTop);
        var painted = new Path { Data = new RectangleGeometry(new(Left, ImageTop, ImageSize, ImageSize)), Fill = new ImageBrush() };

        await Assert.That(CopyAll(Host(Text("AA", Left, FirstLine), image, Text("BB", Left, BelowImage)))).IsEqualTo("AA\n \nBB");
        await Assert.That(CopyAll(Host(Text("AA", Left, FirstLine), painted, Text("BB", Left, BelowImage)))).IsEqualTo("AA\n \nBB");
        await Assert.That(CopyAll(Host(Text("AA", Left, FirstLine), Text("BB", Left, BelowImage)))).IsEqualTo("AA\nBB");
    }

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="text">The text.</param>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Text(string text, double left, double top)
    {
        var glyphs = new Glyphs
        {
            FontUri = GlyphsFontFixture.Source,
            UnicodeString = text,
            FontRenderingEmSize = Em,
            Fill = Brushes.Black,
        };
        FixedPage.SetLeft(glyphs, left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Creates a glyph run whose space is five times as wide as the space of its font, at the origin that its attributes give.</summary>
    /// <returns>The element.</returns>
    private static Glyphs WideRun() => new()
    {
        FontUri = GlyphsFontFixture.Source,
        UnicodeString = "AA BB",
        Indices = ";;,300;;",
        FontRenderingEmSize = Em,
        Fill = Brushes.Black,
        OriginX = Left,
        OriginY = FirstLine + Em,
    };

    /// <summary>Creates a stroked line.</summary>
    /// <param name="x1">The x value of the first end.</param>
    /// <param name="y1">The y value of the first end.</param>
    /// <param name="x2">The x value of the second end.</param>
    /// <param name="y2">The y value of the second end.</param>
    /// <returns>The path.</returns>
    private static Path Rule(double x1, double y1, double x2, double y2) => new() { Data = new LineGeometry(new(x1, y1), new(x2, y2)), Stroke = Brushes.Black };

    /// <summary>Creates a closed figure of four lines.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    /// <returns>The figure.</returns>
    private static PathFigure Rectangle(double left, double top, double right, double bottom)
    {
        var figure = new PathFigure { StartPoint = new(left, top), IsClosed = true };
        figure.Segments.Add(new LineSegment(new(right, top), true));
        figure.Segments.Add(new LineSegment(new(right, bottom), true));
        figure.Segments.Add(new LineSegment(new(left, bottom), true));
        return figure;
    }

    /// <summary>Creates an open figure of one line.</summary>
    /// <param name="x1">The x value of the first end.</param>
    /// <param name="y1">The y value of the first end.</param>
    /// <param name="x2">The x value of the second end.</param>
    /// <param name="y2">The y value of the second end.</param>
    /// <returns>The figure.</returns>
    private static PathFigure Segment(double x1, double y1, double x2, double y2)
    {
        var figure = new PathFigure { StartPoint = new(x1, y1) };
        figure.Segments.Add(new LineSegment(new(x2, y2), true));
        return figure;
    }

    /// <summary>Selects all text of a viewer and copies it.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text on the clipboard.</returns>
    private static string CopyAll(DocumentViewer viewer)
    {
        ApplicationCommands.SelectAll.Execute(null, viewer);
        ApplicationCommands.Copy.Execute(null, viewer);
        return Clipboard.GetText();
    }

    /// <summary>Hosts a viewer of a one page document and lays it out.</summary>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(params UIElement[] elements)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var element in elements)
        {
            _ = page.Children.Add(element);
        }

        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        var viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            grid.InvalidateMeasure();
            grid.Measure(new(ViewerWidth, ViewerHeight));
            grid.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            grid.UpdateLayout();
        }

        return viewer;
    }
}
#endif
