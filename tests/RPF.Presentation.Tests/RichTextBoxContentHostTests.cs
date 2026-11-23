// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a rich text box with a template shows its document inside the content host of the template.</summary>
[NotInParallel]
public sealed class RichTextBoxContentHostTests
{
    /// <summary>The name of the template part that hosts the document.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The font size, which is also the width of each character of the test measurer.</summary>
    private const double FontSize = 10;

    /// <summary>The line height relative to the font size.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>The thickness of the border of the template.</summary>
    private const double TemplateBorder = 2;

    /// <summary>The border of the template on both sides of the document.</summary>
    private const double ChromeSpan = TemplateBorder * 2;

    /// <summary>The available width of a measure pass.</summary>
    private const double Available = 200;

    /// <summary>The available height of a measure pass.</summary>
    private const double AvailableHeight = 100;

    /// <summary>The width of the scroll viewer that wraps the text.</summary>
    private const double NarrowHost = 50;

    /// <summary>The height of the scroll viewer that scrolls the text.</summary>
    private const double ShortHost = 30;

    /// <summary>The distance past a character boundary at which the pointer is placed.</summary>
    private const double PastBoundary = 1;

    /// <summary>The number of characters before the pointer in the pointer test.</summary>
    private const int CharactersBeforePointer = 3;

    /// <summary>The number of characters before the character index in the rectangle test.</summary>
    private const int CharactersBeforeRectangle = 2;

    /// <summary>The number of lines of the text that scrolls.</summary>
    private const int LineCount = 8;

    /// <summary>The offset the host is scrolled to.</summary>
    private const double ScrollOffset = 20;

    /// <summary>The wheel delta of one detent down.</summary>
    private const int WheelDetent = 120;

    /// <summary>The minimum width that the theme style gives a rich text box.</summary>
    private const double MinimumWidth = 10;

    /// <summary>The width of the embedded visual.</summary>
    private const double ChildWidth = 15;

