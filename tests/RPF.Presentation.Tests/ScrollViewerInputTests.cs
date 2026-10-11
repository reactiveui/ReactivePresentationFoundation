// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies queued offset requests: before the first layout, at the edges, clamped to the content and rejected when NaN.</summary>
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
        viewer.UpdateLayout();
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
        viewer.UpdateLayout();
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
        viewer.UpdateLayout();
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
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(ContentWidth - Allocation);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ContentHeight - Allocation);
        viewer.ScrollToHorizontalOffset(double.NegativeInfinity);
        viewer.ScrollToVerticalOffset(double.NegativeInfinity);
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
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

    /// <summary>Performs the square layout and the layout pass that runs the queued scroll commands.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Layout(ScrollViewer viewer)
    {
        viewer.Measure(new(Allocation, Allocation));
        viewer.Arrange(new(0, 0, Allocation, Allocation));
        viewer.UpdateLayout();
    }

    /// <summary>Provides overflowing content independently of measurement constraints.</summary>
    private sealed class FixedSizeChild : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(ContentWidth, ContentHeight);
    }
}
