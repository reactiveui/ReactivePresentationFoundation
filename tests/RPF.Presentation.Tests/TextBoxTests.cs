// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies Unicode-safe editing and selection.</summary>
[NotInParallel]
public sealed class TextBoxTests
{
    /// <summary>The asymmetric left border used by the geometry fixture.</summary>
    private const double BorderLeft = 1;

    /// <summary>The asymmetric top border used by the geometry fixture.</summary>
    private const double BorderTop = 2;

    /// <summary>The asymmetric right border used by the geometry fixture.</summary>
    private const double BorderRight = 3;

    /// <summary>The asymmetric bottom border used by the geometry fixture.</summary>
    private const double BorderBottom = 4;

    /// <summary>The left padding used by the geometry fixture.</summary>
    private const double PaddingLeft = 5;

    /// <summary>The top padding used by the geometry fixture.</summary>
    private const double PaddingTop = 6;

    /// <summary>The right padding used by the geometry fixture.</summary>
    private const double PaddingRight = 7;

    /// <summary>The bottom padding used by the geometry fixture.</summary>
    private const double PaddingBottom = 8;

    /// <summary>The arranged width used by the geometry fixture.</summary>
    private const double RenderWidth = 100;

    /// <summary>The arranged height used by the geometry fixture.</summary>
    private const double RenderHeight = 50;

    /// <summary>Matches the product line-height ratio for pointer geometry.</summary>
    private const double LineHeightRatioForTest = 1.4;

    /// <summary>The width used to force editable content beyond its viewport.</summary>
    private const double ClippedRenderWidth = 50;

    /// <summary>Places a pointer just beyond a deterministic character or line boundary.</summary>
    private const double PointerBoundaryOffset = 1.1;

    /// <summary>The default left content inset from the one-pixel border and three-pixel padding.</summary>
    private const double DefaultContentLeft = 4;

    /// <summary>The default top content inset from the one-pixel border and three-pixel padding.</summary>
    private const double DefaultContentTop = 4;

    /// <summary>The default bottom content inset from the one-pixel border and three-pixel padding.</summary>
    private const double DefaultContentBottom = 4;

    /// <summary>The clip command precedes the selection opacity push and the selection rectangle.</summary>
    private const int OpacityAndSelectionOffset = 2;

    /// <summary>The expected number of lines produced by the wrapping fixture.</summary>
    private const int WrappedLineCount = 2;

    /// <summary>The selection start used across the soft line boundary.</summary>
    private const int WrappedSelectionStart = 2;

    /// <summary>The selection length used across the soft line boundary.</summary>
    private const int WrappedSelectionLength = 4;

    /// <summary>The background and four border rectangle commands emitted before content.</summary>
    private const int ChromeRectangleCount = 5;

    /// <summary>The expected number of wrapped selection rectangles.</summary>
    private const int WrappedSelectionRectangleCount = 2;

