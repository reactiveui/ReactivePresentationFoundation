// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the selection commands of a viewer of a fixed document as the text editor of WPF runs them over the text view of the document: the column of the
/// first line move is kept through shorter lines, a line move past the last line goes to the end of that line and the next move up comes back, and the line
/// end is the end of the glyphs of the last run of the line. It also pins the highlights of a selection that ends in the space that the flow text adds at
/// the end of a line, and the search over the text of the pages. The page holds a paragraph of three lines, "ABCDEFGHIJKLMNOP", "AB" and "ABCDEFGHIJKLMNOP".
/// </summary>
[NotInParallel]
public sealed class FixedTextEditorTests
{
    /// <summary>The text of the long lines.</summary>
    private const string LongLine = "ABCDEFGHIJKLMNOP";

    /// <summary>The text of the short line.</summary>
    private const string ShortLine = "AB";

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

    /// <summary>The distance between the tops of two lines of the paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The distance between the tops of lines that are separate paragraphs.</summary>
    private const double ParagraphPitch = 60;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The column of the caret before the line moves.</summary>
    private const int Column = 10;

    /// <summary>The column of the caret before the moves past the last line.</summary>
    private const int ShortColumn = 3;

    /// <summary>The number of lines of the page.</summary>
    private const int Lines = 3;

    /// <summary>The index of the last line of the page.</summary>
    private const int LastLine = 2;

    /// <summary>The name of the highlights of a fixed document.</summary>
    private const string HighlightsName = "Highlights";

    /// <summary>The name of the search of the container.</summary>
    private const string FindName = "Find";

    /// <summary>The name of the start of a range.</summary>
    private const string StartName = "Start";

    /// <summary>The name of the end of a range.</summary>
    private const string EndName = "End";

    /// <summary>The value of the search flag that finds the last match.</summary>
    private const int FindInReverse = 2;

    /// <summary>The flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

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

    /// <summary>A second Shift+Down goes back to the column of the first one after the short line in between, as WPF's editor keeps its suggested X.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ALineMoveKeepsTheColumnThroughAShortLine()
    {
        var viewer = Host();
        Repeat(viewer, Key.Right, Column);

        Press(viewer, Key.Down, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine} {ShortLine}");

        Press(viewer, Key.Down, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine} {ShortLine} {LongLine[..Column]}");
    }

    /// <summary>A character move forgets the column, so the next line move takes the column of the new position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ACharacterMoveForgetsTheColumn()
    {
        var viewer = Host();
        Repeat(viewer, Key.Right, Column);
        Press(viewer, Key.Down, ModifierKeys.Shift);
        Press(viewer, Key.Left, ModifierKeys.Shift);

        Press(viewer, Key.Down, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine} {ShortLine} A");
    }

