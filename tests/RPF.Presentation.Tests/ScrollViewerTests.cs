// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies physical content scrolling, layout metrics, and routed wheel input.</summary>
public sealed class ScrollViewerTests
{
    /// <summary>Verifies default and attached visibility settings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndAttachedVisibilityAreCompatible()
    {
        var viewer = new ScrollViewer();
        var target = new DependencyObject();
        ScrollViewer.SetHorizontalScrollBarVisibility(target, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(target, ScrollBarVisibility.Hidden);
        await Assert.That(viewer is ContentControl).IsTrue();
        await Assert.That(viewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Disabled);
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Visible);
        await Assert.That(ScrollViewer.GetHorizontalScrollBarVisibility(target)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetVerticalScrollBarVisibility(target)).IsEqualTo(ScrollBarVisibility.Hidden);
    }

    /// <summary>Verifies enabled axes measure unrestricted content and reserve visible gutters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutPublishesPhysicalExtentAndViewport()
    {
        var child = new SizedChild(new(300, 200));
        var viewer = Create(child, ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        await Assert.That(child.Constraint.Width).IsEqualTo(double.PositiveInfinity);
        await Assert.That(child.Constraint.Height).IsEqualTo(double.PositiveInfinity);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(300);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(200);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(88);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(68);
        await Assert.That(viewer.ScrollableWidth).IsEqualTo(212);
        await Assert.That(viewer.ScrollableHeight).IsEqualTo(132);
        await Assert.That(viewer.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies disabled axes constrain measurement and reject offsets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledAxesConstrainContentAndStayAtZero()
    {
        var child = new SizedChild(new(300, 200));
        var viewer = Create(child, ScrollBarVisibility.Disabled, ScrollBarVisibility.Disabled);
        viewer.ScrollToHorizontalOffset(100);
        viewer.ScrollToVerticalOffset(100);
        await Assert.That(child.Constraint).IsEqualTo(new Size(100, 80));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
        await Assert.That(viewer.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies Auto reevaluates overflow introduced by the other axis gutter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityResolvesCrossAxisOverflow()
    {
        var viewer = Create(new SizedChild(new(95, 100)), ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);
        await Assert.That(viewer.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(88);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(68);
    }

    /// <summary>Verifies programmatic offsets clamp and reset after content replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsClampAfterResizeAndReplacement()
    {
        var viewer = Create(new SizedChild(new(300, 200)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.ScrollToHorizontalOffset(double.PositiveInfinity);
        viewer.ScrollToVerticalOffset(double.PositiveInfinity);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(200);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(120);
        Layout(viewer, new(250, 180));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(50);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(20);
        viewer.Content = new SizedChild(new(20, 20));
        Layout(viewer, new(100, 80));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies page and edge navigation operate in viewport units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageAndEdgeNavigationUsePhysicalMetrics()
    {
        var viewer = Create(new SizedChild(new(300, 200)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.PageRight();
        viewer.PageDown();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(100);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(80);
        viewer.ScrollToRightEnd();
        viewer.ScrollToBottom();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(200);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(120);
        viewer.ScrollToLeftEnd();
        viewer.ScrollToTop();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies computed metrics reject public writes and publish reactive updates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsAreReadOnlyAndReactive()
    {
        var viewer = Create(new SizedChild(new(300, 200)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        var values = new List<object?>();
        using var observation = viewer.ObserveValue(ScrollViewer.VerticalOffsetProperty).Subscribe(new Observer<object?>(values.Add));
        viewer.ScrollToVerticalOffset(20);
        await Assert.That(values).IsEquivalentTo(new object?[] { 0.0, 20.0 });
        await Assert.That(() => viewer.SetValue(ScrollViewer.VerticalOffsetProperty, 10.0)).Throws<InvalidOperationException>();
        await Assert.That(() => viewer.ClearValue(ScrollViewer.ExtentHeightProperty)).Throws<InvalidOperationException>();
        await Assert.That(viewer.VerticalOffset).IsEqualTo(20);
        await Assert.That(viewer.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies wheel input bubbles from a viewer when its offset cannot change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelAtBoundaryBubblesToParent()
    {
        var viewer = Create(new SizedChild(new(300, 200)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        var parent = new ContentControl { Content = viewer };
        var bubbled = 0;
        parent.MouseWheel += (_, _) => bubbled++;
        viewer.DispatchMouseWheel(new(10, 10), -120);
        await Assert.That(viewer.VerticalOffset).IsGreaterThan(0);
        await Assert.That(bubbled).IsEqualTo(0);
        viewer.ScrollToBottom();
        viewer.DispatchMouseWheel(new(10, 10), -120);
        await Assert.That(bubbled).IsEqualTo(1);
    }

    /// <summary>Verifies preview cancellation and horizontal wheel packet direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelHonorsPreviewAndHorizontalDirection()
    {
        var viewer = Create(new SizedChild(new(300, 200)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.DispatchMouseWheel(new(10, 10), 120, true);
        await Assert.That(viewer.HorizontalOffset).IsGreaterThan(0);
        viewer.PreviewMouseWheel += static (_, args) => args.Handled = true;
        viewer.DispatchMouseWheel(new(10, 10), -120);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Creates a viewer with fixed physical content.</summary>
    /// <param name="child">The content visual.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <returns>The arranged viewer.</returns>
    private static ScrollViewer Create(UIElement child, ScrollBarVisibility horizontal, ScrollBarVisibility vertical)
    {
        var viewer = new ScrollViewer { Content = child, HorizontalScrollBarVisibility = horizontal, VerticalScrollBarVisibility = vertical };
        Layout(viewer, new(100, 80));
        return viewer;
    }

    /// <summary>Measures and arranges the supplied viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="size">The viewport allocation.</param>
    private static void Layout(ScrollViewer viewer, Size size)
    {
        viewer.Measure(size);
        viewer.Arrange(new(0, 0, size.Width, size.Height));
    }

    /// <summary>Provides deterministic physical dimensions.</summary>
    /// <param name="size">The desired content size.</param>
    private sealed class SizedChild(Size size) : UIElement
    {
        /// <summary>Gets the latest measurement constraint.</summary>
        internal Size Constraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            Constraint = availableSize;
            return size;
        }
    }
}
