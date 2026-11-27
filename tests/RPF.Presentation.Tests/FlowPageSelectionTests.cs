// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the one live selection of a flow document that the page views of FlowDocumentPageViewer, the page modes of FlowDocumentReader and a flow document
/// in a DocumentViewer share: it is drawn in the columns that it touches, the mouse and the keyboard change it, and it is copied.
/// </summary>
[NotInParallel]
public sealed class FlowPageSelectionTests
{
    /// <summary>A column width wider than the page, which gives the pages one column.</summary>
    private const double SingleColumnWidth = 5000;

    /// <summary>A column width that gives the page of the host several columns.</summary>
    private const double NarrowColumnWidth = 200;

    /// <summary>The number of paragraphs that make the flow document longer than a page.</summary>
    private const int ManyParagraphs = 150;

    /// <summary>The number of characters of the first word.</summary>
    private const int FirstWordLength = 5;

    /// <summary>The opacity of the test selection brush.</summary>
    private const double TestOpacity = 0.5;

    /// <summary>The horizontal gap between the left edge of a character and the point that selects before it.</summary>
    private const double LeftEdgeGap = 1;

    /// <summary>The index of the height in the rectangle that the text pattern gives.</summary>
    private const int RectangleHeight = 3;

    /// <summary>The share of the height of a column where a point is near its bottom.</summary>
    private const double NearBottom = 0.9;

    /// <summary>The factor that takes the middle of a length.</summary>
    private const double Half = 0.5;

    /// <summary>The first word and the space behind it.</summary>
    private const string FirstWordAndSpace = "alpha ";

    /// <summary>The colour of the test selection brush.</summary>
    private static readonly Color TestColor = Color.FromRgb(0x20, 0x40, 0xC0);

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

    /// <summary>The selection of a page viewer is one selection of the document, and the same object each time it is read.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheSelectionIsTheSelectionOfTheDocument()
    {
        var viewer = CreateViewer();

        await Assert.That(viewer.Selection).IsNotNull();
        await Assert.That(viewer.Selection).IsSameReferenceAs(viewer.Selection);
        await Assert.That(new FlowDocumentPageViewer().Selection).IsNull();
    }

    /// <summary>A selection that code makes is drawn behind each of its characters with the selection brush and the selection opacity.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionIsDrawnWithTheSelectionBrushAndOpacity()
    {
        var viewer = CreateViewer();
        viewer.SelectionBrush = new SolidColorBrush(TestColor);
        viewer.SelectionOpacity = TestOpacity;

        _ = Host.SelectText(viewer.Selection, 0, 0, FirstWordLength);
        Host.Layout(viewer);

        await Assert.That(Selected(viewer).Count).IsEqualTo(FirstWordLength);
    }

    /// <summary>The selection is not drawn in a viewer that has no focus, unless the inactive selection is highlighted.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnInactiveSelectionIsDrawnOnlyWhenTheInactiveHighlightIsEnabled()
    {
        var viewer = CreateViewer();
        viewer.SelectionBrush = new SolidColorBrush(TestColor);
        viewer.SelectionOpacity = TestOpacity;
        _ = Host.SelectText(viewer.Selection, 0, 0, FirstWordLength);
        viewer.IsInactiveSelectionHighlightEnabled = false;
        Host.Layout(viewer);
        await Assert.That(Selected(viewer).Count).IsEqualTo(0);

        viewer.IsInactiveSelectionHighlightEnabled = true;
        Host.Layout(viewer);
        await Assert.That(Selected(viewer).Count).IsEqualTo(FirstWordLength);
    }

    /// <summary>Dragging with the mouse selects the text between the press and the pointer, across paragraphs, and copy puts it on the clipboard.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingSelectsAcrossParagraphsAndCopies()
    {
        var viewer = CreateViewer();

        Drag(viewer, WordStart(viewer, Host.Alpha), WordStart(viewer, "epsilon"));

        await Assert.That(viewer.Selection.Text).IsEqualTo($"{Host.FirstText}\r\n{Host.Delta} ");
        await Assert.That(Copy(viewer)).IsNotEmpty();
        await Assert.That(viewer.IsMouseCaptured).IsFalse();
    }

