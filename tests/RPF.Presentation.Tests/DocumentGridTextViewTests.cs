// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the text of WPF's document grid in a document viewer: the text view of the pages in view answers positions, rectangles and lines across the
/// pages, the grid brings the selection and the caret into view, a zoom keeps the selection in the middle, and the grid holds the rubber band mode.
/// Each page holds a paragraph of two lines, "AB CD" and "DE AB", and a third line "BC DE" at its bottom edge.
/// </summary>
[NotInParallel]
public sealed class DocumentGridTextViewTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The space between two rows of pages.</summary>
    private const double Spacing = 10;

    /// <summary>The distance between the tops of two rows of pages.</summary>
    private const double RowStep = PageHeight + Spacing;

    /// <summary>The width of the host.</summary>
    private const double HostWidth = 1200;

    /// <summary>The height of the host, which shows the first two pages and the top of the third.</summary>
    private const double HostHeight = 600;

    /// <summary>The number of pages of the document.</summary>
    private const int Pages = 30;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line of a page.</summary>
    private const double FirstTop = 10;

    /// <summary>The top of the second line of a page.</summary>
    private const double SecondTop = 24;

    /// <summary>The top of the line at the bottom edge of a page.</summary>
    private const double BottomTop = 185;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 8;

    /// <summary>The index of the run of the second line of a page.</summary>
    private const int SecondRun = 1;

    /// <summary>The index of the run of the line at the bottom edge of a page.</summary>
    private const int BottomRun = 2;

    /// <summary>The offset of a position inside the first word of a run.</summary>
    private const int InsideFirstWord = 1;

    /// <summary>The third page, which is the last page in view.</summary>
    private const int ThirdPage = 2;

    /// <summary>A page far from the pages in view.</summary>
    private const int FarPage = 20;

    /// <summary>The zoom that doubles the size of the pages.</summary>
    private const double DoubleZoom = 200;

    /// <summary>The divisor that gives the middle of a length.</summary>
    private const double Half = 2;

    /// <summary>The tolerance of a coordinate.</summary>
    private const double Tolerance = 1.0;

    /// <summary>The most that a scroll that brings a caret into view as little as possible moves.</summary>
    private const double MinimalScroll = 60;

    /// <summary>The point inside a page where it has no text.</summary>
    private const double BlankY = 120;

    /// <summary>The binding flags of the members that the tests reach.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The namespace of the internal text types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the text views.</summary>
    private const string TextViewInterface = "ITextView";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the method of the text container that selects between two positions.</summary>
    private const string SelectMethod = "Select";

    /// <summary>The marker that shows where a position is in the text of its run.</summary>
    private const string Caret = "|";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The text view of the grid is valid and holds the positions of the pages in view only.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextViewHoldsThePositionsOfThePagesInView()
    {
        var viewer = CreateViewer(out _);
        var container = Container(viewer);
        var view = TextView(viewer);

        await Assert.That(view).IsNotNull();
        await Assert.That((bool)Prop(view!, TextViewInterface, "IsValid")!).IsTrue();
        await Assert.That(Contains(view!, Place(container, 0, 0, InsideFirstWord))).IsTrue();
        await Assert.That(Contains(view!, Place(container, ThirdPage, 0, InsideFirstWord))).IsTrue();
        await Assert.That(Contains(view!, Place(container, FarPage, 0, InsideFirstWord))).IsFalse();
        await Assert.That(ReferenceEquals(Prop(view!, TextViewInterface, "RenderScope"), Grid(viewer))).IsTrue();
    }

    /// <summary>The rectangle of a position is in the coordinates of the grid, on the page that holds it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheRectangleOfAPositionIsInTheCoordinatesOfTheGrid()
    {
        var viewer = CreateViewer(out _);
        var grid = Grid(viewer);
        var expected = FirstRun(viewer, 1).TranslatePoint(default, grid);

        var rect = RectangleOf(TextView(viewer)!, Place(Container(viewer), 1, 0, 0));

        await Assert.That(rect.Left).IsEqualTo(expected.X).Within(Tolerance);
        await Assert.That(rect.Top).IsGreaterThanOrEqualTo(expected.Y - Em);
        await Assert.That(rect.Bottom).IsLessThanOrEqualTo(expected.Y + Em + Em);
        await Assert.That(rect.Top).IsGreaterThan(RowStep - Tolerance);
    }

    /// <summary>A point over the text of a page gives the position of the text on that page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APointGivesThePositionOnThePageUnderIt()
    {
        var viewer = CreateViewer(out _);
        var point = FirstRun(viewer, 1).TranslatePoint(new(InsideFirstWord, Em / Half), Grid(viewer));

        var position = Call(TextView(viewer)!, TextViewInterface, "GetTextPositionFromPoint", point, false);

        await Assert.That(position).IsNotNull();
        await Assert.That(PageOf(Container(viewer), position!)).IsEqualTo(1);
    }

    /// <summary>The next line of the last line of a page in view is the first line of the next page in view, and the line before the first line goes back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextLineContinuesOnTheNextPageInView()
    {
        var viewer = CreateViewer(out _);
        var container = Container(viewer);
        var view = TextView(viewer)!;

        var (next, moved) = NextLine(view, Place(container, 0, BottomRun, InsideFirstWord), 1);
        var (back, movedBack) = NextLine(view, next, -1);

        await Assert.That(moved).IsEqualTo(1);
        await Assert.That(PageOf(container, next)).IsEqualTo(1);
        await Assert.That(Around(next)).StartsWith("A");
        await Assert.That(movedBack).IsEqualTo(-1);
        await Assert.That(PageOf(container, back)).IsEqualTo(0);
        await Assert.That(Around(back)).IsEqualTo($"B{Caret}C DE");
    }

    /// <summary>The page under a point of the grid is found also where the page has no content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePageUnderAPointIsFoundWhereThePageIsBlank()
    {
        var viewer = CreateViewer(out _);
        var grid = Grid(viewer);
        var root = ((FixedDocument)viewer.Document!).Pages[1].GetPageRoot(false)!;
        var point = root.TranslatePoint(new(PageWidth / Half, BlankY), grid);

        var page = grid.GetType().GetMethod("GetDocumentPageFromPoint", Members)!.Invoke(grid, [point]) as DocumentPage;

        await Assert.That(page).IsNotNull();
        await Assert.That(ContainsVisual(page!.Visual, root)).IsTrue();
    }

    /// <summary>Making the selection visible goes to its page when it is far away, and scrolls the selection into the viewport.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MakingTheSelectionVisibleGoesToItsPage()
    {
        var viewer = CreateViewer(out var host);
        var container = Container(viewer);
        _ = Invoke(container, SelectMethod, Place(container, FarPage, 0, 0), Place(container, FarPage, 0, InsideFirstWord));

        _ = Grid(viewer).GetType().GetMethod("MakeSelectionVisible", Members)!.Invoke(Grid(viewer), null);
        Layout(host);

        await Assert.That(ViewedPages(viewer)).Contains(FarPage);
        await Assert.That(viewer.VerticalOffset).IsLessThanOrEqualTo((FarPage * RowStep) + FirstTop);
        await Assert.That(viewer.VerticalOffset + viewer.ViewportHeight).IsGreaterThanOrEqualTo((FarPage * RowStep) + FirstTop + Em);
    }

    /// <summary>Selecting the next line with the keyboard scrolls a line just below the viewport into view as little as possible, as WPF's caret does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectingDownByLineScrollsTheCaretIntoViewAsLittleAsPossible()
    {
        var viewer = CreateViewer(out var host);
        var container = Container(viewer);
        var start = Place(container, ThirdPage, SecondRun, InsideFirstWord);
        _ = Invoke(container, SelectMethod, start, start);

        EditingCommands.SelectDownByLine.Execute(null, viewer);
        Layout(host);

        await Assert.That(PageOf(container, Prop(Prop(container, null, nameof(TextSelection))!, null, "MovingPosition")!)).IsEqualTo(ThirdPage);
        await Assert.That(viewer.VerticalOffset).IsGreaterThan(0.0);
        await Assert.That(viewer.VerticalOffset).IsLessThan(MinimalScroll);
    }

    /// <summary>A zoom keeps the selection in view in the middle of the viewport, as WPF's grid centres the selection after the layout of a zoom.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AZoomKeepsTheSelectionInTheMiddleOfTheViewport()
    {
        var viewer = CreateViewer(out var host);
        var container = Container(viewer);
        var start = Place(container, 1, SecondRun, 0);
        _ = Invoke(container, SelectMethod, start, Place(container, 1, SecondRun, InsideFirstWord));

        viewer.Zoom = DoubleZoom;
        Layout(host);

        var view = TextView(viewer)!;
        await Assert.That(Contains(view, start)).IsTrue();
        var rect = RectangleOf(view, start);
        await Assert.That(rect.Top + (rect.Height / Half)).IsEqualTo(viewer.ViewportHeight / Half).Within(Em * Half);
    }

    /// <summary>The paginator of a fixed document gives the page of a text position, as WPF's paginator does for the positions of its text container.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePaginatorGivesThePageOfATextPosition()
    {
        var viewer = CreateViewer(out _);
        var paginator = (DynamicDocumentPaginator)viewer.Document!.DocumentPaginator;

        var page = paginator.GetPageNumber((ContentPosition)Place(Container(viewer), FarPage, SecondRun, InsideFirstWord));

        await Assert.That(page).IsEqualTo(FarPage);
    }

    /// <summary>A click with Alt turns the rubber band mode of the grid on, and a click without Alt turns it off.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheRubberBandModeIsTheGrids()
    {
        var viewer = CreateViewer(out _);
        var grid = Grid(viewer);
        var point = FirstRun(viewer, 0).TranslatePoint(new(InsideFirstWord, Em / Half), viewer);

        Click(viewer, point, true);
        var on = (bool)Prop(grid, null, "IsRubberbandMode")!;
        Click(viewer, point, false);

        await Assert.That(on).IsTrue();
        await Assert.That((bool)Prop(grid, null, "IsRubberbandMode")!).IsFalse();
    }

    /// <summary>Clicks a point of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="point">The point, in the coordinates of the viewer.</param>
    /// <param name="alt">Whether Alt is held.</param>
    private static void Click(DocumentViewer viewer, Point point, bool alt)
    {
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftAlt, alt ? ModifierKeys.Alt : ModifierKeys.None) { RoutedEvent = UIElement.KeyDownEvent });
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftAlt) { RoutedEvent = UIElement.KeyUpEvent });
    }

    /// <summary>Tells whether a visual is or holds another one.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="target">The visual to find.</param>
    /// <returns>Whether it is found.</returns>
    private static bool ContainsVisual(Visual? visual, Visual target)
    {
        if (visual is null)
        {
            return false;
        }

        if (ReferenceEquals(visual, target))
        {
            return true;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            if (ContainsVisual(VisualTreeHelper.GetChild(visual, index) as Visual, target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the numbers of the pages that have views.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The page numbers.</returns>
    private static List<int> ViewedPages(DocumentViewer viewer)
    {
        List<int> pages = [];
        foreach (var view in viewer.PageViews)
        {
            pages.Add(view.PageNumber);
        }

        return pages;
    }

    /// <summary>Moves a position by lines with a text view.</summary>
    /// <param name="view">The text view.</param>
    /// <param name="position">The position.</param>
    /// <param name="count">The number of lines.</param>
    /// <returns>The new position and the number of lines moved.</returns>
    private static (object Position, int Moved) NextLine(object view, object position, int count)
    {
        object?[] arguments = [position, RectangleOf(view, position).X, count, 0.0, 0];
        var result = FrameworkType(TextViewInterface).GetMethod("GetPositionAtNextLine")!.Invoke(view, arguments)!;
        return (result, (int)arguments[4]!);
    }

    /// <summary>Gets the rectangle of a position from a text view.</summary>
    /// <param name="view">The text view.</param>
    /// <param name="position">The position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect RectangleOf(object view, object position) => (Rect)Call(view, TextViewInterface, "GetRectangleFromTextPosition", position)!;

    /// <summary>Tells whether a text view holds a position.</summary>
    /// <param name="view">The text view.</param>
    /// <param name="position">The position.</param>
    /// <returns>Whether it does.</returns>
    private static bool Contains(object view, object position) => (bool)Call(view, TextViewInterface, nameof(Contains), position)!;

    /// <summary>Gives the text of the run around a position with a marker where the position is.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text before the position in its run, the marker and the text after it.</returns>
    private static string Around(object position) =>
        (string)Call(position, PointerInterface, "GetTextInRun", LogicalDirection.Backward)! + Caret + (string)Call(position, PointerInterface, "GetTextInRun", LogicalDirection.Forward)!;

    /// <summary>Gets the page index of a position.</summary>
    /// <param name="container">The container.</param>
    /// <param name="position">The position.</param>
    /// <returns>The page index.</returns>
    private static int PageOf(object container, object position) => (int)Invoke(container, "GetPageNumber", position)!;

    /// <summary>Creates a position of a place.</summary>
    /// <param name="container">The container.</param>
    /// <param name="page">The page index.</param>
    /// <param name="run">The index of the run on the page.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The frozen position.</returns>
    private static object Place(object container, int page, int run, int offset) =>
        Invoke(container, "CreateFrozenPointer", Activator.CreateInstance(FrameworkType("FixedTextPosition"), page, run, offset)!)!;

    /// <summary>Reads a property of an internal object or interface.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="type">The name of the interface, or null for a property of the object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Prop(object instance, string? type, string name) =>
        (type is null ? instance.GetType() : FrameworkType(type)).GetProperty(name, Members)!.GetValue(instance);

    /// <summary>Calls a method of an internal interface.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object instance, string type, string name, params object[] arguments)
    {
        foreach (var candidate in FrameworkType(type).GetMethods(Members))
        {
            if (candidate.Name == name && Fits(candidate, arguments))
            {
                return candidate.Invoke(instance, arguments);
            }
        }

        throw new MissingMethodException(type, name);
    }

    /// <summary>Calls a method of an internal object, choosing the overload whose parameters take the arguments.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, params object[] arguments)
    {
        foreach (var candidate in instance.GetType().GetMethods(Members))
        {
            if (candidate.Name == name && Fits(candidate, arguments))
            {
                return candidate.Invoke(instance, arguments);
            }
        }

        throw new MissingMethodException(instance.GetType().Name, name);
    }

    /// <summary>Tells whether the parameters of a method take the arguments.</summary>
    /// <param name="method">The method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>True when the numbers match and each argument is of the type of its parameter.</returns>
    private static bool Fits(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        if (parameters.Length != arguments.Length)
        {
            return false;
        }

        for (var index = 0; index < parameters.Length; index++)
        {
            if (!parameters[index].ParameterType.IsInstanceOfType(arguments[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds an internal type of the text object model.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(DocumentsNamespace + name, true)!;

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) => ((IServiceProvider)viewer.Document!).GetService(FrameworkType("FixedTextContainer"))!;

    /// <summary>Gets the document grid of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The grid.</returns>
    private static FrameworkElement Grid(DocumentViewer viewer) => (FrameworkElement)typeof(DocumentViewer).GetField("_documentScrollInfo", Members)!.GetValue(viewer)!;

    /// <summary>Gets the text view of the grid of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text view, or null when the grid has none.</returns>
    private static object? TextView(DocumentViewer viewer) => Grid(viewer).GetType().GetProperty(nameof(TextView), Members)?.GetValue(Grid(viewer));

    /// <summary>Gets the first glyph run of a page.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The glyph run.</returns>
    private static Glyphs FirstRun(DocumentViewer viewer, int page) => (Glyphs)((FixedDocument)viewer.Document!).Pages[page].GetPageRoot(false)!.Children[0];

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(string text, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Creates a viewer of the document and lays it out.</summary>
    /// <param name="host">Receives the grid that hosts the viewer.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer CreateViewer(out Grid host)
    {
        var document = new FixedDocument();
        for (var index = 0; index < Pages; index++)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            _ = page.Children.Add(Label("AB CD", FirstTop));
            _ = page.Children.Add(Label("DE AB", SecondTop));
            _ = page.Children.Add(Label("BC DE", BottomTop));
            _ = document.Pages.Add(new PageContent { Child = page });
        }

        var viewer = new DocumentViewer { Document = document };
        host = new Grid { Width = HostWidth, Height = HostHeight };
        _ = host.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(host);
        return viewer;
    }

    /// <summary>Lays out the grid that hosts a viewer until the layout settles.</summary>
    /// <param name="host">The host.</param>
    private static void Layout(Grid host)
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            host.InvalidateMeasure();
            host.Measure(new(HostWidth, HostHeight));
            host.Arrange(new(0, 0, HostWidth, HostHeight));
            host.UpdateLayout();
        }
    }
}
#endif
