// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that the mouse, the caret and the points of an annotation of a fixed document go through the text views of the pages as WPF's
/// <c>TextEditorMouse</c>, <c>TextSelection</c> and <c>TextSelectionHelper</c> do, and not through the run, offset and page of a position.
/// </summary>
[NotInParallel]
public sealed class FixedTextHitTestTests
{
    /// <summary>The text of the first line.</summary>
    private const string LongLine = "ABCDEFGHIJKLMNOP";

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

    /// <summary>How far left of the end of a character a click lands, inside the trailing half of the character.</summary>
    private const double InsideTrailingHalf = 1;

    /// <summary>The share of the height of a rectangle that moves the point of the end of the container to the right, as WPF moves it.</summary>
    private const double Half = 0.5;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The name of the method of a text container that gives the text view of a page.</summary>
    private const string GetTextViewName = "GetTextView";

    /// <summary>The name of the method of a position that copies it.</summary>
    private const string CreatePointerName = "CreatePointer";

    /// <summary>The name of the method of a text view that gives the rectangle of a position.</summary>
    private const string RectangleName = "GetRectangleFromTextPosition";

    /// <summary>The binding flags of the internal members.</summary>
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

    /// <summary>A click on the trailing half of a character puts the caret after it, looking back at it, as the text view of the page answers the point.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AClickOnTheTrailingHalfOfACharacterPutsTheCaretAfterIt()
    {
        var viewer = Host(out var page);
        var container = ContainerOf(viewer);
        var view = Call(container, GetTextViewName, 0)!;
        var afterFirst = AfterFirstCharacter(container);
        var boundary = (Rect)ViewMethod(RectangleName).Invoke(view, [afterFirst])!;

        await Assert.That(boundary.X).IsGreaterThan(Left);
        Click(viewer, page, new(boundary.X - InsideTrailingHalf, boundary.Top + (boundary.Height * Half)), 1);
        var selection = Read(container, nameof(TextSelection))!;
        var moving = Read(selection, "MovingPosition")!;

        await Assert.That((int)PointerType().GetMethod("CompareTo", [PointerType()])!.Invoke(moving, [afterFirst])!).IsEqualTo(0);
        await Assert.That((LogicalDirection)PointerType().GetProperty(nameof(LogicalDirection))!.GetValue(moving)!).IsEqualTo(LogicalDirection.Backward);
        await Assert.That((bool)Read(selection, "IsEmpty")!).IsTrue();
    }

    /// <summary>
    /// The caret of a click is the empty selection at the clicked position: its rectangle is the line height at the position, with no width, and it does not
    /// show, because the editor of a viewer is read only and WPF shows no caret then.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheCaretOfAClickHasTheRectangleOfThePositionAndDoesNotShow()
    {
        var viewer = Host(out var page);
        var container = ContainerOf(viewer);
        var view = Call(container, GetTextViewName, 0)!;
        var afterFirst = AfterFirstCharacter(container);
        var boundary = (Rect)ViewMethod(RectangleName).Invoke(view, [afterFirst])!;

        Click(viewer, page, new(boundary.X + InsideTrailingHalf, boundary.Top + (boundary.Height * Half)), 1);
        var selection = Read(container, nameof(TextSelection))!;
        var caret = (Rect)selection.GetType().GetMethod("GetCaretRectangle", Internal)!.Invoke(selection, [view])!;

        await Assert.That((bool)Read(selection, "IsCaretVisible")!).IsFalse();
        await Assert.That(Read(selection, "CaretPosition")).IsNotNull();
        await Assert.That(caret.Width).IsEqualTo(0.0);
        await Assert.That(caret.Height).IsEqualTo(boundary.Height);
        await Assert.That(caret.X).IsEqualTo(boundary.X);
    }

