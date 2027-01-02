// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies physical content scrolling, layout metrics, and routed wheel input.</summary>
public sealed class ScrollViewerTests
{
    /// <summary>The fixed content width.</summary>
    private const int ContentWidth = 300;

    /// <summary>The fixed content height.</summary>
    private const int ContentHeight = 200;

    /// <summary>The initial viewer width.</summary>
    private const int AllocationWidth = 100;

    /// <summary>The initial viewer height.</summary>
    private const int AllocationHeight = 80;

    /// <summary>The width that overflows once the vertical scroll bar appears.</summary>
    private const int CrossAxisContentWidth = 95;

    /// <summary>The delta of one wheel packet.</summary>
    private const int WheelDelta = 120;

    /// <summary>The enlarged viewer width.</summary>
    private const int ResizedWidth = 250;

    /// <summary>The enlarged viewer height.</summary>
    private const int ResizedHeight = 180;

    /// <summary>The horizontal range after resizing.</summary>
    private const int ResizedHorizontalOffset = 50;

    /// <summary>The replacement content dimension.</summary>
    private const int SmallContentSize = 20;

    /// <summary>The wheel pointer coordinate within the viewport.</summary>
    private const int PointerPosition = 10;

    /// <summary>The offset published by the reactive observation.</summary>
    private const double ObservedOffset = 20.0;

    /// <summary>The attempted write to a read-only offset.</summary>
    private const double RejectedOffset = 10.0;

    /// <summary>The horizontal range without scrollbar gutters.</summary>
    private const int ScrollableWidth = ContentWidth - AllocationWidth;

    /// <summary>The vertical range without scrollbar gutters.</summary>
    private const int ScrollableHeight = ContentHeight - AllocationHeight;

    /// <summary>The initial and updated offset observation values.</summary>
    private static readonly object?[] ExpectedObservedOffsets = [0.0, ObservedOffset];

    /// <summary>Gets the viewport width beside the vertical scroll bar of the theme, which has the width the desktop reports.</summary>
    private static double GutterViewportWidth => AllocationWidth - SystemParameters.VerticalScrollBarWidth;

    /// <summary>Gets the viewport height above the horizontal scroll bar of the theme, which has the height the desktop reports.</summary>
    private static double GutterViewportHeight => AllocationHeight - SystemParameters.HorizontalScrollBarHeight;

    /// <summary>Gets the horizontal range with visible scrollbars.</summary>
    private static double GutterScrollableWidth => ContentWidth - GutterViewportWidth;

    /// <summary>Gets the vertical range with visible scrollbars.</summary>
    private static double GutterScrollableHeight => ContentHeight - GutterViewportHeight;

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
        var child = new SizedChild(new(ContentWidth, ContentHeight));
        var viewer = Create(child, ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        await Assert.That(child.Constraint.Width).IsEqualTo(double.PositiveInfinity);
        await Assert.That(child.Constraint.Height).IsEqualTo(double.PositiveInfinity);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(ContentWidth);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(ContentHeight);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(GutterViewportWidth);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(GutterViewportHeight);
        await Assert.That(viewer.ScrollableWidth).IsEqualTo(GutterScrollableWidth);
        await Assert.That(viewer.ScrollableHeight).IsEqualTo(GutterScrollableHeight);
        await Assert.That(viewer.IsMeasureValid).IsTrue();
    }

