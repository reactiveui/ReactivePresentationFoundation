// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies deferred offset requests and routed scrollbar pointer input.</summary>
public sealed class ScrollViewerInputTests
{
    /// <summary>The overflowing content width.</summary>
    private const double ContentWidth = 320;

    /// <summary>The overflowing content height.</summary>
    private const double ContentHeight = 240;

    /// <summary>The square viewer allocation.</summary>
    private const double Allocation = 100;

    /// <summary>The horizontal offset requested before layout.</summary>
    private const double RequestedHorizontalOffset = 60;

    /// <summary>The vertical offset requested before layout.</summary>
    private const double RequestedVerticalOffset = 70;

    /// <summary>The fraction locating a rectangle center.</summary>
    private const double Midpoint = 0.5;

    /// <summary>Offsets requested before measurement survive the initial layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialLayoutPreservesRequestedOffsets()
    {
        var viewer = Create(ScrollBarVisibility.Hidden);
        viewer.ScrollToHorizontalOffset(RequestedHorizontalOffset);
        viewer.ScrollToVerticalOffset(RequestedVerticalOffset);
        Layout(viewer);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(RequestedHorizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(RequestedVerticalOffset);
    }

    /// <summary>Home returns both physical axes to the content origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HomeResetsBothOffsets()
    {
        var viewer = Create(ScrollBarVisibility.Hidden);
        Layout(viewer);
        viewer.ScrollToHorizontalOffset(RequestedHorizontalOffset);
        viewer.ScrollToVerticalOffset(RequestedVerticalOffset);
        viewer.ScrollToHome();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>End returns horizontally to the origin and vertically to the content end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndResetsHorizontalOffsetAndScrollsToBottom()
    {
        var viewer = Create(ScrollBarVisibility.Hidden);
        Layout(viewer);
        viewer.ScrollToHorizontalOffset(RequestedHorizontalOffset);
        viewer.ScrollToVerticalOffset(RequestedVerticalOffset);
        viewer.ScrollToEnd();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ContentHeight - Allocation);
    }

    /// <summary>NaN requests throw without changing either physical offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNOffsetsThrowWithoutChangingPosition()
    {
        var viewer = Create(ScrollBarVisibility.Hidden);
        Layout(viewer);
        viewer.ScrollToHorizontalOffset(RequestedHorizontalOffset);
        viewer.ScrollToVerticalOffset(RequestedVerticalOffset);
        await Assert.That(() => viewer.ScrollToHorizontalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => viewer.ScrollToVerticalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(RequestedHorizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(RequestedVerticalOffset);
    }

    /// <summary>Infinite offsets clamp to the corresponding content boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InfiniteOffsetsClampToBoundaries()
    {
        var viewer = Create(ScrollBarVisibility.Hidden);
        Layout(viewer);
        viewer.ScrollToHorizontalOffset(double.PositiveInfinity);
        viewer.ScrollToVerticalOffset(double.PositiveInfinity);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(ContentWidth - Allocation);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ContentHeight - Allocation);
        viewer.ScrollToHorizontalOffset(double.NegativeInfinity);
        viewer.ScrollToVerticalOffset(double.NegativeInfinity);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Dragging beyond either track end clamps and release stops further dragging.</summary>
    /// <param name="vertical">Whether to exercise the vertical scrollbar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ThumbDraggingClampsAndStopsAfterRelease(bool vertical)
    {
        var viewer = Create(ScrollBarVisibility.Visible);
        Layout(viewer);
        using var drawing = new DrawingRecorder();
        viewer.RenderDrawing(drawing);
        var rectangles = ChromeRectangles(viewer, drawing, vertical);
        var thumb = vertical ? rectangles.MinBy(static rect => rect.Height) : rectangles.MinBy(static rect => rect.Width);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        var end = vertical ? new Point(start.X, Allocation + Allocation) : new Point(Allocation + Allocation, start.Y);
        var before = vertical ? new Point(start.X, -Allocation) : new Point(-Allocation, start.Y);
        var maximum = vertical ? viewer.ScrollableHeight : viewer.ScrollableWidth;
        viewer.DispatchPointerPressed(start);
        viewer.DispatchPointerMoved(end);
        await Assert.That(Offset(viewer, vertical)).IsEqualTo(maximum);
        viewer.DispatchPointerMoved(before);
        await Assert.That(Offset(viewer, vertical)).IsEqualTo(0);
        viewer.DispatchPointerReleased(before);
        viewer.DispatchPointerMoved(end);
        await Assert.That(Offset(viewer, vertical)).IsEqualTo(0);
    }

    /// <summary>Track presses page forward and backward in viewport units.</summary>
    /// <param name="vertical">Whether to exercise the vertical scrollbar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TrackClicksPageInBothDirections(bool vertical)
    {
        var viewer = Create(ScrollBarVisibility.Visible);
        Layout(viewer);
        using var drawing = new DrawingRecorder();
        viewer.RenderDrawing(drawing);
        var rectangles = ChromeRectangles(viewer, drawing, vertical);
        var track = vertical ? rectangles.MaxBy(static rect => rect.Height) : rectangles.MaxBy(static rect => rect.Width);
        var forward = vertical ? new Point(track.X + (track.Width * Midpoint), track.Bottom - 1) : new Point(track.Right - 1, track.Y + (track.Height * Midpoint));
        var backward = vertical ? new Point(forward.X, track.Y + 1) : new Point(track.X + 1, forward.Y);
        viewer.DispatchPointerPressed(forward);
        viewer.DispatchPointerReleased(forward);
        await Assert.That(Offset(viewer, vertical)).IsEqualTo(vertical ? viewer.ViewportHeight : viewer.ViewportWidth);
        viewer.DispatchPointerPressed(backward);
        viewer.DispatchPointerReleased(backward);
        await Assert.That(Offset(viewer, vertical)).IsEqualTo(0);
    }

    /// <summary>Creates a viewer before its first layout.</summary>
    /// <param name="visibility">The scrollbar policy for both axes.</param>
    /// <returns>The unmeasured viewer.</returns>
    private static ScrollViewer Create(ScrollBarVisibility visibility) => new()
    {
        Content = new FixedSizeChild(),
        HorizontalScrollBarVisibility = visibility,
        VerticalScrollBarVisibility = visibility,
    };

    /// <summary>Performs the initial square layout.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Layout(ScrollViewer viewer)
    {
        viewer.Measure(new(Allocation, Allocation));
        viewer.Arrange(new(0, 0, Allocation, Allocation));
    }

    /// <summary>Reads the physical offset for one axis.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="vertical">Whether to read the vertical offset.</param>
    /// <returns>The physical offset.</returns>
    private static double Offset(ScrollViewer viewer, bool vertical) => vertical ? viewer.VerticalOffset : viewer.HorizontalOffset;

    /// <summary>Finds the rendered track and thumb outside the content viewport.</summary>
    /// <param name="viewer">The arranged viewer.</param>
    /// <param name="drawing">The recorded drawing commands.</param>
    /// <param name="vertical">Whether to select the vertical gutter.</param>
    /// <returns>The scrollbar rectangles.</returns>
    private static List<Rect> ChromeRectangles(ScrollViewer viewer, DrawingRecorder drawing, bool vertical)
    {
        List<Rect> rectangles = [];
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand { Rect: var rect }
                && (vertical ? rect.X >= viewer.ViewportWidth && rect.Bottom <= viewer.ViewportHeight : rect.Y >= viewer.ViewportHeight && rect.Right <= viewer.ViewportWidth))
            {
                rectangles.Add(rect);
            }
        }

        return rectangles;
    }

    /// <summary>Provides overflowing content independently of measurement constraints.</summary>
    private sealed class FixedSizeChild : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(ContentWidth, ContentHeight);
    }
}
