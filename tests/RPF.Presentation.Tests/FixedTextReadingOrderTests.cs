// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that the text of a fixed page is selected, copied and found in the reading order that WPF infers from the layout of the page
/// (<c>FixedSOMPageConstructor</c>), not in markup order.
/// </summary>
[NotInParallel]
public sealed class FixedTextReadingOrderTests
{
    /// <summary>The width of a page, wide enough for two columns that are more than 200 units apart.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 600;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the left column.</summary>
    private const double LeftColumn = 10;

    /// <summary>The left edge of the right column.</summary>
    private const double RightColumn = 400;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The distance between the tops of two lines of one paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The top of the body of a page.</summary>
    private const double BodyTop = 100;

    /// <summary>The width of two characters of the fixture font.</summary>
    private const double TwoCharacters = 12;

    /// <summary>The distance of a run that is clear of another run on the same line.</summary>
    private const double FarOffset = 48;

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The bidirectional level of right to left text.</summary>
    private const int RightToLeft = 1;

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The tool tip of the button to the next match.</summary>
    private const string FindNext = "Find Next";

    /// <summary>The tolerance of coordinates.</summary>
    private const double Tolerance = 0.01;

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

    /// <summary>
    /// The markup lists the right column first; the page structure puts the groups in reading order, so the left column is read first.
    /// The two lines of a column are one paragraph and join by a space; the columns are separated by a line break.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnsAreReadOneAfterTheOther()
    {
        var viewer = Host(
            new("DD", RightColumn, FirstLine),
            new("EE", RightColumn, FirstLine + LinePitch),
            new("AA", LeftColumn, FirstLine),
            new("BB", LeftColumn, FirstLine + LinePitch));

        await Assert.That(CopyAll(viewer)).IsEqualTo("AA BB\nDD EE");
    }