    /// <summary>
    /// The points of an annotation are the left edge of the rectangle of each end, in the middle of its line, as the text view of its page gives it; the end of
    /// the document takes the last position of the page, moved right by half its height.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePointsOfAnAnnotationComeFromTheTextViewOfThePage()
    {
        var viewer = Host(out _);
        var container = ContainerOf(viewer);
        var view = Call(container, GetTextViewName, 0)!;
        var start = StartOf(container);
        var end = FrameworkType("System.Windows.Documents.ITextContainer").GetProperty("End")!.GetValue(container)!;
        var range = Activator.CreateInstance(FrameworkType("System.Windows.Documents.FixedTextRange"), Internal, null, [start, end], null)!;
        var anchor = Activator.CreateInstance(FrameworkType("MS.Internal.Annotations.FixedTextAnchor"), Internal, null, [container, range], null)!;
        var processor = Activator.CreateInstance(FrameworkType("MS.Internal.Annotations.Anchoring.FixedTextSelectionProcessor"), true)!;
        var pages = (IList)processor.GetType().GetMethod("GetSelectedNodes", Internal)!.Invoke(processor, [anchor])!;
        var segment = ((IList)Read(pages[0]!, "Segments")!)[0]!;
        var first = (Rect)ViewMethod(RectangleName).Invoke(view, [Pointer(CreatePointerName, start, LogicalDirection.Forward)!])!;
        var lastPosition = ViewMethod("GetTextPositionFromPoint").Invoke(view, [new Point(double.MaxValue, double.MaxValue), true])!;
        var last = (Rect)ViewMethod(RectangleName).Invoke(view, [lastPosition])!;

        await Assert.That(pages.Count).IsEqualTo(1);
        await Assert.That((Point)Read(segment, "Start")!).IsEqualTo(new(first.Left, first.Top + (first.Height * Half)));
        await Assert.That((Point)Read(segment, "End")!).IsEqualTo(new(last.Left + (last.Height * Half), last.Top + (last.Height * Half)));
    }

    /// <summary>Clicks a point of the page through the editor of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="page">The page that is shown.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <param name="clickCount">The number of clicks in a row.</param>
    private static void Click(DocumentViewer viewer, FixedPage page, Point point, int clickCount)
    {
        var editor = typeof(DocumentViewer).GetProperty("FixedTextEditor", Internal)!.GetValue(viewer)!;
        var inViewer = page.TransformToAncestor(viewer).Transform(point);
        _ = editor.GetType().GetMethod("OnMouseDown", Internal)!.Invoke(editor, [inViewer, clickCount]);
        _ = editor.GetType().GetMethod("OnMouseUp", Internal)!.Invoke(editor, null);
    }

    /// <summary>Gets the type of the positions of the text object model.</summary>
    /// <returns>The type.</returns>
    private static Type PointerType() => FrameworkType("System.Windows.Documents.ITextPointer");

    /// <summary>Gets a method of the text view interface.</summary>
    /// <param name="name">The name of the method.</param>
    /// <returns>The method.</returns>
    private static MethodInfo ViewMethod(string name) => FrameworkType("System.Windows.Documents.ITextView").GetMethod(name)!;

    /// <summary>Calls a method of the position interface that takes a direction.</summary>
    /// <param name="name">The name of the method.</param>
    /// <param name="pointer">The position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The result.</returns>
    private static object? Pointer(string name, object pointer, LogicalDirection direction) =>
        PointerType().GetMethod(name, [typeof(LogicalDirection)])!.Invoke(pointer, [direction]);

    /// <summary>Gets the position after the first character of a text container, past the element starts in front of the text.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The position, looking forward.</returns>
    private static object AfterFirstCharacter(object container)
    {
        var start = Pointer(CreatePointerName, StartOf(container), LogicalDirection.Forward)!;
        var firstInsertion = Pointer("GetInsertionPosition", start, LogicalDirection.Forward)!;
        return Pointer("GetNextInsertionPosition", firstInsertion, LogicalDirection.Forward)!;
    }

    /// <summary>Gets the start of a text container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The start position.</returns>
    private static object StartOf(object container) => FrameworkType("System.Windows.Documents.ITextContainer").GetProperty("Start")!.GetValue(container)!;

    /// <summary>Finds a type of the framework assembly.</summary>
    /// <param name="name">The full name.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(name, true)!;

    /// <summary>Gets the text container of the document of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object ContainerOf(DocumentViewer viewer) =>
        ((IServiceProvider)viewer.Document!).GetService(FrameworkType("System.Windows.Documents.FixedTextContainer"))!;

    /// <summary>Calls an internal method.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object target, string name, params object[] arguments) => target.GetType().GetMethod(name, Internal)!.Invoke(target, arguments);

    /// <summary>Reads an internal property.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Read(object target, string name) => target.GetType().GetProperty(name, Internal)!.GetValue(target);

    /// <summary>Hosts a viewer of a page of one line in an adorner decorator and lays it out.</summary>
    /// <param name="page">Receives the page.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(out FixedPage page)
    {
        page = new FixedPage { Width = PageWidth, Height = PageHeight };
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = LongLine, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, FirstLine);
        _ = page.Children.Add(glyphs);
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
