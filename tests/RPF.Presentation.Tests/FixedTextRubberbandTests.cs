// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Buffers.Binary;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the rubber band selection of a fixed document: a click with Alt turns the mode on, dragging selects a rectangle of the page,
/// and Copy puts the text and an image of the rectangle on the clipboard; a click without Alt turns the mode off.
/// The page holds a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD".
/// </summary>
[NotInParallel]
public sealed class FixedTextRubberbandTests
{
    /// <summary>The line break after each line of the copied text.</summary>
    private const string LineBreak = "\r\n";

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 600;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The top of the second line of the first paragraph.</summary>
    private const double SecondLine = 24;

    /// <summary>The top of the second paragraph.</summary>
    private const double SecondParagraph = 100;

    /// <summary>The left edge of the rectangle that covers the word CD.</summary>
    private const double RectLeft = 25;

    /// <summary>The right edge of the rectangle that covers the word CD.</summary>
    private const double RectRight = 37;

    /// <summary>The top of the rectangle that covers the first line.</summary>
    private const double RectTop = 12;

    /// <summary>The bottom of the rectangle that covers the first line.</summary>
    private const double RectBottom = 20;

    /// <summary>The distance of a point that lies in the first character of the first line.</summary>
    private const double InsideFirstCharacter = 1;

    /// <summary>The distance left of the text where a rectangle that covers whole lines starts.</summary>
    private const double OutsideLeft = 2;

    /// <summary>The advance of one character.</summary>
    private const double CharacterWidth = 6;

    /// <summary>The offset of the width in the header of a PNG image.</summary>
    private const int PngWidthOffset = 16;

    /// <summary>The offset of the height in the header of a PNG image.</summary>
    private const int PngHeightOffset = 20;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previousRasterizer;

    /// <summary>Installs deterministic text metrics, a rasterizer that draws nothing, and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _previousRasterizer = ImageServices.VisualRasterizer;
        ImageServices.VisualRasterizer = new NoRasterizer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics and the rasterizer of the process.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previous;
        ImageServices.VisualRasterizer = _previousRasterizer;
    }

    /// <summary>Dragging a rectangle with Alt held selects it, shows that Copy is possible, and Copy puts the text that it covers on the clipboard.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingARectangleWithAltCopiesItsText()
    {
        var viewer = Host();
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();

        Drag(viewer, true, new(RectLeft, RectTop), new(RectRight, RectBottom));

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsTrue();
        ApplicationCommands.Copy.Execute(null, viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo($"CD{LineBreak}");
    }

    /// <summary>A rectangle over several lines gives one line of text for each line that it covers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ARectangleOverLinesGivesALineOfTextForEachLine()
    {
        var viewer = Host();

        Drag(viewer, true, new(Left - OutsideLeft, RectTop), new(PageWidth, SecondParagraph + SecondLine));
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo($"AB CD{LineBreak}EA{LineBreak}BB DD{LineBreak}");
    }

    /// <summary>Copy puts an image of the rectangle on the clipboard as well.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CopyPutsAnImageOfTheRectangleOnTheClipboard()
    {
        var viewer = Host();

        Drag(viewer, true, new(RectLeft, RectTop), new(RectRight, RectBottom));
        ApplicationCommands.Copy.Execute(null, viewer);

        var png = (byte[])Clipboard.GetData(DataFormats.Bitmap)!;
        await Assert.That(Clipboard.ContainsImage()).IsTrue();
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(PngWidthOffset))).IsEqualTo((int)(RectRight - RectLeft));
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(PngHeightOffset))).IsEqualTo((int)(RectBottom - RectTop));
    }

    /// <summary>While the mode is on, a drag does not select text; a click without Alt turns the mode off and a drag selects text again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AClickWithoutAltTurnsTheModeOff()
    {
        var viewer = Host();
        Drag(viewer, true, new(RectLeft, RectTop), new(RectRight, RectBottom));
        ApplicationCommands.Copy.Execute(null, viewer);
        await Assert.That(Clipboard.GetText()).IsEqualTo($"CD{LineBreak}");

        Drag(viewer, false, new(Left + InsideFirstCharacter, RectTop), new(Left + CharacterWidth + CharacterWidth, RectBottom));
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("AB");
    }

    /// <summary>A drag without Alt selects text, not a rectangle.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADragWithoutAltSelectsText()
    {
        var viewer = Host();

        Drag(viewer, false, new(Left + InsideFirstCharacter, RectTop), new(Left + CharacterWidth + CharacterWidth, RectBottom));
        ApplicationCommands.Copy.Execute(null, viewer);

        await Assert.That(Clipboard.GetText()).IsEqualTo("AB");
    }

    /// <summary>Presses, moves and releases the left button on the page, with or without Alt.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="alt">Whether Alt is held.</param>
    /// <param name="from">The point where the button goes down, in the coordinates of the page.</param>
    /// <param name="to">The point where the button goes up, in the coordinates of the page.</param>
    private static void Drag(DocumentViewer viewer, bool alt, Point from, Point to)
    {
        var page = ((FixedDocument)viewer.Document!).Pages[0].GetPageRoot(false)!;
        var start = page.TranslatePoint(from, viewer);
        var end = page.TranslatePoint(to, viewer);
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftAlt, alt ? ModifierKeys.Alt : ModifierKeys.None) { RoutedEvent = UIElement.KeyDownEvent });
        viewer.DispatchPointerMoved(start);
        viewer.DispatchPointerPressed(start);
        viewer.DispatchPointerMoved(end);
        viewer.DispatchPointerReleased(end);
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftAlt) { RoutedEvent = UIElement.KeyUpEvent });
    }

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Hosts a viewer of the test page in an adorner decorator and lays it out.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host()
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(CreateGlyphs("AB CD", FirstLine));
        _ = page.Children.Add(CreateGlyphs("EA", SecondLine));
        _ = page.Children.Add(CreateGlyphs("BB DD", SecondParagraph));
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

    /// <summary>A rasterizer that leaves every pixel transparent.</summary>
    private sealed class NoRasterizer : IVisualRasterizer
    {
        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        {
        }
    }
}
#endif
