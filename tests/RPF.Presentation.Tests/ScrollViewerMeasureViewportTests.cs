// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies a temporary unbounded measure preserves the arranged scroll viewport.</summary>
public sealed class ScrollViewerMeasureViewportTests
{
    /// <summary>The finite viewport width.</summary>
    private const double ViewportWidth = 100;

    /// <summary>The finite viewport height.</summary>
    private const double ViewportHeight = 80;

    /// <summary>The overflowing content width.</summary>
    private const double ContentWidth = 300;

    /// <summary>The overflowing content height.</summary>
    private const double ContentHeight = 200;

    /// <summary>A finite measure constraint for the horizontal axis.</summary>
    private const double FiniteWidth = ViewportWidth;

    /// <summary>Re-measures with an unbounded vertical constraint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnboundedRemeasureRetainsBothOffsetsAfterFiniteArrange()
    {
        var viewer = new ScrollViewer
        {
            Content = new SizedChild(new(ContentWidth, ContentHeight)),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Layout(viewer, new(ViewportWidth, ViewportHeight));
        viewer.ScrollToHorizontalOffset(double.PositiveInfinity);
        viewer.ScrollToVerticalOffset(double.PositiveInfinity);
        viewer.UpdateLayout();
        var horizontalOffset = viewer.HorizontalOffset;
        var verticalOffset = viewer.VerticalOffset;
        viewer.InvalidateMeasure();
        viewer.Measure(new(FiniteWidth, double.PositiveInfinity));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(horizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(verticalOffset);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(ViewportWidth);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(ViewportHeight);

        // Native WPF restores the finite viewport through a finite measure before arrangement.
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));

        await Assert.That(horizontalOffset).IsGreaterThan(0);
        await Assert.That(verticalOffset).IsGreaterThan(0);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(horizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(verticalOffset);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(ViewportWidth);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(ViewportHeight);
    }

    /// <summary>Offsets requested during an unbounded measure apply after the finite arrange returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsRequestedBetweenMeasureAndArrangeAreAppliedAfterFiniteRestore()
    {
        const double requestedHorizontalOffset = 80;
        const double requestedVerticalOffset = 90;
        var viewer = new ScrollViewer
        {
            Content = new SizedChild(new(ContentWidth, ContentHeight)),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Layout(viewer, new(ViewportWidth, ViewportHeight));
        viewer.InvalidateMeasure();
        viewer.Measure(new(FiniteWidth, double.PositiveInfinity));
        viewer.ScrollToHorizontalOffset(requestedHorizontalOffset);
        viewer.ScrollToVerticalOffset(requestedVerticalOffset);

        // Native WPF applies pending offsets after the viewport is measured at its finite size again.
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        viewer.UpdateLayout();

        await Assert.That(viewer.HorizontalOffset).IsEqualTo(requestedHorizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(requestedVerticalOffset);
    }

    /// <summary>An arrange-time remeasure settles inside the active parent layout pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangeRemeasureDoesNotReinvalidateViewer()
    {
        var child = new WidthConstrainedChild(ContentHeight);
        var viewer = new ScrollViewer
        {
            Content = child,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
        };
        viewer.Measure(new(ContentWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));

        await Assert.That(viewer.IsMeasureValid).IsTrue();
        await Assert.That(viewer.IsArrangeValid).IsTrue();
        await Assert.That(child.IsMeasureValid).IsTrue();
    }

    /// <summary>Measures and arranges the supplied viewer.</summary>
    /// <param name="viewer">The viewer to lay out.</param>
    /// <param name="size">The finite viewport allocation.</param>
    private static void Layout(ScrollViewer viewer, Size size)
    {
        viewer.Measure(size);
        viewer.Arrange(new(0, 0, size.Width, size.Height));
        viewer.UpdateLayout();
    }

    /// <summary>Provides fixed physical content dimensions.</summary>
    /// <param name="size">The desired content size.</param>
    private sealed class SizedChild(Size size) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => size;
    }

    /// <summary>Models wrapped content whose desired width follows the finite constraint.</summary>
    /// <param name="height">The fixed desired height.</param>
    private sealed class WidthConstrainedChild(double height) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(
            double.IsFinite(availableSize.Width) ? availableSize.Width : ContentWidth,
            height);
    }
}
