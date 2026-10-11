// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Platform.Tests;

/// <summary>Verifies native window dispatch reaches the scroll bars of the ScrollViewer template.</summary>
[NotInParallel]
public sealed class ScrollViewerPointerRoutingTests
{
    /// <summary>The square native window and viewer allocation.</summary>
    private const int Allocation = 100;

    /// <summary>The fraction locating a rectangle center.</summary>
    private const double Midpoint = 0.5;

    /// <summary>The wheel input version supported by the native ABI.</summary>
    private const uint WheelVersion = 1;

    /// <summary>One downward wheel notch.</summary>
    private const int NotchDelta = -120;

    /// <summary>The notches that scroll the overflowing content to its end.</summary>
    private const int NotchesToEnd = 5;

    /// <summary>The distance a scroll viewer scrolls for one wheel event, as in WPF.</summary>
    private const double NotchDistance = 48;

    /// <summary>A native wheel over the scroll bar scrolls a notch at a time to the bottom, and a press above the thumb pages back up.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GutterWheelAndTrackPressRouteThroughWindowDispatcher()
    {
        var (root, viewer) = CreateWindow();
        var track = Bounds(VerticalTrack(viewer), root);
        var pointer = new Point(track.X + (track.Width * Midpoint), track.Y + (track.Height * Midpoint));
        var dispatcher = new WindowInputDispatcher(root);
        dispatcher.PointerMoved(pointer);

        var wheel = new NativeWheelEvent
        {
            Version = WheelVersion,
            X = (float)pointer.X,
            Y = (float)pointer.Y,
            Vertical = NotchDelta,
        };
        dispatcher.DispatchWheel(wheel);
        root.UpdateLayout();
        var firstNotch = viewer.VerticalOffset;
        for (var notch = 1; notch < NotchesToEnd; notch++)
        {
            dispatcher.DispatchWheel(wheel);
            root.UpdateLayout();
        }

        var reachedEnd = viewer.VerticalOffset;
        dispatcher.PointerPressed(new(track.X + (track.Width * Midpoint), track.Y + 1));
        dispatcher.PointerReleased(new(track.X + (track.Width * Midpoint), track.Y + 1));
        root.UpdateLayout();
        var pagedUp = viewer.VerticalOffset;
        dispatcher.Deactivate();

        await Assert.That(firstNotch).IsEqualTo(NotchDistance);
        await Assert.That(reachedEnd).IsEqualTo(viewer.ScrollableHeight);
        await Assert.That(pagedUp).IsEqualTo(Math.Max(0, viewer.ScrollableHeight - viewer.ViewportHeight));
    }

    /// <summary>A native pointer drag updates the thumb after leaving the window bounds and stops on release.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ThumbDragCapturesOutsideWindowUntilDispatcherRelease()
    {
        var (root, viewer) = CreateWindow();
        var thumb = Bounds(VerticalTrack(viewer).Thumb!, root);
        var start = new Point(thumb.X + (thumb.Width * Midpoint), thumb.Y + (thumb.Height * Midpoint));
        var outside = new Point(start.X, Allocation + Allocation);
        var dispatcher = new WindowInputDispatcher(root);

        dispatcher.PointerMoved(start);
        dispatcher.PointerPressed(start);
        dispatcher.PointerMoved(outside);
        root.UpdateLayout();
        var draggedOffset = viewer.VerticalOffset;
        dispatcher.PointerReleased(outside);
        dispatcher.PointerMoved(new(start.X, 0));
        root.UpdateLayout();
        var releasedOffset = viewer.VerticalOffset;
        dispatcher.Deactivate();

        await Assert.That(draggedOffset).IsEqualTo(viewer.ScrollableHeight);
        await Assert.That(releasedOffset).IsEqualTo(draggedOffset);
    }

    /// <summary>A native pointer over a scroll bar marks the bar as under the mouse, which enables its track as the Aero2 template asks.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HoveringTheScrollBarEnablesItsTrack()
    {
        var (root, viewer) = CreateWindow();
        var bar = (ScrollBar)viewer.Template!.FindName("PART_VerticalScrollBar", viewer)!;
        var track = Bounds(bar.Track!, root);
        var dispatcher = new WindowInputDispatcher(root);
        var away = (bar.IsMouseOver, bar.Track!.IsEnabled);

        dispatcher.PointerMoved(new(track.X + (track.Width * Midpoint), track.Y + (track.Height * Midpoint)));
        var over = (bar.IsMouseOver, bar.Track.IsEnabled);
        dispatcher.PointerExited();
        dispatcher.Deactivate();

        await Assert.That(away).IsEqualTo((false, false));
        await Assert.That(over).IsEqualTo((true, true));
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
        root.UpdateLayout();
        return (root, viewer);
    }

    /// <summary>Finds the track of the vertical scroll bar in the viewer template.</summary>
    /// <param name="viewer">The arranged scroll viewer.</param>
    /// <returns>The track that holds the page buttons and the thumb.</returns>
    private static Track VerticalTrack(ScrollViewer viewer) => ((ScrollBar)viewer.Template!.FindName("PART_VerticalScrollBar", viewer)!).Track!;

    /// <summary>Maps the bounds of an element to the window root.</summary>
    /// <param name="element">The arranged element.</param>
    /// <param name="root">The window root.</param>
    /// <returns>The element bounds in root coordinates.</returns>
    private static Rect Bounds(UIElement element, Visual root) => element.TransformToAncestor(root).TransformBounds(new(element.RenderSize));

    /// <summary>Provides overflowing content independently of measurement constraints.</summary>
    private sealed class FixedSizeChild : UIElement
    {
        /// <summary>The overflowing content extent.</summary>
        private const int ContentExtent = 320;

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(ContentExtent, ContentExtent);
    }
}