    /// <summary>A heading that comes after the body in markup but lies above it is read first.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AHeadingAfterTheBodyInMarkupIsReadFirst()
    {
        var viewer = Host(
            new("AAA", LeftColumn, BodyTop),
            new("BBB", LeftColumn, FirstLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BBB\nAAA");
    }

    /// <summary>Left to right runs of one line keep their markup order, as WPF sorts them by markup and not by position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LeftToRightRunsOfALineKeepTheirMarkupOrder()
    {
        var viewer = Host(
            new("BB", LeftColumn + FarOffset, FirstLine),
            new("AA", LeftColumn, FirstLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BB AA");
    }

    /// <summary>Right to left runs of one line are read from the right, whatever their markup order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RightToLeftRunsOfALineAreReadFromTheRight()
    {
        var viewer = Host(
            new("AA", LeftColumn, FirstLine, RightToLeft),
            new("BB", LeftColumn + FarOffset, FirstLine, RightToLeft));

        await Assert.That(CopyAll(viewer)).IsEqualTo("BB AA");
    }

    /// <summary>Two runs where the second starts at the end of the first are two parts of one word and are copied without a space.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AdjacentRunsAreCopiedWithoutASpace()
    {
        var viewer = Host(
            new("AB", LeftColumn, FirstLine),
            new("CD", LeftColumn + TwoCharacters, FirstLine));

        await Assert.That(CopyAll(viewer)).IsEqualTo("ABCD");
    }

    /// <summary>A line that ends in a hyphen continues on the next line without a space.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AHyphenAtTheEndOfALineJoinsTheNextLineWithoutASpace()
    {
        var viewer = Host(
            new("AB-", LeftColumn, FirstLine),
            new("CD", LeftColumn, FirstLine + LinePitch));

        await Assert.That(CopyAll(viewer)).IsEqualTo("AB-CD");
    }

    /// <summary>Find selects the first match in reading order, which is the heading although it comes last in markup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindStartsAtTheFirstMatchInReadingOrder()
    {
        var viewer = Host(
            new("AB", LeftColumn, BodyTop),
            new("AB", LeftColumn, FirstLine));
        var host = ShowFind(viewer);
        FlowDocumentPageViewerStyleTests.Find<TextBox>(host)!.Text = "B";

        FlowDocumentPageViewerStyleTests.Find<Button>(host, static button => (button.ToolTip as string) == FindNext)!.RaiseEvent(new(ButtonBase.ClickEvent));

        var page = PageOf(viewer);
        var adorner = AdornerLayer.GetAdornerLayer(page)!.GetAdorners(page)![0];
        var (offset, _) = FindHighlight(Draw(adorner), Matrix.Identity)!.Value;
        await Assert.That(offset.OffsetY).IsEqualTo(FirstLine).Within(Tolerance);
    }

    /// <summary>The selection of a drag from the heading to the body covers both paragraphs in reading order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingFromTheHeadingToTheBodySelectsInReadingOrder()
    {
        var viewer = Host(
            new("AAA", LeftColumn, BodyTop),
            new("BBB", LeftColumn, FirstLine));
        var page = PageOf(viewer);
        var start = page.TranslatePoint(new(LeftColumn + 1, FirstLine + MiddleOfLine), viewer);
        var end = page.TranslatePoint(new(LeftColumn + TwoCharacters + 1, BodyTop + MiddleOfLine), viewer);

        viewer.DispatchPointerMoved(start);
        viewer.DispatchPointerPressed(start);
        viewer.DispatchPointerMoved(end);
        viewer.DispatchPointerReleased(end);
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("BBB\nAA");
    }

    /// <summary>Finds the rectangle that is drawn with the selection brush.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <param name="matrix">The transform of the drawing so far.</param>
    /// <returns>The transform of the rectangle and its bounds, or null when there is none.</returns>
    private static (Matrix Transform, Rect Bounds)? FindHighlight(Drawing? drawing, Matrix matrix)
    {
        if (drawing is GeometryDrawing { Geometry: { } geometry } leaf && ReferenceEquals(leaf.Brush, SystemColors.HighlightBrush))
        {
            return (matrix, geometry.Bounds);
        }

        if (drawing is not DrawingGroup group)
        {
            return null;
        }

        var inner = group.Transform is { } transform ? transform.Value * matrix : matrix;
        foreach (var child in group.Children)
        {
            if (FindHighlight(child, inner) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Renders an element and returns what it retained.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The drawing, or null when the element drew nothing.</returns>
    private static DrawingGroup? Draw(UIElement element)
    {
        element.InvalidateVisual();
        using (DrawingRecorder recorder = new())
        {
            element.RenderDrawing(recorder);
        }

        return VisualTreeHelper.GetDrawing(element);
    }

    /// <summary>Gets the page of a viewer of a one page document.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The page element.</returns>
    private static FixedPage PageOf(DocumentViewer viewer) => ((FixedDocument)viewer.Document!).Pages[0].GetPageRoot(false)!;

    /// <summary>Selects all text of a viewer and copies it.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text on the clipboard.</returns>
    private static string CopyAll(DocumentViewer viewer)
    {
        ApplicationCommands.SelectAll.Execute(null, viewer);
        ApplicationCommands.Copy.Execute(null, viewer);
        return Clipboard.GetText();
    }

    /// <summary>Shows the find tool bar of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The host of the find tool bar.</returns>
    private static ContentControl ShowFind(DocumentViewer viewer)
    {
        ApplicationCommands.Find.Execute(null, viewer);
        Layout((FrameworkElement)viewer.Parent);
        return (ContentControl)viewer.Template!.FindName(FindHostName, viewer)!;
    }

    /// <summary>Measures and arranges a host until the viewer has settled.</summary>
    /// <param name="host">The host.</param>
    private static void Layout(FrameworkElement host)
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            host.InvalidateMeasure();
            host.Measure(new(ViewerWidth, ViewerHeight));
            host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            host.UpdateLayout();
        }
    }

    /// <summary>Hosts a viewer of a one page document in an adorner decorator and lays it out.</summary>
    /// <param name="runs">The runs of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(params Run[] runs)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var run in runs)
        {
            var glyphs = new Glyphs
            {
                FontUri = GlyphsFontFixture.Source,
                UnicodeString = run.Text,
                FontRenderingEmSize = Em,
                Fill = Brushes.Black,
                BidiLevel = run.Bidi,
            };
            FixedPage.SetLeft(glyphs, run.Left);
            FixedPage.SetTop(glyphs, run.Top);
            _ = page.Children.Add(glyphs);
        }

        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        var viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return viewer;
    }

    /// <summary>A glyph run of a test page.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Left">The left edge.</param>
    /// <param name="Top">The top edge.</param>
    /// <param name="Bidi">The bidirectional level.</param>
    private sealed record Run(string Text, double Left, double Top, int Bidi = 0);
}
#endif