    /// <summary>Shift+Down on the last line goes to the end of that line, and the Shift+Up that follows comes back to where the caret was, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AMovePastTheLastLineComesBackWithTheNextMoveUp()
    {
        var viewer = Host();
        Repeat(viewer, Key.Right, ShortColumn);
        Press(viewer, Key.Down, ModifierKeys.Shift);
        Press(viewer, Key.Down, ModifierKeys.Shift);
        var lastLine = $"{LongLine} {ShortLine} {LongLine[..ShortColumn]}";
        await Assert.That(Copy(viewer)).IsEqualTo(lastLine);

        Press(viewer, Key.Down, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine} {ShortLine} {LongLine}");

        Press(viewer, Key.Up, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(lastLine);
    }

    /// <summary>Shift+End stops at the end of the glyphs of the line, before the space that the flow text adds to join the next line, as the line range of WPF's view ends.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftEndStopsBeforeTheSpaceThatJoinsTheNextLine()
    {
        var viewer = Host();
        Press(viewer, Key.Right, ModifierKeys.Shift);

        Press(viewer, Key.End, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(LongLine);

        Press(viewer, Key.Home, ModifierKeys.Shift);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();
    }

    /// <summary>
    /// Shift+End from the start of a paragraph of one line selects the paragraph break too, as <c>OnSelectToLineEnd</c> of WPF does, so the next Shift+Right
    /// takes the first character of the next paragraph.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftEndFromTheStartOfAParagraphSelectsItsBreak()
    {
        var viewer = Host(ParagraphPitch);

        Press(viewer, Key.End, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).StartsWith(LongLine);

        Press(viewer, Key.Right, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine}\n{ShortLine[..1]}");
    }

    /// <summary>A selection that ends in the space after a line highlights the glyphs of the line up to its last one, as one that ends before the space.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionThatEndsInTheJoiningSpaceHighlightsTheWholeLine()
    {
        var viewer = Host();
        Repeat(viewer, Key.Right, LongLine.Length);
        var before = Highlights(viewer);

        Press(viewer, Key.Right, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{LongLine} ");
        var after = Highlights(viewer);

        await Assert.That(before.Count).IsEqualTo(1);
        await Assert.That(after.Count).IsEqualTo(1);
        await Assert.That(after[0]).IsEqualTo(before[0]);
    }

    /// <summary>A selection over two lines highlights each line once, and clearing it removes the highlights of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionHighlightsEachLineItCoversAndClearingItRemovesThem()
    {
        var viewer = Host();
        Repeat(viewer, Key.Right, ShortColumn);
        Press(viewer, Key.Down, ModifierKeys.Shift);
        Press(viewer, Key.Down, ModifierKeys.Shift);

        var highlights = Highlights(viewer);
        await Assert.That(highlights.Count).IsEqualTo(Lines);
        await Assert.That(highlights[0].Top).IsLessThan(highlights[1].Top);
        await Assert.That(highlights[1].Top).IsLessThan(highlights[LastLine].Top);
        await Assert.That(highlights[1].Width).IsLessThan(highlights[0].Width);

        Repeat(viewer, Key.Up, LastLine);
        Repeat(viewer, Key.Left, ShortColumn);
        await Assert.That(Highlights(viewer).Count).IsEqualTo(0);
    }

    /// <summary>The search finds the first match after its start, the last one before its end in reverse, and nothing outside the part it searches.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheSearchFindsTheMatchesInsideThePartItSearches()
    {
        var viewer = Host();
        var container = ContainerOf(viewer);
        var all = Invoke(container, "GetAllRange")!;
        var start = Read(all, StartName)!;
        var end = Read(all, EndName)!;

        var first = Find(container, "AB", false, start, end)!;
        var last = Find(container, "AB", true, start, end)!;
        var between = Find(container, "NOP", false, Read(first, EndName)!, Read(last, StartName)!);
        var across = Find(container, "P AB A", false, start, end);

        await Assert.That(Text(container, first)).IsEqualTo("AB");
        await Assert.That(Compare(Read(first, StartName)!, start)).IsEqualTo(0);
        await Assert.That(Text(container, last)).IsEqualTo("AB");
        await Assert.That(Compare(Read(last, EndName)!, end)).IsLessThan(0);
        await Assert.That(Text(container, Find(container, "B", true, start, Read(last, StartName)!)!)).IsEqualTo("B");
        await Assert.That(between).IsNotNull();
        await Assert.That(Find(container, "ABC", false, Read(first, EndName)!, Read(last, StartName)!)).IsNull();
        await Assert.That(Find(container, "NOP", false, Read(last, EndName)!, end)).IsNotNull();
        await Assert.That(Find(container, "Q", false, start, end)).IsNull();
        await Assert.That(across is null ? null : Text(container, across)).IsEqualTo("P AB A");
    }

    /// <summary>Presses an arrow key with Shift a number of times.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="key">The key.</param>
    /// <param name="count">The number of presses.</param>
    private static void Repeat(DocumentViewer viewer, Key key, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Press(viewer, key, ModifierKeys.Shift);
        }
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

    /// <summary>Gets the highlighted rectangles of the page in the coordinates of the page.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The rectangles in the order of the highlights.</returns>
    private static List<Rect> Highlights(DocumentViewer viewer)
    {
        var document = (FixedDocument)viewer.Document!;
        var page = document.Pages[0].GetPageRoot(false)!;
        var highlights = (IDictionary)typeof(FixedDocument).GetProperty(HighlightsName, Internal)!.GetValue(document)!;
        List<Rect> rectangles = [];
        if (!highlights.Contains(page))
        {
            return rectangles;
        }

        foreach (var highlight in (IEnumerable)highlights[page]!)
        {
            var element = (UIElement)Read(highlight, "Element")!;
            var bounds = (Rect)Read(highlight, "Bounds")!;
            rectangles.Add(element.TransformToAncestor(page).TransformBounds(bounds));
        }

        return rectangles;
    }

    /// <summary>Gets the text container of the document of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object ContainerOf(DocumentViewer viewer) =>
        ((IServiceProvider)viewer.Document!).GetService(typeof(FixedPage).Assembly.GetType("System.Windows.Documents.FixedTextContainer", true)!)!;

    /// <summary>Finds a text in a part of the document.</summary>
    /// <param name="container">The container.</param>
    /// <param name="text">The text.</param>
    /// <param name="reverse">Whether to find the last match.</param>
    /// <param name="start">The start of the part.</param>
    /// <param name="end">The end of the part.</param>
    /// <returns>The range of the match, or null.</returns>
    private static object? Find(object container, string text, bool reverse, object start, object end)
    {
        var flagsType = typeof(FixedPage).Assembly.GetType("System.Windows.Documents.FindFlags", true)!;
        var pointer = typeof(FixedPage).Assembly.GetType("System.Windows.Documents.ITextPointer", true)!;
        var method = container.GetType().GetMethod(FindName, Internal, [typeof(string), flagsType, typeof(CultureInfo), pointer, pointer])!;
        return method.Invoke(container, [text, Enum.ToObject(flagsType, reverse ? FindInReverse : 0), CultureInfo.InvariantCulture, start, end]);
    }

    /// <summary>Gets the text of a range.</summary>
    /// <param name="container">The container.</param>
    /// <param name="range">The range.</param>
    /// <returns>The text.</returns>
    private static string Text(object container, object range)
    {
        foreach (var method in container.GetType().GetMethods(Internal))
        {
            if (method.Name == "GetText" && method.GetParameters() is [{ ParameterType.Name: "FixedTextRange" }])
            {
                return (string)method.Invoke(container, [range])!;
            }
        }

        throw new MissingMethodException("FixedTextContainer", "GetText");
    }

    /// <summary>Compares two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int Compare(object left, object right)
    {
        var pointer = typeof(FixedPage).Assembly.GetType("System.Windows.Documents.ITextPointer", true)!;
        return Math.Sign((int)pointer.GetMethod("CompareTo", [pointer])!.Invoke(left, [right])!);
    }

    /// <summary>Calls a method without arguments.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object target, string name) => target.GetType().GetMethod(name, Internal, Type.EmptyTypes)!.Invoke(target, null);

    /// <summary>Reads a property.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Read(object target, string name) => target.GetType().GetProperty(name, Internal)!.GetValue(target);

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
    private static DocumentViewer Host() => Host(LinePitch);

    /// <summary>Hosts a viewer of a page of the three test lines in an adorner decorator and lays it out.</summary>
    /// <param name="pitch">The distance between the tops of two lines; a large distance makes each line a paragraph.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(double pitch)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(CreateGlyphs(LongLine, FirstLine));
        _ = page.Children.Add(CreateGlyphs(ShortLine, FirstLine + pitch));
        _ = page.Children.Add(CreateGlyphs(LongLine, FirstLine + (LastLine * pitch)));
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
