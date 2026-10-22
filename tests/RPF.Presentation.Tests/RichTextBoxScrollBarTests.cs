// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies document scroll gutter rendering and pointer interaction.</summary>
[NotInParallel]
public sealed class RichTextBoxScrollBarTests
{
    /// <summary>The editor width.</summary>
    private const double EditorWidth = 100;

    /// <summary>The editor height.</summary>
    private const double EditorHeight = 60;

    /// <summary>The content inset.</summary>
    private const double ContentInset = 4;

    /// <summary>The midpoint fraction used for pointer coordinates.</summary>
    private const double Midpoint = 0.5;

    /// <summary>The width of an overflowing embedded visual.</summary>
    private const double WideChildWidth = 240;

    /// <summary>The height of a single-line embedded visual.</summary>
    private const double ShortChildHeight = 20;

    /// <summary>The height of a vertically overflowing embedded visual.</summary>
    private const double TallChildHeight = 180;

    /// <summary>The expanded editor width.</summary>
    private const double ExpandedWidth = 400;

    /// <summary>The expanded editor height.</summary>
    private const double ExpandedHeight = 300;

    /// <summary>The width that overflows after reserving the vertical gutter.</summary>
    private const double CrossAxisChildWidth = 90;

    /// <summary>The viewport width after reserving its gutter.</summary>
    private const double CrossAxisViewportWidth = 80;

    /// <summary>The viewport height after reserving its gutter.</summary>
    private const double CrossAxisViewportHeight = 40;

    /// <summary>The track and thumb drawn for each scrollbar.</summary>
    private const int ChromePartCount = 2;

    /// <summary>The document used for vertical overflow.</summary>
    private const string OverflowText = "one\r\ntwo\r\nthree\r\nfour\r\nfive\r\nsix\r\nseven\r\neight";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurements.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new ScrollTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Automatic vertical gutters appear only when the document overflows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityReservesGutterOnlyForOverflow()
    {
        var shortEditor = Create("short", ScrollBarVisibility.Auto, ScrollBarVisibility.Hidden);
        var longEditor = Create(OverflowText, ScrollBarVisibility.Auto, ScrollBarVisibility.Hidden);
        using var shortDrawing = Draw(shortEditor);
        using var longDrawing = Draw(longEditor);
        var shortClip = TextClip(shortDrawing);
        var longClip = TextClip(longDrawing);
        await Assert.That(shortClip.Width).IsEqualTo(EditorWidth - (ContentInset + ContentInset));
        await Assert.That(longClip.Width).IsLessThan(shortClip.Width);
        await Assert.That(VerticalGutterRectangles(longDrawing, longClip).Count).IsGreaterThan(1);
    }

    /// <summary>Visible gutters reserve both axes even for a short document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleVisibilityReservesBothGuttersWithoutOverflow()
    {
        var editor = Create("short", ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        await Assert.That(clip.Width).IsLessThan(EditorWidth - (ContentInset + ContentInset));
        await Assert.That(clip.Height).IsLessThan(EditorHeight - (ContentInset + ContentInset));
        await Assert.That(VerticalGutterRectangles(drawing, clip).Count).IsGreaterThan(1);
    }

    /// <summary>Hidden and disabled axes leave the full text viewport available.</summary>
    /// <param name="visibility">The scrollbar visibility.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ScrollBarVisibility.Hidden)]
    [Arguments(ScrollBarVisibility.Disabled)]
    public async Task NonVisibleAxesDoNotReserveGutters(ScrollBarVisibility visibility)
    {
        var editor = Create(OverflowText, visibility, visibility);
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        await Assert.That(clip.Width).IsEqualTo(EditorWidth - (ContentInset + ContentInset));
        await Assert.That(clip.Height).IsEqualTo(EditorHeight - (ContentInset + ContentInset));
        await Assert.That(VerticalGutterRectangles(drawing, clip).Count).IsEqualTo(0);
        editor.ScrollToVerticalOffset(double.MaxValue);
        if (visibility == ScrollBarVisibility.Disabled)
        {
            await Assert.That(editor.VerticalOffset).IsEqualTo(0);
        }
        else
        {
            await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        }
    }

    /// <summary>Scrollbar gutters cannot resolve an unsnapped document insertion position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GutterHitTestingDoesNotReturnDocumentPosition()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        var verticalPoint = new Point((clip.Right + EditorWidth) * Midpoint, clip.Y + 1);
        var horizontalPoint = new Point(clip.X + 1, (clip.Bottom + EditorHeight) * Midpoint);
        await Assert.That(editor.GetPositionFromPoint(verticalPoint, false)).IsNull();
        await Assert.That(editor.GetPositionFromPoint(horizontalPoint, false)).IsNull();
        await Assert.That(editor.GetPositionFromPoint(new(clip.X + 1, clip.Y + 1), false)).IsNotNull();
    }