    /// <summary>The height of the embedded visual.</summary>
    private const double ChildHeight = 12;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A scroll viewer named PART_ContentHost receives the view of the document as its content and scrolls it by itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollViewerHostReceivesTheView()
    {
        var box = CreateBox("abc", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var host = box.Template!.FindName(ContentHostName, box) as ScrollViewer;
        var contentName = host?.Content?.GetType().Name;
        await Assert.That(host).IsNotNull();
        await Assert.That(contentName).IsEqualTo("RichTextBoxView");
        await Assert.That(host!.CanContentScroll).IsTrue();
        await Assert.That(host.Content is IScrollInfo).IsTrue();
        await Assert.That(host.Focusable).IsFalse();
    }

    /// <summary>A decorator named PART_ContentHost receives the view of the document as its child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecoratorHostReceivesTheView()
    {
        var box = CreateBox("abc", new Border());
        box.Measure(new(Available, AvailableHeight));
        var host = box.Template!.FindName(ContentHostName, box) as Border;
        var childName = host?.Child?.GetType().Name;
        await Assert.That(childName).IsEqualTo("RichTextBoxView");
        await Assert.That(box.DesiredSize.Width).IsEqualTo(("abc".Length * FontSize) + ChromeSpan);
    }

    /// <summary>The rich text box measures to the chrome of the template plus its document.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasuresToChromePlusDocument()
    {
        var box = CreateBox("abcd", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var size = box.DesiredSize;
        await Assert.That(size.Width).IsEqualTo(("abcd".Length * FontSize) + ChromeSpan);
        await Assert.That(size.Height).IsEqualTo((FontSize * LineHeightRatio) + ChromeSpan);
    }

    /// <summary>Changing the document text measures the rich text box again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditingMeasuresAgain()
    {
        var box = CreateBox("ab", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var before = box.DesiredSize.Width;
        box.AppendText("cdef");
        var invalid = !box.IsMeasureValid;
        box.UpdateLayout();
        var after = box.DesiredSize.Width;
        await Assert.That(invalid).IsTrue();
        await Assert.That(after - before).IsEqualTo("cdef".Length * FontSize);
    }

    /// <summary>The document is laid out at the width of the host, so that long text wraps although the host does not hide a scroll bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DocumentWrapsAtTheWidthOfTheHost()
    {
        var host = new ScrollViewer { Width = NarrowHost, HorizontalAlignment = HorizontalAlignment.Left };
        var box = CreateBox("aaaa bbbb cccc dddd", host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.UpdateLayout();
        var view = (UIElement)host.Content;
        await Assert.That(host.ExtentWidth).IsLessThanOrEqualTo(NarrowHost);
        await Assert.That(host.ExtentHeight).IsGreaterThan(FontSize * LineHeightRatio);
        await Assert.That(host.ViewportWidth).IsEqualTo(NarrowHost);
        await Assert.That(view.RenderSize.Width).IsEqualTo(NarrowHost);
    }

    /// <summary>The rich text box draws no background, border or text of its own, and the view draws the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplatedRichTextBoxDrawsOnlyTheViewText()
    {
        var box = CreateBox("abc", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        using var boxDrawing = new DrawingRecorder();
        box.RenderDrawing(boxDrawing);
        var boxTexts = CountCommands(boxDrawing, out var boxRectangles);
        var view = (UIElement)((ScrollViewer)box.Template!.FindName(ContentHostName, box)!).Content;
        using var viewDrawing = new DrawingRecorder();
        view.RenderDrawing(viewDrawing);
        var viewTexts = CountCommands(viewDrawing, out _);
        await Assert.That(boxTexts).IsEqualTo(0);
        await Assert.That(boxRectangles).IsEqualTo(0);
        await Assert.That(viewTexts).IsEqualTo(1);
    }

    /// <summary>The selection is drawn by the view and not by the rich text box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionIsDrawnByTheView()
    {
        var box = CreateBox("abcdef", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.SelectAll();
        box.IsInactiveSelectionHighlightEnabled = true;
        using var boxDrawing = new DrawingRecorder();
        box.RenderDrawing(boxDrawing);
        _ = CountCommands(boxDrawing, out var boxRectangles);
        var view = (UIElement)((ScrollViewer)box.Template!.FindName(ContentHostName, box)!).Content;
        using var viewDrawing = new DrawingRecorder();
        view.RenderDrawing(viewDrawing);
        _ = CountCommands(viewDrawing, out var viewRectangles);
        await Assert.That(boxRectangles).IsEqualTo(0);
        await Assert.That(viewRectangles).IsGreaterThan(0);
    }

    /// <summary>A template without the part shows no document, as in WPF: the rich text box has no text of its own to draw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateWithoutPartShowsNoDocument()
    {
        var box = CreateBox("abc", null);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var texts = CountCommands(drawing, out var rectangles);
        await Assert.That(texts).IsEqualTo(0);
        await Assert.That(rectangles).IsEqualTo(0);
        await Assert.That(box.DesiredSize.Width).IsEqualTo(MinimumWidth);
    }

    /// <summary>Removing the template removes the view, so that the rich text box shows no document.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovingTheTemplateRemovesTheView()
    {
        var host = new ScrollViewer();
        var box = CreateBox("abc", host);
        box.Measure(new(Available, AvailableHeight));
        box.Template = null;
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var texts = CountCommands(drawing, out _);
        await Assert.That(texts).IsEqualTo(0);
        await Assert.That(box.DesiredSize.Width).IsEqualTo(MinimumWidth);
    }

    /// <summary>A press inside the host places the caret by the coordinates of the view, which sits inside the border of the template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerInsideTheHostPlacesTheCaret()
    {
        var box = CreateBox("abcdef", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        const double X = TemplateBorder + (CharactersBeforePointer * FontSize) + PastBoundary;
        box.DispatchPointerPressed(new(X, TemplateBorder + PastBoundary));
        var caret = new TextRange(box.Document.ContentStart, box.CaretPosition).Text.Length;
        var index = box.HitTestPosition(new(TemplateBorder + (CharactersBeforeRectangle * FontSize) + PastBoundary, TemplateBorder + PastBoundary));
        var rectangle = box.GetCharacterRect(CharactersBeforeRectangle);
        await Assert.That(caret).IsEqualTo(CharactersBeforePointer);
        await Assert.That(index).IsEqualTo(CharactersBeforeRectangle);
        await Assert.That(rectangle.X).IsEqualTo(TemplateBorder + (CharactersBeforeRectangle * FontSize));
        await Assert.That(rectangle.Y).IsEqualTo(TemplateBorder);
    }

    /// <summary>Dragging the pointer extends the selection by the coordinates of the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DraggingSelectsInTheCoordinatesOfTheView()
    {
        var box = CreateBox("abcdefgh", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        const double Row = TemplateBorder + PastBoundary;
        box.DispatchPointerPressed(new(TemplateBorder + (CharactersBeforeRectangle * FontSize) + PastBoundary, Row));
        box.DispatchPointerMoved(new(TemplateBorder + (CharactersBeforePointer * FontSize) + PastBoundary, Row));
        box.DispatchPointerReleased(new(TemplateBorder + (CharactersBeforePointer * FontSize) + PastBoundary, Row));
        await Assert.That(box.Selection.Text).IsEqualTo("c");
    }

    /// <summary>The mouse wheel scrolls the document through the scroll viewer of the host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelScrollsTheHost()
    {
        var host = new ScrollViewer { Height = ShortHost, VerticalAlignment = VerticalAlignment.Top };
        var box = CreateBox(Lines(), host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.DispatchMouseWheel(new(TemplateBorder + PastBoundary, TemplateBorder + PastBoundary), -WheelDetent);
        box.UpdateLayout();
        await Assert.That(box.VerticalOffset).IsGreaterThan(0);
        await Assert.That(host.VerticalOffset).IsEqualTo(box.VerticalOffset);
    }

    /// <summary>Moving the caret to the end of a long document scrolls the host so that the caret is visible in the host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaretAtTheEndScrollsTheHost()
    {
        var host = new ScrollViewer { Height = ShortHost, VerticalAlignment = VerticalAlignment.Top };
        var box = CreateBox(Lines(), host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.CaretPosition = box.Document.ContentEnd;
        box.UpdateLayout();
        var caret = box.GetCharacterRect(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.Length);
        await Assert.That(host.VerticalOffset).IsGreaterThan(0);
        await Assert.That(caret.Bottom).IsLessThanOrEqualTo(TemplateBorder + ShortHost);
        await Assert.That(caret.Y).IsGreaterThanOrEqualTo(TemplateBorder);
    }

    /// <summary>The document is a child of the scroll viewer of the host, which shows the extent and the viewport of the document.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostReportsTheExtentAndTheViewportOfTheDocument()
    {
        var host = new ScrollViewer { Height = ShortHost, VerticalAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
        var box = CreateBox(Lines(), host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.UpdateLayout();
        await Assert.That(host.ViewportHeight).IsEqualTo(ShortHost);
        await Assert.That(host.ExtentHeight).IsEqualTo(LineCount * FontSize * LineHeightRatio);
        await Assert.That(box.ExtentHeight).IsEqualTo(host.ExtentHeight);
        await Assert.That(box.ViewportHeight).IsEqualTo(host.ViewportHeight);
    }

    /// <summary>A final list's bottom padding increases the extent without moving the final caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FinalListPaddingContributesToExtent()
    {
        const double top = 4;
        const double bottom = 7;
        var run = new Run("list item");
        var list = new List(new ListItem(new Paragraph(run))) { MarkerStyle = TextMarkerStyle.None };
        var host = new ScrollViewer { Height = ShortHost, VerticalAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
        var box = CreateBox(new FlowDocument(list), host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.UpdateLayout();
        var extentBefore = host.ExtentHeight;
        var caretBefore = run.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        list.Padding = new(0, top, 0, bottom);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.UpdateLayout();
        var caretAfter = run.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        await Assert.That(host.ExtentHeight - extentBefore).IsEqualTo(top + bottom);
        await Assert.That(caretAfter.Y - caretBefore.Y).IsEqualTo(top);
    }

    /// <summary>Scrolling the rich text box scrolls the scroll viewer of the host, and pointer input follows the scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingDrivesTheHostingScrollViewer()
    {
        var host = new ScrollViewer { Height = ShortHost, VerticalAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
        var box = CreateBox(Lines(), host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.ScrollToVerticalOffset(ScrollOffset);
        box.UpdateLayout();
        var scrolled = host.VerticalOffset;
        var reported = box.VerticalOffset;
        var offset = box.HitTestPosition(new(TemplateBorder + PastBoundary, TemplateBorder + PastBoundary));
        const int FirstVisibleLine = (int)(ScrollOffset / (FontSize * LineHeightRatio));
        host.ScrollToVerticalOffset(0);
        box.UpdateLayout();
        var home = box.VerticalOffset;
        await Assert.That(scrolled).IsEqualTo(ScrollOffset);
        await Assert.That(reported).IsEqualTo(ScrollOffset);
        await Assert.That(offset).IsEqualTo(FirstVisibleLine * "line0\r\n".Length);
        await Assert.That(home).IsEqualTo(0);
    }

    /// <summary>The visibility of the scroll bars of the rich text box is the visibility of the scroll bars of the host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBarVisibilityIsPassedToTheHost()
    {
        var host = new ScrollViewer();
        var box = CreateBox("abc", host);
        box.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
        box.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        box.Measure(new(Available, AvailableHeight));
        await Assert.That(host.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Visible);
        await Assert.That(host.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Disabled);
        box.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        await Assert.That(host.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
    }

    /// <summary>An embedded visual is a child of the view, arranged at the place of its character in the coordinates of the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmbeddedVisualsBelongToTheView()
    {
        var child = new SizedChild(new(ChildWidth, ChildHeight));
        var document = new FlowDocument(new Paragraph(new Run("ab")));
        ((Paragraph)document.Blocks.FirstBlock).Inlines.Add(new InlineUIContainer(child));
        var host = new ScrollViewer();
        var box = CreateBox(document, host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        var view = (Visual)host.Content;
        await Assert.That(ReferenceEquals(child.VisualParent, view)).IsTrue();
        await Assert.That(child.Bounds.X).IsEqualTo("ab".Length * FontSize);
    }

    /// <summary>Removing the template detaches the embedded visuals, since the view that held them is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovingTheTemplateReleasesTheEmbeddedVisuals()
    {
        var child = new SizedChild(new(ChildWidth, ChildHeight));
        var box = CreateBox(new FlowDocument(new Paragraph(new InlineUIContainer(child))), new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Template = null;
        box.Measure(new(Available, AvailableHeight));
        await Assert.That(child.VisualParent).IsNull();
    }

    /// <summary>Counts the text commands and the rectangle commands of a recording.</summary>
    /// <param name="drawing">The recording.</param>
    /// <param name="rectangles">The number of rectangle commands.</param>
    /// <returns>The number of text commands.</returns>
    private static int CountCommands(DrawingRecorder drawing, out int rectangles)
    {
        var texts = 0;
        rectangles = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand)
            {
                texts++;
            }

            if (command is RectangleDrawCommand)
            {
                rectangles++;
            }
        }

        return texts;
    }

    /// <summary>Creates the text of several short lines.</summary>
    /// <returns>The text.</returns>
    private static string Lines()
    {
        var lines = new string[LineCount];
        for (var index = 0; index < LineCount; index++)
        {
            lines[index] = $"line{index}";
        }

        return string.Join("\r\n", lines);
    }

    /// <summary>Creates a rich text box whose template is a border around a content host.</summary>
    /// <param name="text">The text.</param>
    /// <param name="host">The element named PART_ContentHost, or null to leave the part out.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox CreateBox(string text, FrameworkElement? host)
    {
        var box = CreateBox(new FlowDocument(), host);
        box.Document.Blocks.Clear();
        foreach (var line in text.Split("\r\n"))
        {
            box.Document.Blocks.Add(new Paragraph(new Run(line)) { Margin = default });
        }

        return box;
    }

    /// <summary>Creates a rich text box whose template is a border around a content host.</summary>
    /// <param name="document">The document.</param>
    /// <param name="host">The element named PART_ContentHost, or null to leave the part out.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox CreateBox(FlowDocument document, FrameworkElement? host) => new(document)
    {
        FontSize = FontSize,
        Template = new(typeof(RichTextBox)) { Factory = _ => CreateTree(host) },
    };

    /// <summary>Creates the tree of a template.</summary>
    /// <param name="host">The element named PART_ContentHost, or null to leave the part out.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTree(FrameworkElement? host)
    {
        var root = new Border { BorderThickness = new(TemplateBorder) };
        var names = new NameScope();
        NameScope.SetNameScope(root, names);
        if (host is null)
        {
            return root;
        }

        host.Name = ContentHostName;
        names.RegisterName(ContentHostName, host);
        root.Child = host;
        return root;
    }

    /// <summary>Measures each character independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides a fixed size for an embedded visual.</summary>
    /// <param name="size">The visual's desired dimensions.</param>
    private sealed class SizedChild(Size size) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => size;
    }
}