    /// <summary>
    /// Verifies disabled axes measure the content within the viewport and show no scroll bar. As in WPF, content that is larger than the
    /// viewport anyway can still be scrolled to an offset.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledAxesConstrainContentAndStayAtZero()
    {
        var child = new SizedChild(new(ContentWidth, ContentHeight));
        var viewer = Create(child, ScrollBarVisibility.Disabled, ScrollBarVisibility.Disabled);
        viewer.ScrollToHorizontalOffset(AllocationWidth);
        viewer.ScrollToVerticalOffset(AllocationWidth);
        viewer.UpdateLayout();
        await Assert.That(child.Constraint).IsEqualTo(new(AllocationWidth, AllocationHeight));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(AllocationWidth);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(AllocationWidth);
        await Assert.That(viewer.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies Auto reevaluates overflow introduced by the other axis gutter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityResolvesCrossAxisOverflow()
    {
        var viewer = Create(new SizedChild(new(CrossAxisContentWidth, AllocationWidth)), ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);
        await Assert.That(viewer.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(viewer.ViewportWidth).IsEqualTo(GutterViewportWidth);
        await Assert.That(viewer.ViewportHeight).IsEqualTo(GutterViewportHeight);
    }

    /// <summary>Verifies programmatic offsets clamp and reset after content replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsClampAfterResizeAndReplacement()
    {
        var viewer = Create(new SizedChild(new(ContentWidth, ContentHeight)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.ScrollToHorizontalOffset(double.PositiveInfinity);
        viewer.ScrollToVerticalOffset(double.PositiveInfinity);
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(ScrollableWidth);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollableHeight);
        Layout(viewer, new(ResizedWidth, ResizedHeight));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(ResizedHorizontalOffset);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(SmallContentSize);
        viewer.Content = new SizedChild(new(SmallContentSize, SmallContentSize));
        Layout(viewer, new(AllocationWidth, AllocationHeight));
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies page and edge navigation operate in viewport units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageAndEdgeNavigationUsePhysicalMetrics()
    {
        var viewer = Create(new SizedChild(new(ContentWidth, ContentHeight)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.PageRight();
        viewer.PageDown();
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(AllocationWidth);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(AllocationHeight);
        viewer.ScrollToRightEnd();
        viewer.ScrollToBottom();
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(ScrollableWidth);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollableHeight);
        viewer.ScrollToLeftEnd();
        viewer.ScrollToTop();
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies computed metrics reject public writes and publish reactive updates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsAreReadOnlyAndReactive()
    {
        var viewer = Create(new SizedChild(new(ContentWidth, ContentHeight)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        var values = new List<object?>();
        using var observation = viewer.ObserveValue(ScrollViewer.VerticalOffsetProperty).Subscribe(new Observer<object?>(values.Add));
        viewer.ScrollToVerticalOffset(SmallContentSize);
        viewer.UpdateLayout();
        await Assert.That(values).IsEquivalentTo(ExpectedObservedOffsets);
        await Assert.That(() => viewer.SetValue(ScrollViewer.VerticalOffsetProperty, RejectedOffset)).Throws<InvalidOperationException>();
        await Assert.That(() => viewer.ClearValue(ScrollViewer.ExtentHeightProperty)).Throws<InvalidOperationException>();
        await Assert.That(viewer.VerticalOffset).IsEqualTo(SmallContentSize);
        await Assert.That(viewer.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies the viewer handles wheel input, as WPF does, also at the end of the content where it cannot scroll further.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelIsHandledAlsoAtTheBoundary()
    {
        var viewer = Create(new SizedChild(new(ContentWidth, ContentHeight)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        var parent = new ContentControl { Content = viewer };
        var bubbled = 0;
        parent.MouseWheel += (_, _) => bubbled++;
        viewer.DispatchMouseWheel(new(PointerPosition, PointerPosition), -WheelDelta);
        viewer.UpdateLayout();
        await Assert.That(viewer.VerticalOffset).IsGreaterThan(0);
        await Assert.That(bubbled).IsEqualTo(0);
        viewer.ScrollToBottom();
        viewer.UpdateLayout();
        viewer.DispatchMouseWheel(new(PointerPosition, PointerPosition), -WheelDelta);
        viewer.UpdateLayout();
        await Assert.That(bubbled).IsEqualTo(0);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollableHeight);
    }

    /// <summary>Verifies preview cancellation and horizontal wheel packet direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelHonorsPreviewAndHorizontalDirection()
    {
        var viewer = Create(new SizedChild(new(ContentWidth, ContentHeight)), ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden);
        viewer.DispatchMouseWheel(new(PointerPosition, PointerPosition), WheelDelta, true);
        viewer.UpdateLayout();
        await Assert.That(viewer.HorizontalOffset).IsGreaterThan(0);
        viewer.PreviewMouseWheel += static (_, args) => args.Handled = true;
        viewer.DispatchMouseWheel(new(PointerPosition, PointerPosition), -WheelDelta);
        viewer.UpdateLayout();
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
        Layout(viewer, new(AllocationWidth, AllocationHeight));
        return viewer;
    }

    /// <summary>Measures and arranges the supplied viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="size">The viewport allocation.</param>
    private static void Layout(ScrollViewer viewer, Size size)
    {
        viewer.Measure(size);
        viewer.Arrange(new(0, 0, size.Width, size.Height));
        viewer.UpdateLayout();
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
