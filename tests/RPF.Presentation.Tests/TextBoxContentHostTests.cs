// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text box with a template shows its text inside the content host of the template.</summary>
[NotInParallel]
public sealed class TextBoxContentHostTests
{
    /// <summary>The name of the template part that hosts the text.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The font size, which is also the width of each character of the test measurer.</summary>
    private const double FontSize = 10;

    /// <summary>The thickness of the border of the template.</summary>
    private const double TemplateBorder = 2;

    /// <summary>The thickness around the text of a text box that draws itself: the one pixel border of the theme style.</summary>
    private const double SelfDrawnInset = 1;

    /// <summary>The border of the template on both sides of the text.</summary>
    private const double ChromeSpan = TemplateBorder * 2;

    /// <summary>The inset around the text of a text box that draws itself, on both sides.</summary>
    private const double SelfDrawnSpan = SelfDrawnInset * 2;

    /// <summary>The character index under the pointer once the host is scrolled.</summary>
    private const int ScrolledIndex = 2;

    /// <summary>The line height relative to the font size.</summary>
    private const double LineHeightRatio = 1.4;

    /// <summary>The room the view keeps after the last character for the caret.</summary>
    private const double CaretRoom = 1;

    /// <summary>The available width of a measure pass.</summary>
    private const double Available = 200;

    /// <summary>The available height of a measure pass.</summary>
    private const double AvailableHeight = 100;

    /// <summary>The width of the scroll viewer that hosts text wider than itself.</summary>
    private const double NarrowHost = 30;

    /// <summary>The offset the narrow host is scrolled to.</summary>
    private const double ScrollOffset = 25;

    /// <summary>The distance past a character boundary at which the pointer is placed.</summary>
    private const double PastBoundary = 1;

    /// <summary>The number of characters before the pointer in the pointer test.</summary>
    private const int CharactersBeforePointer = 3;

