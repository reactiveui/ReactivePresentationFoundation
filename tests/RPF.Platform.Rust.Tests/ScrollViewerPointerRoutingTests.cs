// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies native window dispatch reaches ScrollViewer scrollbar chrome.</summary>
[NotInParallel]
public sealed class ScrollViewerPointerRoutingTests
{
    /// <summary>The square native window and viewer allocation.</summary>
    private const int Allocation = 100;

    /// <summary>The fraction locating a rectangle center.</summary>
    private const double Midpoint = 0.5;

    /// <summary>The wheel input version supported by the native ABI.</summary>
    private const uint WheelVersion = 1;

    /// <summary>A downward wheel input large enough to reach the content end.</summary>
    private const int EndWheelDelta = -12_000;

    /// <summary>A native pointer routed through the gutter wheels to bottom and pages back up.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GutterWheelAndTrackPressRouteThroughWindowDispatcher()
    {
        var (root, viewer) = CreateWindow();
        using var drawing = new DrawingRecorder();
        viewer.RenderDrawing(drawing);
        var rectangles = ChromeRectangles(viewer, drawing);
        var track = rectangles.MaxBy(static rectangle => rectangle.Height);
        var pointer = new Point(track.X + (track.Width * Midpoint), track.Y + (track.Height * Midpoint));
        var dispatcher = new WindowInputDispatcher(root);

        dispatcher.DispatchWheel(new NativeWheelEvent
        {
            Version = WheelVersion,
            X = (float)pointer.X,
            Y = (float)pointer.Y,
            Vertical = EndWheelDelta,
        });
        var reachedEnd = viewer.VerticalOffset;
        dispatcher.PointerPressed(new(track.X + (track.Width * Midpoint), track.Y + 1));
        dispatcher.PointerReleased(new(track.X + (track.Width * Midpoint), track.Y + 1));
        var pagedUp = viewer.VerticalOffset;
        dispatcher.Deactivate();

        await Assert.That(reachedEnd).IsEqualTo(viewer.ScrollableHeight);
        await Assert.That(pagedUp).IsEqualTo(Math.Max(0, viewer.ScrollableHeight - viewer.ViewportHeight));
    }

    /// <summary>A native pointer drag updates the thumb after leaving the window bounds and stops on release.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ThumbDragCapturesOutsideWindowUntilDispatcherRelease()
    {
        var (root, viewer) = CreateWindow();
        using var drawing = new DrawingRecorder();
        viewer.RenderDrawing(drawing);
        var rectangles = ChromeRectangles(viewer, drawing);
        var thumb = rectangles.MinBy(static rectangle => rectangle.Height);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        var outside = new Point(start.X, Allocation + Allocation);
        var dispatcher = new WindowInputDispatcher(root);

        dispatcher.PointerPressed(start);
        dispatcher.PointerMoved(outside);
        var draggedOffset = viewer.VerticalOffset;
        dispatcher.PointerReleased(outside);
        dispatcher.PointerMoved(new(start.X, 0));
        var releasedOffset = viewer.VerticalOffset;
        dispatcher.Deactivate();

        await Assert.That(draggedOffset).IsEqualTo(viewer.ScrollableHeight);
        await Assert.That(releasedOffset).IsEqualTo(draggedOffset);
    }

    /// <summary>Creates an arranged native root and overflowing scroll viewer.</summary>
    /// <returns>The root and viewer used by the dispatcher.</returns>
    private static (Grid Root, ScrollViewer Viewer) CreateWindow()
    {
        var viewer = new ScrollViewer
        {
            Content = new FixedSizeChild(),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Visible,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
        };
        var root = new Grid();
        _ = root.Children.Add(viewer);
        root.Measure(new(Allocation, Allocation));
        root.Arrange(new(0, 0, Allocation, Allocation));
        return (root, viewer);
    }

    /// <summary>Finds the rendered scrollbar track and thumb rectangles.</summary>
    /// <param name="viewer">The arranged scroll viewer.</param>
    /// <param name="drawing">The recorded drawing commands.</param>
    /// <returns>The vertical scrollbar rectangles.</returns>
    private static List<Rect> ChromeRectangles(ScrollViewer viewer, DrawingRecorder drawing)
    {
        List<Rect> rectangles = [];
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand { Rect: var rectangle }
                && rectangle.X >= viewer.ViewportWidth
                && rectangle.Bottom <= viewer.ViewportHeight)
            {
                rectangles.Add(rectangle);
            }
        }

        return rectangles;
    }

    /// <summary>Provides overflowing content independently of measurement constraints.</summary>
    private sealed class FixedSizeChild : UIElement
    {
        /// <summary>The overflowing content extent.</summary>
        private const int ContentExtent = 320;

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(ContentExtent, ContentExtent);
    }
}