    /// <summary>Track paging changes scroll position while preserving the document selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalTrackPagingPreservesSelection()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Hidden);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToVerticalOffset(0);
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        var rectangles = VerticalGutterRectangles(drawing, clip);
        await Assert.That(rectangles.Count).IsGreaterThan(1);
        var track = rectangles.MaxBy(static rectangle => rectangle.Height);
        var point = new Point(track.X + (track.Width * Midpoint), track.Bottom - 1);
        editor.DispatchPointerPressed(point);
        editor.DispatchPointerReleased(point);
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
    }

    /// <summary>Dragging a thumb beyond its track clamps scrolling and preserves selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalThumbDraggingClampsAndPreservesSelection()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Hidden);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToVerticalOffset(double.MaxValue);
        var maximum = editor.VerticalOffset;
        editor.ScrollToVerticalOffset(0);
        using var drawing = Draw(editor);
        var rectangles = VerticalGutterRectangles(drawing, TextClip(drawing));
        await Assert.That(rectangles.Count).IsGreaterThan(1);
        var thumb = rectangles.MinBy(static rectangle => rectangle.Height);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        var end = new Point(start.X, EditorHeight + EditorHeight);
        editor.DispatchPointerPressed(start);
        editor.DispatchPointerMoved(end);
        editor.DispatchPointerReleased(end);
        await Assert.That(maximum).IsGreaterThan(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(maximum);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
        editor.DispatchPointerMoved(start);
        await Assert.That(editor.VerticalOffset).IsEqualTo(maximum);
    }

    /// <summary>Horizontal track clicks page in both directions without changing selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalTrackPagingPreservesSelection()
    {
        var editor = CreateInline(new(WideChildWidth, ShortChildHeight), ScrollBarVisibility.Hidden, ScrollBarVisibility.Visible);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToHorizontalOffset(0);
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        var rectangles = HorizontalGutterRectangles(drawing, clip);
        await Assert.That(rectangles.Count).IsEqualTo(ChromePartCount);
        var track = rectangles.MaxBy(static rectangle => rectangle.Width);
        var right = new Point(track.Right - 1, track.Y + (track.Height * Midpoint));
        editor.DispatchPointerPressed(right);
        editor.DispatchPointerReleased(right);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(clip.Width);
        var left = new Point(track.X + 1, right.Y);
        editor.DispatchPointerPressed(left);
        editor.DispatchPointerReleased(left);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
    }

    /// <summary>Horizontal thumb drags clamp at both ends and stop after pointer release.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalThumbDraggingClampsBothEndsAndPreservesSelection()
    {
        var editor = CreateInline(new(WideChildWidth, ShortChildHeight), ScrollBarVisibility.Hidden, ScrollBarVisibility.Visible);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToHorizontalOffset(double.MaxValue);
        var maximum = editor.HorizontalOffset;
        editor.ScrollToHorizontalOffset(0);
        using var drawing = Draw(editor);
        var rectangles = HorizontalGutterRectangles(drawing, TextClip(drawing));
        await Assert.That(rectangles.Count).IsEqualTo(ChromePartCount);
        var thumb = rectangles.MinBy(static rectangle => rectangle.Width);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        var right = new Point(EditorWidth + EditorWidth, start.Y);
        var left = new Point(-EditorWidth, start.Y);
        editor.DispatchPointerPressed(start);
        editor.DispatchPointerMoved(right);
        await Assert.That(maximum).IsGreaterThan(0);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(maximum);
        editor.DispatchPointerMoved(left);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        editor.DispatchPointerReleased(left);
        editor.DispatchPointerMoved(right);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
    }

    /// <summary>Document shrink, viewport growth, and disabling axes remove obsolete offsets.</summary>
    /// <param name="change">The change that removes overflow.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("document")]
    [Arguments("resize")]
    [Arguments("policy")]
    public async Task RemovingOverflowClampsBothOffsets(string change)
    {
        var editor = CreateInline(new(WideChildWidth, TallChildHeight), ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        editor.ScrollToHorizontalOffset(double.MaxValue);
        editor.ScrollToVerticalOffset(double.MaxValue);
        await Assert.That(editor.HorizontalOffset).IsGreaterThan(0);
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        var size = new Size(EditorWidth, EditorHeight);
        if (change == "document")
        {
            editor.Document = new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("a")));
        }
        else if (change == "resize")
        {
            size = new(ExpandedWidth, ExpandedHeight);
        }
        else if (change == "policy")
        {
            editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            editor.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }

        editor.Measure(size);
        editor.Arrange(new(0, 0, size.Width, size.Height));
        using var drawing = Draw(editor);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>A disabled editor ignores track presses and thumb drags.</summary>
    /// <param name="vertical">Whether to exercise the vertical gutter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisabledEditorIgnoresScrollChrome(bool vertical)
    {
        var editor = CreateInline(new(WideChildWidth, TallChildHeight), ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToHorizontalOffset(0);
        editor.ScrollToVerticalOffset(0);
        editor.IsEnabled = false;
        using var drawing = Draw(editor);
        var clip = TextClip(drawing);
        var rectangles = vertical ? VerticalGutterRectangles(drawing, clip) : HorizontalGutterRectangles(drawing, clip);
        await Assert.That(rectangles.Count).IsEqualTo(ChromePartCount);
        var thumb = vertical ? rectangles.MinBy(static rectangle => rectangle.Height) : rectangles.MinBy(static rectangle => rectangle.Width);
        var track = vertical ? rectangles.MaxBy(static rectangle => rectangle.Height) : rectangles.MaxBy(static rectangle => rectangle.Width);
        var end = vertical ? new Point(track.X + (track.Width * Midpoint), track.Bottom - 1) : new Point(track.Right - 1, track.Y + (track.Height * Midpoint));
        editor.DispatchPointerPressed(end);
        editor.DispatchPointerReleased(end);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        editor.DispatchPointerPressed(start);
        editor.DispatchPointerMoved(end);
        editor.DispatchPointerReleased(end);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
    }

    /// <summary>Vertical overflow creates horizontal overflow after reserving its gutter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityResolvesCrossAxisOverflowWithoutRemeasuringStableLayout()
    {
        var measurer = new ScrollTextMeasurer();
        TextServices.Measurer = measurer;
        var editor = CreateInline(new(CrossAxisChildWidth, EditorHeight), ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);
        ((System.Windows.Documents.Paragraph)editor.Document.Blocks[0]).Inlines.Add(new System.Windows.Documents.Run("a"));
        using var first = Draw(editor);
        var clip = TextClip(first);
        await Assert.That(clip.Width).IsEqualTo(CrossAxisViewportWidth);
        await Assert.That(clip.Height).IsEqualTo(CrossAxisViewportHeight);
        await Assert.That(VerticalGutterRectangles(first, clip).Count).IsEqualTo(ChromePartCount);
        await Assert.That(HorizontalGutterRectangles(first, clip).Count).IsEqualTo(ChromePartCount);
        var calls = measurer.Calls;
        await Assert.That(calls).IsGreaterThan(0);
        using var second = Draw(editor);
        _ = editor.GetCharacterRect(0);
        _ = editor.GetPositionFromPoint(new(ContentInset + 1, ContentInset + 1), true);
        await Assert.That(TextClip(second)).IsEqualTo(clip);
        await Assert.That(measurer.Calls).IsEqualTo(calls);
    }

    /// <summary>Creates an editor containing an inline visual with fixed desired dimensions.</summary>
    /// <param name="size">The visual dimensions.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox CreateInline(Size size, ScrollBarVisibility vertical, ScrollBarVisibility horizontal)
    {
        var editor = new RichTextBox(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.InlineUIContainer(new FixedSizeChild(size)))))
        {
            VerticalScrollBarVisibility = vertical,
            HorizontalScrollBarVisibility = horizontal,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Creates an arranged editor with explicit axis visibility.</summary>
    /// <param name="text">The document text.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(string text, ScrollBarVisibility vertical, ScrollBarVisibility horizontal)
    {
        var editor = new RichTextBox(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(text))))
        {
            VerticalScrollBarVisibility = vertical,
            HorizontalScrollBarVisibility = horizontal,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Records the editor drawing commands.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The recorded drawing context.</returns>
    private static DrawingRecorder Draw(RichTextBox editor)
    {
        var drawing = new DrawingRecorder();
        editor.RenderDrawing(drawing);
        return drawing;
    }

    /// <summary>Finds the inset text clip.</summary>
    /// <param name="drawing">The recorded commands.</param>
    /// <returns>The text viewport rectangle.</returns>
    private static Rect TextClip(DrawingRecorder drawing)
    {
        foreach (var command in drawing.Commands)
        {
            if (command is ClipDrawCommand clip
                && BitConverter.DoubleToInt64Bits(clip.Rect.X) == BitConverter.DoubleToInt64Bits(ContentInset)
                && BitConverter.DoubleToInt64Bits(clip.Rect.Y) == BitConverter.DoubleToInt64Bits(ContentInset))
            {
                return clip.Rect;
            }
        }

        throw new InvalidOperationException("The editor did not draw its text viewport clip.");
    }

    /// <summary>Finds the track and thumb rectangles beside the text clip.</summary>
    /// <param name="drawing">The recorded commands.</param>
    /// <param name="clip">The text clip.</param>
    /// <returns>The vertical gutter rectangles.</returns>
    private static List<Rect> VerticalGutterRectangles(DrawingRecorder drawing, Rect clip)
    {
        List<Rect> rectangles = [];
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand { Rect: var rectangle }
                && rectangle.X >= clip.Right && rectangle.Width > 0 && rectangle.Height > 0 && rectangle.Bottom <= EditorHeight)
            {
                rectangles.Add(rectangle);
            }
        }

        return rectangles;
    }

    /// <summary>Finds the horizontal track and thumb below the text clip.</summary>
    /// <param name="drawing">The recorded commands.</param>
    /// <param name="clip">The text clip.</param>
    /// <returns>The horizontal gutter rectangles.</returns>
    private static List<Rect> HorizontalGutterRectangles(DrawingRecorder drawing, Rect clip)
    {
        List<Rect> rectangles = [];
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand { Rect: var rectangle }
                && rectangle.Y >= clip.Bottom && rectangle.Width > 0 && rectangle.Height > 0 && rectangle.Right <= clip.Right)
            {
                rectangles.Add(rectangle);
            }
        }

        return rectangles;
    }

    /// <summary>Measures each character independently of installed fonts.</summary>
    private sealed class ScrollTextMeasurer : ITextMeasurer
    {
        /// <summary>Gets the number of measured fragments.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Calls++;
            return new(text.Length * fontSize, fontSize);
        }
    }

    /// <summary>Provides fixed embedded visual dimensions independently of available width.</summary>
    /// <param name="size">The desired dimensions.</param>
    private sealed class FixedSizeChild(Size size) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => size;
    }
}