    /// <summary>The number of characters before the character index in the rectangle test.</summary>
    private const int CharactersBeforeRectangle = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A scroll viewer named PART_ContentHost receives the view of the text as its content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollViewerHostReceivesTheView()
    {
        var box = CreateBox("abc", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var host = box.Template!.FindName(ContentHostName, box) as ScrollViewer;
        var contentName = host?.Content?.GetType().Name;
        await Assert.That(host).IsNotNull();
        await Assert.That(contentName).IsEqualTo("TextBoxView");
    }

    /// <summary>A decorator named PART_ContentHost receives the view of the text as its child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecoratorHostReceivesTheView()
    {
        var box = CreateBox("abc", new Border());
        box.Measure(new(Available, AvailableHeight));
        var host = box.Template!.FindName(ContentHostName, box) as Border;
        var childName = host?.Child?.GetType().Name;
        var width = box.DesiredSize.Width;
        await Assert.That(childName).IsEqualTo("TextBoxView");
        await Assert.That(width).IsEqualTo(("abc".Length * FontSize) + CaretRoom + ChromeSpan);
    }

    /// <summary>The text box measures to the chrome of the template plus its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasuresToChromePlusText()
    {
        var box = CreateBox("abcd", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var size = box.DesiredSize;
        await Assert.That(size.Width).IsEqualTo(("abcd".Length * FontSize) + CaretRoom + ChromeSpan);
        await Assert.That(size.Height).IsEqualTo((FontSize * LineHeightRatio) + ChromeSpan);
    }

    /// <summary>Changing the text measures the text box again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SettingTextMeasuresAgain()
    {
        var box = CreateBox("ab", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        var before = box.DesiredSize.Width;
        box.Text = "abcdef";
        var invalid = !box.IsMeasureValid;
        box.UpdateLayout();
        var after = box.DesiredSize.Width;
        await Assert.That(invalid).IsTrue();
        await Assert.That(after - before).IsEqualTo("cdef".Length * FontSize);
    }

    /// <summary>Typing measures the text box again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypingMeasuresAgain()
    {
        var box = CreateBox("ab", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Select("ab".Length, 0);
        box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("xy") { RoutedEvent = UIElement.TextInputEvent });
        box.UpdateLayout();
        var text = box.Text;
        var width = box.DesiredSize.Width;
        await Assert.That(text).IsEqualTo("abxy");
        await Assert.That(width).IsEqualTo(("abxy".Length * FontSize) + CaretRoom + ChromeSpan);
    }

    /// <summary>The text box draws no background, border or text of its own, and the view draws the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplatedTextBoxDrawsOnlyTheViewText()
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

    /// <summary>A template without the part keeps the text box drawing and measuring itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateWithoutPartKeepsSelfDrawing()
    {
        var box = CreateBox("abc", null);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var texts = CountCommands(drawing, out var rectangles);
        var width = box.DesiredSize.Width;
        await Assert.That(texts).IsEqualTo(1);
        await Assert.That(rectangles).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(("abc".Length * FontSize) + SelfDrawnSpan);
    }

    /// <summary>Removing the template returns to drawing and measuring in the text box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovingTheTemplateRestoresSelfDrawing()
    {
        var box = CreateBox("abc", new ScrollViewer());
        box.Measure(new(Available, AvailableHeight));
        box.Template = null;
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var texts = CountCommands(drawing, out var rectangles);
        var width = box.DesiredSize.Width;
        await Assert.That(texts).IsEqualTo(1);
        await Assert.That(rectangles).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(("abc".Length * FontSize) + SelfDrawnSpan);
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
        var caret = box.CaretIndex;
        var index = box.GetCharacterIndexFromPoint(new(TemplateBorder + (CharactersBeforeRectangle * FontSize) + PastBoundary, TemplateBorder + PastBoundary), true);
        var rectangle = box.GetRectFromCharacterIndex(CharactersBeforeRectangle);
        await Assert.That(caret).IsEqualTo(CharactersBeforePointer);
        await Assert.That(index).IsEqualTo(CharactersBeforeRectangle);
        await Assert.That(rectangle.X).IsEqualTo(TemplateBorder + (CharactersBeforeRectangle * FontSize));
        await Assert.That(rectangle.Y).IsEqualTo(TemplateBorder);
    }

    /// <summary>Scrolling a text box whose host is a scroll viewer scrolls that scroll viewer, and pointer input follows the scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingDrivesTheHostingScrollViewer()
    {
        var host = new ScrollViewer { Width = NarrowHost, HorizontalAlignment = HorizontalAlignment.Left };
        var box = CreateBox("abcdefghij", host);
        box.Measure(new(Available, AvailableHeight));
        box.Arrange(new(0, 0, Available, AvailableHeight));
        box.ScrollToHorizontalOffset(ScrollOffset);
        box.UpdateLayout();
        var viewOrigin = ((UIElement)host.Content).TranslatePoint(default, box).X;
        var scrolled = host.HorizontalOffset;
        var reported = box.HorizontalOffset;
        var index = box.GetCharacterIndexFromPoint(new(TemplateBorder + PastBoundary, TemplateBorder + PastBoundary), true);
        box.ScrollToHome();
        box.UpdateLayout();
        var home = host.HorizontalOffset;
        await Assert.That(scrolled).IsEqualTo(ScrollOffset);
        await Assert.That(viewOrigin).IsEqualTo(TemplateBorder - ScrollOffset);
        await Assert.That(reported).IsEqualTo(ScrollOffset);
        await Assert.That(index).IsEqualTo(ScrolledIndex);
        await Assert.That(home).IsEqualTo(0);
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

    /// <summary>Creates a text box whose template is a border around a content host.</summary>
    /// <param name="text">The text.</param>
    /// <param name="host">The element named PART_ContentHost, or null to leave the part out.</param>
    /// <returns>The text box.</returns>
    private static TextBox CreateBox(string text, FrameworkElement? host) => new()
    {
        Text = text,
        FontSize = FontSize,
        Template = new(typeof(TextBox)) { Factory = _ => CreateTree(host) },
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

    /// <summary>Provides deterministic text extents.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