    /// <summary>A double click selects a word and a triple click a paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DoubleClickSelectsAWordAndTripleClickAParagraph()
    {
        var viewer = CreateViewer();
        var point = WordStart(viewer, Host.Beta);

        Click(viewer, point);
        Click(viewer, point);
        await Assert.That(Copy(viewer)).IsEqualTo("beta ");

        Click(viewer, point);
        await Assert.That(Copy(viewer)).IsEqualTo(Host.FirstText);
    }

    /// <summary>Shift+click extends the selection from the click before.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftClickExtendsTheSelection()
    {
        var viewer = CreateViewer();
        var first = WordStart(viewer, Host.Alpha);
        var second = WordStart(viewer, Host.Beta);
        Click(viewer, first);

        viewer.RaiseEvent(new KeyEventArgs(Key.LeftShift, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        Click(viewer, second);
        viewer.RaiseEvent(new KeyEventArgs(Key.LeftShift) { RoutedEvent = UIElement.KeyUpEvent });

        await Assert.That(Copy(viewer)).IsEqualTo(FirstWordAndSpace);
    }

    /// <summary>Shift+Right and Shift+Left extend and shrink the selection by a character, and Ctrl+Shift+Right by a word.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftArrowsExtendTheSelectionByCharacterAndWord()
    {
        var viewer = CreateViewer();

        Press(viewer, Key.Right, ModifierKeys.Shift);
        Press(viewer, Key.Right, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("al");

        Press(viewer, Key.Left, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo("a");

        Press(viewer, Key.Right, ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo(FirstWordAndSpace);
    }

    /// <summary>Shift+Down extends the selection to the same column of the next line, which is in the next paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShiftDownExtendsToTheNextLine()
    {
        var viewer = CreateViewer();
        Press(viewer, Key.Right, ModifierKeys.Shift);

        Press(viewer, Key.Down, ModifierKeys.Shift);

        await Assert.That(viewer.Selection.Text).IsEqualTo($"{Host.FirstText}\r\nd");
    }

    /// <summary>Ctrl+A selects all the text of the document, including what is not on the shown page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllSelectsTheWholeDocument()
    {
        var viewer = CreateViewer();

        ApplicationCommands.SelectAll.Execute(null, viewer);

        await Assert.That(viewer.Selection.Text).StartsWith(Host.FirstText);
        await Assert.That(viewer.Selection.Text).Contains(Host.SecondText);
    }

    /// <summary>Copy is not available without a selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CopyNeedsASelection()
    {
        var viewer = CreateViewer();
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();

        _ = Host.SelectText(viewer.Selection, 0, 0, FirstWordLength);

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsTrue();
    }

    /// <summary>A change of the selection draws only the columns of the page that hold the old or the new selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyTheColumnsThatTheSelectionTouchesAreDrawnAgain()
    {
        var viewer = CreateViewer(NarrowColumnWidth, ManyParagraphs);
        var columns = Columns(viewer);
        await Assert.That(columns.Count).IsGreaterThan(1);
        var second = columns[1];

        _ = Host.SelectText(viewer.Selection, 0, 0, FirstWordLength);

        await Assert.That(columns[0].IsArrangeValid).IsFalse();
        await Assert.That(second.IsArrangeValid).IsTrue();
    }

    /// <summary>A drag from one column to the next selects across both.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DraggingSelectsAcrossColumns()
    {
        var viewer = CreateViewer(NarrowColumnWidth, ManyParagraphs);
        var columns = Columns(viewer);
        var start = WordStart(viewer, Host.Alpha);

        Drag(viewer, start, Inside(viewer, columns[0], NearBottom));
        var inFirstColumn = viewer.Selection.Text.Length;
        Drag(viewer, start, Inside(viewer, columns[1], Half));

        await Assert.That(inFirstColumn).IsGreaterThan(0);
        await Assert.That(viewer.Selection.Text.Length).IsGreaterThan(inFirstColumn);
    }

    /// <summary>A highlight annotation of the selection that the mouse made is drawn.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnAnnotationCanHighlightTheSelectionThatTheMouseMade()
    {
        var viewer = CreateViewer();
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        Drag(viewer, WordStart(viewer, Host.Alpha), WordStart(viewer, Host.Beta));

        var annotation = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(TestColor));

        await Assert.That(annotation).IsNotNull();
        await Assert.That(Host.Segments(annotation)[0]).IsEqualTo(Host.Segment(0, FirstWordAndSpace.Length));
    }

    /// <summary>The reader keeps the selection when it changes from the scroll mode to a page mode and back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheReaderKeepsTheSelectionWhenTheViewingModeChanges()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = SingleColumnWidth;
        var reader = Host.Host(new FlowDocumentReader { Document = document, ViewingMode = FlowDocumentReaderViewingMode.Scroll });
        _ = Host.SelectText(reader.Selection!, 0, 0, FirstWordLength);

        reader.ViewingMode = FlowDocumentReaderViewingMode.Page;
        Host.Layout(reader);
        await Assert.That(reader.Selection!.Text).IsEqualTo(Host.Alpha);

        _ = Host.SelectText(reader.Selection, 1, 0, FirstWordLength);
        reader.ViewingMode = FlowDocumentReaderViewingMode.Scroll;
        Host.Layout(reader);
        await Assert.That(reader.Selection!.Text).IsEqualTo(Host.Delta);
    }

    /// <summary>A flow document in a document viewer is selected with the mouse and copied.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFlowDocumentInADocumentViewerCanBeSelectedAndCopied()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = SingleColumnWidth;
        var viewer = Host.Host(new DocumentViewer { Document = document });
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();

        Drag(viewer, WordStart(viewer, Host.Alpha), WordStart(viewer, Host.Beta));
        await Assert.That(Copy(viewer)).IsEqualTo(FirstWordAndSpace);

        Press(viewer, Key.Right, ModifierKeys.Shift);
        await Assert.That(Copy(viewer)).IsEqualTo($"{FirstWordAndSpace}b");
    }

    /// <summary>The text pattern of the viewer reports the selection that the mouse made, and selecting a range through it is drawn.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheTextPatternUsesTheSelectionOfTheMouse()
    {
        var viewer = CreateViewer();
        viewer.SelectionBrush = new SolidColorBrush(TestColor);
        viewer.SelectionOpacity = TestOpacity;
        var text = UiaTextTestSupport.TextOf(viewer);
        Drag(viewer, WordStart(viewer, Host.Alpha), WordStart(viewer, Host.Beta));
        await Assert.That(UiaTextTestSupport.SelectedText(text)).IsEqualTo(FirstWordAndSpace);

        text.DocumentRange.FindText(Host.Gamma, false, false).Select();
        Host.Layout(viewer);

        await Assert.That(viewer.Selection.Text).IsEqualTo(Host.Gamma);
        await Assert.That(Selected(viewer).Count).IsEqualTo(Host.Gamma.Length);
    }

    /// <summary>A viewer that has the keyboard focus draws its selection without the inactive highlight, and IsSelectionActive follows the focus.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFocusedViewerDrawsItsSelection()
    {
        var viewer = CreateViewer();
        viewer.IsInactiveSelectionHighlightEnabled = false;
        viewer.SelectionBrush = new SolidColorBrush(TestColor);
        viewer.SelectionOpacity = TestOpacity;
        _ = Host.SelectText(viewer.Selection, 0, 0, FirstWordLength);
        Host.Layout(viewer);
        await Assert.That(viewer.IsSelectionActive).IsFalse();
        await Assert.That(Selected(viewer).Count).IsEqualTo(0);

        _ = viewer.Focus();
        Host.Layout(viewer);

        await Assert.That(viewer.IsSelectionActive).IsTrue();
        await Assert.That(Selected(viewer).Count).IsEqualTo(FirstWordLength);
    }

    /// <summary>Another document has its own selection, and the viewer shows none without a flow document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EachDocumentHasItsOwnSelection()
    {
        var viewer = CreateViewer();
        var first = viewer.Selection;
        _ = Host.SelectText(first, 0, 0, FirstWordLength);

        viewer.Document = Host.CreateDocument();

        await Assert.That(viewer.Selection).IsNotSameReferenceAs(first);
        await Assert.That(viewer.Selection.IsEmpty).IsTrue();
        viewer.Document = null;
        await Assert.That(viewer.Selection).IsNull();
    }

    /// <summary>Select All of a document viewer selects the text of a flow document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectAllInADocumentViewerSelectsAFlowDocument()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = SingleColumnWidth;
        var viewer = Host.Host(new DocumentViewer { Document = document });

        ApplicationCommands.SelectAll.Execute(null, viewer);

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsTrue();
        await Assert.That(Copy(viewer)).Contains(Host.SecondText);
    }

    /// <summary>Creates a hosted page viewer of the test document, which highlights an inactive selection.</summary>
    /// <param name="columnWidth">The column width of the document.</param>
    /// <param name="extraParagraphs">The number of paragraphs added to the two of the test document.</param>
    /// <returns>The viewer.</returns>
    private static FlowDocumentPageViewer CreateViewer(double columnWidth = SingleColumnWidth, int extraParagraphs = 0)
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = columnWidth;
        for (var i = 0; i < extraParagraphs; i++)
        {
            document.Blocks.Add(new Paragraph(new Run(Host.FirstText)) { Margin = new(0) });
        }

        return Host.Host(new FlowDocumentPageViewer { Document = document, IsInactiveSelectionHighlightEnabled = true });
    }