    /// <summary>The source offset shared by both visual positions at the fixture's soft wrap.</summary>
    private const int WrappedBoundaryOffset = 4;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement for geometry tests.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies selection setters and keyboard selection collapse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NavigationCollapsesSelectionAndHonorsDocumentBoundaries()
    {
        var box = new TextBox { Text = "abc\nxyz" };
        box.SelectionStart = 1;
        box.SelectionLength = "bc".Length;
        var selected = box.SelectedText;
        Press(box, System.Windows.Input.Key.Left);
        var left = box.CaretIndex;
        box.Select(1, "bc".Length);
        Press(box, System.Windows.Input.Key.Right);
        var right = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Home, System.Windows.Input.ModifierKeys.Control);
        var home = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Down);
        var down = box.CaretIndex;
        Press(box, System.Windows.Input.Key.End, System.Windows.Input.ModifierKeys.Control);
        var end = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Left);
        Press(box, System.Windows.Input.Key.Delete);
        var deleted = box.Text;
        await Assert.That(selected).IsEqualTo("bc");
        await Assert.That(left).IsEqualTo(1);
        await Assert.That(right).IsEqualTo("abc".Length);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(down).IsEqualTo("abc\n".Length);
        await Assert.That(end).IsEqualTo("abc\nxyz".Length);
        await Assert.That(deleted).IsEqualTo("abc\nxy");
    }

    /// <summary>Verifies unhandled keys and filtered input retain text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnacceptedInputRemainsUnhandled()
    {
        var box = new TextBox { Text = "a" };
        var escape = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(escape);
        Insert(box, "\r\n\t");
        var unchanged = box.Text;
        box.SetValue(TextBox.TextProperty, null);
        var empty = box.Text;
        await Assert.That(escape.Handled).IsFalse();
        await Assert.That(unchanged).IsEqualTo("a");
        await Assert.That(empty).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies text-change routing and handler removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextChangedBubblesAndRemovesTypedHandlers()
    {
        var parent = new Grid();
        var box = new TextBox();
        _ = parent.Children.Add(box);
        var ordinary = 0;
        TextChangedEventHandler handler = (_, _) => ordinary++;
        box.TextChanged += handler;
        var events = new List<RoutedEventArgs>();
        using var subscription = parent.ObserveEvent(TextBox.TextChangedEvent).Subscribe(new Observer<RoutedEventArgs>(events.Add));
        box.Text = "first";
        box.TextChanged -= handler;
        box.Text = "second";
        var source = events[0].Source;
        await Assert.That(ordinary).IsEqualTo(1);
        await Assert.That(events.Count).IsEqualTo("ab".Length);
        await Assert.That(source).IsEqualTo(box);
        await Assert.That(events[0]).IsTypeOf<TextChangedEventArgs>();
    }

    /// <summary>Verifies selection and deletion preserve a joined emoji.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectSnapsOffsetsToJoinedEmojiBoundaries()
    {
        const string family = "👨‍👩‍👧‍👦";
        var box = new TextBox { Text = $"a{family}b" };
        box.Select("ab".Length, 1);
        var selected = box.SelectedText;
        box.SelectedText = string.Empty;
        var remaining = box.Text;
        box.Text = "a😀b";
        box.CaretIndex = "ab".Length;
        var caret = box.CaretIndex;
        var selection = box.SelectionLength;
        await Assert.That(selected).IsEqualTo(family);
        await Assert.That(remaining).IsEqualTo("ab");
        await Assert.That(caret).IsEqualTo(1);
        await Assert.That(selection).IsEqualTo(0);
    }

    /// <summary>Verifies replacement and text notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedTextReplacementPublishesReactiveAndRoutedChanges()
    {
        var box = new TextBox { Text = "hello" };
        var count = 0;
        var changes = new List<ReactivePropertyChange<object?>>();
        box.TextChanged += (_, _) => count++;
        using var subscription = box.ObserveChanges(TextBox.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(changes.Add));
        box.Select(1, "ell".Length);
        box.SelectedText = "i";
        var text = box.Text;
        var caret = box.CaretIndex;
        await Assert.That(text).IsEqualTo("hio");
        await Assert.That(caret).IsEqualTo("ab".Length);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(changes.Count).IsEqualTo(1);
    }

    /// <summary>Verifies navigation and deletion preserve text elements.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyDownDeletesWholeEmojiAndCombiningTextElements()
    {
        var box = new TextBox { Text = "a😀e\u0301z" };
        box.CaretIndex = "a😀é".Length;
        Press(box, System.Windows.Input.Key.Back);
        var first = box.Text;
        Press(box, System.Windows.Input.Key.Back);
        var second = box.Text;
        await Assert.That(first).IsEqualTo("a😀z");
        await Assert.That(second).IsEqualTo("az");
    }

    /// <summary>Verifies shifted navigation selects whole graphemes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyDownShiftSelectsAndControlASelectsAll()
    {
        var box = new TextBox { Text = "a😀b" };
        box.CaretIndex = 1;
        Press(box, System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.Shift);
        var selected = box.SelectedText;
        Press(box, System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.Control);
        var all = box.SelectedText;
        await Assert.That(selected).IsEqualTo("😀");
        await Assert.That(all).IsEqualTo("a😀b");
    }

    /// <summary>Verifies maximum length never truncates an emoji.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInputMaxLengthRejectsPartialTextElements()
    {
        var box = new TextBox { MaxLength = "😀".Length };
        Insert(box, "a😀");
        var first = box.Text;
        box.SelectAll();
        Insert(box, "😀");
        var second = box.Text;
        await Assert.That(first).IsEqualTo("a");
        await Assert.That(second).IsEqualTo("😀");
    }

    /// <summary>Verifies read-only controls still permit selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadOnlyRejectsInputButAllowsProgrammaticEdits()
    {
        var box = new TextBox { Text = "abc", IsReadOnly = true };
        box.SelectAll();
        Insert(box, "x");
        Press(box, System.Windows.Input.Key.Delete);
        var unchanged = box.Text;
        box.SelectedText = "new";
        var edited = box.Text;
        box.AppendText("!");
        var appended = box.Text;
        box.Clear();
        var cleared = box.Text;
        await Assert.That(unchanged).IsEqualTo("abc");
        await Assert.That(edited).IsEqualTo("new");
        await Assert.That(appended).IsEqualTo("new!");
        await Assert.That(cleared).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies return and tab input is opt-in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInputFiltersReturnAndTabsUnlessAccepted()
    {
        var box = new TextBox();
        Insert(box, "a\r\n\tb");
        var single = box.Text;
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        Press(box, System.Windows.Input.Key.Return);
        Press(box, System.Windows.Input.Key.Tab);
        Insert(box, "c");
        var multi = box.Text;
        Press(box, System.Windows.Input.Key.Home);
        var home = box.CaretIndex;
        Press(box, System.Windows.Input.Key.Up);
        var up = box.CaretIndex;
        await Assert.That(single).IsEqualTo("ab");
        await Assert.That(multi).IsEqualTo("ab\r\n\tc");
        await Assert.That(home).IsEqualTo("ab\r\n".Length);
        await Assert.That(up).IsEqualTo(0);
    }

    /// <summary>Border and padding values control editable text geometry and asymmetric chrome.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BorderAndPaddingDriveTextGeometry()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var box = new TextBox
        {
            Text = "x",
            BorderBrush = brush,
            BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom),
            Padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom),
        };
        box.Measure(new(RenderWidth, RenderHeight));
        box.Arrange(new(0, 0, RenderWidth, RenderHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);

        var top = (RectangleDrawCommand)drawing.Commands[1];
        var bottom = (RectangleDrawCommand)drawing.Commands[2];
        var left = (RectangleDrawCommand)drawing.Commands[3];
        var right = (RectangleDrawCommand)drawing.Commands[4];
        var clip = (ClipDrawCommand)drawing.Commands[5];
        var text = (TextDrawCommand)drawing.Commands[6];
        await Assert.That(top.Brush).IsSameReferenceAs(brush);
        await Assert.That(top.Rect).IsEqualTo(new(0, 0, RenderWidth, BorderTop));
        await Assert.That(bottom.Rect).IsEqualTo(new(0, RenderHeight - BorderBottom, RenderWidth, BorderBottom));
        await Assert.That(left.Rect).IsEqualTo(new(0, BorderTop, BorderLeft, RenderHeight - BorderTop - BorderBottom));
        await Assert.That(right.Rect).IsEqualTo(new(RenderWidth - BorderRight, BorderTop, BorderRight, RenderHeight - BorderTop - BorderBottom));
        await Assert.That(clip.Rect).IsEqualTo(new(
            BorderLeft + PaddingLeft,
            BorderTop + PaddingTop,
            RenderWidth - BorderLeft - PaddingLeft - BorderRight - PaddingRight,
            RenderHeight - BorderTop - PaddingTop - BorderBottom - PaddingBottom));
        await Assert.That(text.Origin).IsEqualTo(new(BorderLeft + PaddingLeft, BorderTop + PaddingTop));
        await Assert.That(drawing.Commands[^1]).IsTypeOf<PopDrawCommand>();
    }

    /// <summary>Long editable content is clipped to the padded viewport instead of painting over chrome or padding.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongContentIsClippedInsideBorder()
    {
        var box = new TextBox
        {
            Text = "x",
            BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom),
            Padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom),
        };
        box.Measure(new(ClippedRenderWidth, RenderHeight));
        box.Arrange(new(0, 0, ClippedRenderWidth, RenderHeight));
        box.Text = "long editable content";
        box.SelectAll();
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);

        var clipIndex = FindCommandIndex<ClipDrawCommand>(drawing.Commands);
        var popIndex = FindCommandIndex<PopDrawCommand>(drawing.Commands);
        var selectionIndex = clipIndex + OpacityAndSelectionOffset;
        var clip = (ClipDrawCommand)drawing.Commands[clipIndex];
        var selection = (RectangleDrawCommand)drawing.Commands[selectionIndex];
        await Assert.That(clip.Rect).IsEqualTo(new(
            BorderLeft + PaddingLeft,
            BorderTop + PaddingTop,
            ClippedRenderWidth - BorderLeft - PaddingLeft - BorderRight - PaddingRight,
            RenderHeight - BorderTop - PaddingTop - BorderBottom - PaddingBottom));
        await Assert.That(selection.Rect.Width).IsGreaterThan(clip.Rect.Width);
        await Assert.That(selectionIndex).IsGreaterThan(clipIndex);
        await Assert.That(popIndex).IsGreaterThan(selectionIndex);
    }

    /// <summary>Pointer caret hit testing subtracts asymmetric border and padding insets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerHitTestingUsesBorderAndPaddingInsets()
    {
        const double FontSize = 10;
        var box = new TextBox
        {
            Text = "abc\ndef",
            FontSize = FontSize,
            BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom),
            Padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom),
        };
        box.DispatchPointerPressed(new(
            BorderLeft + PaddingLeft + (FontSize * PointerBoundaryOffset),
            BorderTop + PaddingTop + (FontSize * LineHeightRatioForTest * PointerBoundaryOffset)));
        await Assert.That(box.CaretIndex).IsEqualTo("abc\n".Length + 1);
    }

    /// <summary>TextBox owns the canonical WPF wrapping property with validated measure metadata.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextWrappingUsesSharedIdentityAndRejectsUndefinedValues()
    {
        var box = new TextBox();
        var property = TextBox.TextWrappingProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(TextBox));
        await Assert.That(property).IsSameReferenceAs(TextBlock.TextWrappingProperty);
        await Assert.That(metadata.DefaultValue).IsEqualTo(TextWrapping.NoWrap);
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(box.TextWrapping).IsEqualTo(TextWrapping.NoWrap);
        await Assert.That(() => box.TextWrapping = (TextWrapping)int.MaxValue).Throws<ArgumentException>();
    }

    /// <summary>Wrapped editable lines drive measure, drawing and pointer-to-source offset mapping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextWrappingPreservesVisualLineSourceOffsets()
    {
        const double FontSize = 10;
        const double Width = 48;
        var box = new TextBox
        {
            Text = "abc def",
            FontSize = FontSize,
            TextWrapping = TextWrapping.Wrap,
        };
        box.Measure(new(Width, RenderHeight));
        var wrappedHeight = box.DesiredSize.Height;
        box.Arrange(new(0, 0, Width, RenderHeight));
        box.Select(WrappedSelectionStart, WrappedSelectionLength);
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var drawnLines = new List<TextDrawCommand>();
        var rectangleCount = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is TextDrawCommand text)
            {
                drawnLines.Add(text);
            }

            if (command is RectangleDrawCommand)
            {
                rectangleCount++;
            }
        }

        var selectionRectangles = rectangleCount - ChromeRectangleCount;
        var pointer = new Point(DefaultContentLeft + (FontSize * PointerBoundaryOffset), DefaultContentTop + (FontSize * LineHeightRatioForTest * PointerBoundaryOffset));
        box.DispatchPointerPressed(pointer);
        box.DispatchPointerReleased(pointer);

        await Assert.That(wrappedHeight).IsEqualTo((FontSize * LineHeightRatioForTest * WrappedLineCount) + DefaultContentTop + DefaultContentBottom);
        await Assert.That(drawnLines.Count).IsEqualTo(WrappedLineCount);
        await Assert.That(drawnLines[0].Text).IsEqualTo("abc ");
        await Assert.That(drawnLines[1].Text).IsEqualTo("def");
        await Assert.That(selectionRectangles).IsEqualTo(WrappedSelectionRectangleCount);
        await Assert.That(box.CaretIndex).IsEqualTo("abc ".Length + 1);
    }

    /// <summary>Arranged zero-width content uses the same wrapped lines for drawing, keyboard navigation and pointer input.</summary>
    /// <param name="width">The arranged width, with zero chrome when the entire viewport is zero-width.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(8.0)]
    public async Task ZeroContentWidthKeepsRenderedAndInputLinesConsistent(double width)
    {
        const double FontSize = 10;
        var box = new TextBox { FontSize = FontSize, TextWrapping = TextWrapping.Wrap };
        if (width == 0)
        {
            box.BorderThickness = new(0);
            box.Padding = new(0);
        }

        // Establish the narrow viewport before adding text, which otherwise increases the desired width.
        box.Measure(new(width, RenderHeight));
        box.Arrange(new(0, 0, width, RenderHeight));
        box.Text = "abc";
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var drawnLines = new List<TextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is TextDrawCommand text)
            {
                drawnLines.Add(text);
            }
        }

        Press(box, System.Windows.Input.Key.Down);
        var down = box.CaretIndex;
        var left = box.BorderThickness.Left + box.Padding.Left;
        var top = box.BorderThickness.Top + box.Padding.Top;
        box.DispatchPointerPressed(new(left, top + (FontSize * LineHeightRatioForTest * PointerBoundaryOffset)));
        var pointer = box.CaretIndex;

        await Assert.That(box.RenderSize.Width).IsEqualTo(width);
        await Assert.That(drawnLines.Count).IsEqualTo("abc".Length);
        await Assert.That(drawnLines[0].Text).IsEqualTo("a");
        await Assert.That(drawnLines[1].Text).IsEqualTo("b");
        await Assert.That(drawnLines[2].Text).IsEqualTo("c");
        await Assert.That(down).IsEqualTo(1);
        await Assert.That(pointer).IsEqualTo(1);
    }

    /// <summary>Input before the first arrangement retains an unconstrained line layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnarrangedWrappingRetainsUnconstrainedInputLayout()
    {
        const double FontSize = 10;
        var box = new TextBox { Text = "abc", FontSize = FontSize, TextWrapping = TextWrapping.Wrap };
        Press(box, System.Windows.Input.Key.Down);
        var down = box.CaretIndex;
        box.DispatchPointerPressed(new(DefaultContentLeft, DefaultContentTop + (FontSize * LineHeightRatioForTest * PointerBoundaryOffset)));

        await Assert.That(down).IsEqualTo(0);
        await Assert.That(box.CaretIndex).IsEqualTo(0);
    }

    /// <summary>Horizontal navigation visits both visual caret positions at a soft wrap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SoftWrapBoundaryPreservesCaretAffinity()
    {
        const double FontSize = 10;
        const double Width = 48;
        var box = new TextBox
        {
            Text = "abc def",
            FontSize = FontSize,
            TextWrapping = TextWrapping.Wrap,
        };
        box.Measure(new(Width, RenderHeight));
        box.Arrange(new(0, 0, Width, RenderHeight));
        box.DispatchPointerPressed(new(Width, DefaultContentTop));
        var upstreamIndex = box.CaretIndex;
        var upstreamCaret = RenderCaret(box);
        Press(box, System.Windows.Input.Key.Right);
        var downstreamIndex = box.CaretIndex;
        var downstreamCaret = RenderCaret(box);
        Press(box, System.Windows.Input.Key.Right);
        var advancedIndex = box.CaretIndex;

        await Assert.That(upstreamIndex).IsEqualTo(WrappedBoundaryOffset);
        await Assert.That(upstreamCaret.X).IsGreaterThan(downstreamCaret.X);
        await Assert.That(upstreamCaret.Y).IsLessThan(downstreamCaret.Y);
        await Assert.That(downstreamIndex).IsEqualTo(WrappedBoundaryOffset);
        await Assert.That(advancedIndex).IsEqualTo(WrappedBoundaryOffset + 1);
    }

    /// <summary>Renders an editor and returns its focused caret rectangle.</summary>
    /// <param name="box">The arranged editor.</param>
    /// <returns>The caret rectangle.</returns>
    private static Rect RenderCaret(TextBox box)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var caret = default(Rect);
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                caret = rectangle.Rect;
            }
        }

        return caret;
    }

    /// <summary>Finds the first command of a requested drawing type.</summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="commands">The recorded commands.</param>
    /// <returns>The first matching index, or -1 when absent.</returns>
    private static int FindCommandIndex<TCommand>(IReadOnlyList<DrawCommand> commands)
        where TCommand : DrawCommand
    {
        for (var index = 0; index < commands.Count; index++)
        {
            if (commands[index] is TCommand)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(TextBox box, System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None) =>
        box.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Dispatches committed text.</summary>
    /// <param name="box">The editing control.</param>
    /// <param name="text">The inserted text.</param>
    private static void Insert(TextBox box, string text) => box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Provides deterministic text extents for the geometry fixture.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
