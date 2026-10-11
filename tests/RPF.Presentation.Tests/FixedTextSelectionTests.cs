// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks selection of fixed text by the keyboard (Shift with the arrow, Home and End keys, Ctrl for words, paragraphs and the document),
/// by a double click (a word) and a triple click (a paragraph), and that the mouse is captured while a selection is dragged.
/// The page holds a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD".
/// </summary>
[NotInParallel]
public sealed class FixedTextSelectionTests
{
    /// <summary>The text of the first line.</summary>
    private const string FirstLineText = "AB CD";

    /// <summary>The text of the first line with the space that the flow text adds because the next line is not adjacent.</summary>
    private const string FirstLineWithSpace = "AB CD ";

    /// <summary>The text of the first paragraph, which wraps to a second line.</summary>
    private const string FirstParagraph = "AB CD EA";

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

    /// <summary>The vertical middle of a line of text.</summary>
    private const double MiddleOfLine = 5;

    /// <summary>The distance from the left edge to the first character of the word AB.</summary>
    private const double InsideFirstWord = 1;

    /// <summary>The distance from the left edge to the right half of the first character of the word CD.</summary>
    private const double InsideSecondWord = 19;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The distance beyond the viewer that a drag leaves it by.</summary>
    private const double Beyond = 2000;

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

    /// <summary>Shift+Right and Shift+Left extend and shrink the selection by a character from the start of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftArrowExtendsByCharacter()
    {
        var viewer = Host();

        Press(viewer, Key.Right, ModifierKeys.Shift);
        Press(viewer, Key.Right, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("AB");

        Press(viewer, Key.Left, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("A");
    }

    /// <summary>
    /// Shift+End extends to the end of the line and Shift+Home back to its start. As the line range of WPF's fixed text view ends at the last glyph of the line,
    /// the space that the flow text adds before the next line is not part of the line.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftEndAndHomeGoToTheEdgesOfTheLine()
    {
        var viewer = Host();
        Press(viewer, Key.Right, ModifierKeys.Shift);

        Press(viewer, Key.End, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstLineText);

        Press(viewer, Key.Home, ModifierKeys.Shift);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();
    }

    /// <summary>Shift+Down moves to the same column of the next line, and Shift+Up back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftDownAndUpMoveByLine()
    {
        var viewer = Host();
        Press(viewer, Key.Right, ModifierKeys.Shift);

        Press(viewer, Key.Down, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("AB CD E");

        Press(viewer, Key.Up, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("A");
    }

    /// <summary>Ctrl+Shift+Right moves to the start of the next word and Ctrl+Shift+Left to the start of the word before.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CtrlShiftArrowMovesByWord()
    {
        var viewer = Host();

        Press(viewer, Key.Right, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("AB ");

        Press(viewer, Key.Right, ModifierKeys.Control | ModifierKeys.Shift);
        Press(viewer, Key.Right, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstParagraph);

        Press(viewer, Key.Left, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstLineWithSpace);
    }

    /// <summary>Ctrl+Shift+Down moves to the start of the next paragraph, Ctrl+Shift+End to the end of the document, and Ctrl+Shift+Up to the paragraph start.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CtrlShiftUpDownMovesByParagraphAndEndGoesToTheEndOfTheDocument()
    {
        var viewer = Host();

        Press(viewer, Key.Down, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstParagraph);

        Press(viewer, Key.End, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{FirstParagraph}\nBB DD");

        Press(viewer, Key.Up, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstParagraph);

        Press(viewer, Key.Home, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();
    }

    /// <summary>A double click selects the word under the mouse with the white space after it, as WPF does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DoubleClickSelectsAWord()
    {
        var viewer = Host();
        var point = Point(viewer, Left + InsideFirstWord, FirstLine + MiddleOfLine);

        Click(viewer, point);
        Click(viewer, point);

        await Assert.That(Copy(viewer)).IsEqualTo("AB ");
    }

    /// <summary>A triple click selects the paragraph under the mouse.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TripleClickSelectsAParagraph()
    {
        var viewer = Host();
        var point = Point(viewer, Left + InsideSecondWord, FirstLine + MiddleOfLine);

        Click(viewer, point);
        Click(viewer, point);
        Click(viewer, point);

        await Assert.That(Copy(viewer)).IsEqualTo(FirstParagraph);
    }

    /// <summary>A single click selects nothing, and Shift+click extends the selection from the click before.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftClickExtendsTheSelection()
    {
        var viewer = Host();
        Click(viewer, Point(viewer, Left + InsideFirstWord, FirstLine + MiddleOfLine));
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();

        viewer.RaiseEvent(new KeyEventArgs(Key.LeftShift, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        Click(viewer, Point(viewer, Left + InsideSecondWord, FirstLine + MiddleOfLine));
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftShift) { RoutedEvent = UIElement.KeyUpEvent });

        await Assert.That(Copy(viewer)).IsEqualTo("AB C");
    }

    /// <summary>The mouse is captured while a selection is dragged, so that the drag goes on outside of the viewer, and released with the button.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheMouseIsCapturedWhileDraggingSoTheSelectionFollowsItOutsideTheViewer()
    {
        var viewer = Host();
        var start = Point(viewer, Left + InsideFirstWord, FirstLine + MiddleOfLine);

        viewer.DispatchPointerMoved(start);
        viewer.DispatchPointerPressed(start);
        await Assert.That(viewer.IsMouseCaptured).IsTrue();

        viewer.DispatchPointerMoved(new(ViewerWidth + Beyond, ViewerHeight + Beyond));
        viewer.DispatchPointerReleased(new(ViewerWidth + Beyond, ViewerHeight + Beyond));

        await Assert.That(viewer.IsMouseCaptured).IsFalse();
        await Assert.That(Copy(viewer)).IsEqualTo($"{FirstParagraph}\nBB DD");
    }

    /// <summary>Copies the selected text.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text on the clipboard.</returns>
    private static string Copy(DocumentViewer viewer)
    {
        ApplicationCommands.Copy.Execute(null, viewer);
        return Clipboard.GetText();
    }

    /// <summary>Presses a key with modifiers and releases it.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifiers that are held.</param>
    private static void Press(DocumentViewer viewer, Key key, ModifierKeys modifiers)
    {
        viewer.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });
        viewer.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyUpEvent });
    }

    /// <summary>Clicks with the left button at a point of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    private static void Click(DocumentViewer viewer, Point point)
    {
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
    }

    /// <summary>Gets a point of the page in the coordinates of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="x">The distance from the left edge of the page.</param>
    /// <param name="y">The distance from the top of the page.</param>
    /// <returns>The point.</returns>
    private static Point Point(DocumentViewer viewer, double x, double y) =>
        ((FixedDocument)viewer.Document!).Pages[0].GetPageRoot(false)!.TranslatePoint(new(x, y), viewer);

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
        _ = page.Children.Add(CreateGlyphs(FirstLineText, FirstLine));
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
}
#endif