    /// <summary>Gets the point just inside the left edge of the first occurrence of a word, in the coordinates of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="word">The word.</param>
    /// <returns>The point.</returns>
    private static Point WordStart(FrameworkElement viewer, string word)
    {
        var rectangles = UiaTextTestSupport.TextOf(viewer).DocumentRange.FindText(word, false, false).GetBoundingRectangles();
        return new(rectangles[0] + LeftEdgeGap, rectangles[1] + (rectangles[RectangleHeight] * Half));
    }

    /// <summary>Gets the text boxes that show the columns of the shown page.</summary>
    /// <param name="element">The viewer.</param>
    /// <returns>The text boxes, in the order of the columns.</returns>
    private static List<RichTextBox> Columns(DependencyObject element)
    {
        List<RichTextBox> boxes = [];
        CollectBoxes(element, boxes);
        return boxes;
    }

    /// <summary>Adds the text boxes below an element, without looking inside a text box.</summary>
    /// <param name="element">The element.</param>
    /// <param name="boxes">The list that receives the text boxes.</param>
    private static void CollectBoxes(DependencyObject element, List<RichTextBox> boxes)
    {
        if (element is RichTextBox box)
        {
            boxes.Add(box);
            return;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
        {
            CollectBoxes(VisualTreeHelper.GetChild(element, index), boxes);
        }
    }

    /// <summary>Gets a point inside the column that a text box shows, in the coordinates of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="box">The text box of the column.</param>
    /// <param name="fraction">The share of the height of the column where the point is.</param>
    /// <returns>The point.</returns>
    private static Point Inside(FrameworkElement viewer, RichTextBox box, double fraction)
    {
        var column = (FrameworkElement)VisualTreeHelper.GetParent(box)!;
        return column.TranslatePoint(new(column.ActualWidth * Half, column.ActualHeight * fraction), viewer);
    }

    /// <summary>Gets the rectangles that the selection fill draws.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The rectangles.</returns>
    private static List<RectangleDrawCommand> Selected(FrameworkElement viewer)
    {
        List<RectangleDrawCommand> matches = [];
        foreach (var command in Host.Draw(viewer))
        {
            if (command is RectangleDrawCommand { Brush: SolidColorBrush brush } rectangle && brush.Color == TestColor && Math.Abs(brush.Opacity - TestOpacity) < double.Epsilon)
            {
                matches.Add(rectangle);
            }
        }

        return matches;
    }

    /// <summary>Copies the selected text.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The text on the clipboard.</returns>
    private static string Copy(FrameworkElement viewer)
    {
        ApplicationCommands.Copy.Execute(null, viewer);
        return Clipboard.GetText();
    }

    /// <summary>Presses a key with modifiers and releases it.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifiers that are held.</param>
    private static void Press(FrameworkElement viewer, Key key, ModifierKeys modifiers)
    {
        viewer.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });
        viewer.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyUpEvent });
    }

    /// <summary>Clicks with the left button at a point of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    private static void Click(FrameworkElement viewer, Point point)
    {
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
    }

    /// <summary>Drags from one point to another with the left button.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="from">The point where the button is pressed.</param>
    /// <param name="to">The point where it is released.</param>
    private static void Drag(FrameworkElement viewer, Point from, Point to)
    {
        viewer.DispatchPointerMoved(from);
        viewer.DispatchPointerPressed(from);
        viewer.DispatchPointerMoved(to);
        viewer.DispatchPointerReleased(to);
    }
}
#endif
