// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Resolves physical content extents and viewport bounds.</summary>
public partial class ScrollViewer
{
    /// <summary>The width of each visible scrollbar gutter.</summary>
    private const double ScrollGutter = 12;

    /// <summary>The maximum number of cross-axis visibility passes.</summary>
    private const int VisibilityPasses = 4;

    /// <summary>The current viewport rectangle.</summary>
    private Rect _viewportBounds;

    /// <summary>Tracks whether the viewport can be arranged immediately after scrolling.</summary>
    private bool _hasViewport;

    /// <summary>The horizontal request awaiting the initial finite viewport.</summary>
    private double? _pendingHorizontalOffset;

    /// <summary>The vertical request awaiting the initial finite viewport.</summary>
    private double? _pendingVerticalOffset;

    /// <summary>Measures content with unrestricted scrolling axes.</summary>
    /// <param name="constraint">The available allocation.</param>
    /// <returns>The bounded desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is null)
        {
            return ResolveViewport(constraint, false);
        }

        // The template is measured again while the scroll bars its metrics ask for appear or go, which changes the room of the content.
        PrepareTemplateMeasure();
        var desired = base.MeasureOverride(constraint);
        for (var pass = 1; pass < TemplateMeasurePassLimit && SyncScrollInfo(); pass++)
        {
            desired = base.MeasureOverride(constraint);
        }

        return desired;
    }

    /// <summary>Arranges the clipped viewport and translated content.</summary>
    /// <param name="arrangeBounds">The assigned allocation.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            _ = base.ArrangeOverride(arrangeBounds);
            _ = SyncScrollInfo();
            return arrangeBounds;
        }

        _ = ResolveViewport(arrangeBounds, true);
        _hasViewport = double.IsFinite(ViewportWidth) && double.IsFinite(ViewportHeight);
        if (_hasViewport)
        {
            _pendingHorizontalOffset = null;
            _pendingVerticalOffset = null;
        }

        ArrangeViewport();

        return arrangeBounds;
    }

    /// <summary>Draws the composed subtree inside the viewport clip.</summary>
    /// <param name="drawingContext">The drawing drawingContext.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        drawingContext.PushClip(_viewportBounds);
        drawingContext.DrawVisual(_viewport);
        drawingContext.Pop();
        DrawScrollBars(drawingContext);
    }

    /// <summary>Subtracts padding and a visible gutter from one viewport dimension.</summary>
    /// <param name="length">The assigned length.</param>
    /// <param name="padding">The combined padding.</param>
    /// <param name="gutter">Whether the opposite gutter is visible.</param>
    /// <returns>The nonnegative viewport length.</returns>
    private static double ViewportLength(double length, double padding, bool gutter) => Math.Max(0, length - padding - (gutter ? ScrollGutter : 0));

    /// <summary>Chooses the content measurement constraint for one axis.</summary>
    /// <param name="viewport">The viewport length.</param>
    /// <param name="policy">The axis policy.</param>
    /// <returns>The content constraint.</returns>
    private static double MeasureLength(double viewport, ScrollBarVisibility policy) => policy == ScrollBarVisibility.Disabled ? viewport : double.PositiveInfinity;

    /// <summary>Resolves overflow while preserving gutters added during the current pass.</summary>
    /// <param name="visible">Whether the gutter is already visible.</param>
    /// <param name="policy">The axis policy.</param>
    /// <param name="extent">The content length.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <returns>Whether the gutter is needed.</returns>
    private static bool RequiresScrollBar(bool visible, ScrollBarVisibility policy, double extent, double viewport) => visible || (policy == ScrollBarVisibility.Auto && extent > viewport);

    /// <summary>Computes the maximum allowed offset for one axis.</summary>
    /// <param name="extent">The content length.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <param name="policy">The axis policy.</param>
    /// <returns>The maximum offset.</returns>
    private static double ScrollableLength(double extent, double viewport, ScrollBarVisibility policy) => policy == ScrollBarVisibility.Disabled ? 0 : Math.Max(0, extent - viewport);

    /// <summary>Resolves bounded scrollbar visibility and publishes layout metrics.</summary>
    /// <param name="size">The viewer allocation.</param>
    /// <param name="publishViewport">Whether to publish arranged metrics and offsets.</param>
    /// <returns>The desired viewer size.</returns>
    private Size ResolveViewport(Size size, bool publishViewport)
    {
        var horizontal = HorizontalScrollBarVisibility == ScrollBarVisibility.Visible;
        var vertical = VerticalScrollBarVisibility == ScrollBarVisibility.Visible;
        Rect viewport = default;
        for (var pass = 0; pass < VisibilityPasses; pass++)
        {
            var width = ViewportLength(size.Width, Padding.Left + Padding.Right, vertical);
            var height = ViewportLength(size.Height, Padding.Top + Padding.Bottom, horizontal);
            viewport = new(Padding.Left, Padding.Top, width, height);
            _presentation.Measure(new(
                MeasureLength(width, HorizontalScrollBarVisibility),
                MeasureLength(height, VerticalScrollBarVisibility)));
            var nextHorizontal = RequiresScrollBar(horizontal, HorizontalScrollBarVisibility, _presentation.DesiredSize.Width, width);
            var nextVertical = RequiresScrollBar(vertical, VerticalScrollBarVisibility, _presentation.DesiredSize.Height, height);
            if (nextHorizontal == horizontal && nextVertical == vertical)
            {
                break;
            }

            horizontal = nextHorizontal;
            vertical = nextVertical;
        }

        var desired = new Size(
            Math.Min(size.Width, _presentation.DesiredSize.Width + Padding.Left + Padding.Right + (vertical ? ScrollGutter : 0)),
            Math.Min(size.Height, _presentation.DesiredSize.Height + Padding.Top + Padding.Bottom + (horizontal ? ScrollGutter : 0)));
        if (!publishViewport)
        {
            return desired;
        }

        PublishViewport(viewport, horizontal, vertical);
        return desired;
    }

    /// <summary>Publishes arranged viewport metrics and clamps requested offsets.</summary>
    /// <param name="viewport">The resolved viewport rectangle.</param>
    /// <param name="horizontal">Whether the horizontal gutter is visible.</param>
    /// <param name="vertical">Whether the vertical gutter is visible.</param>
    private void PublishViewport(Rect viewport, bool horizontal, bool vertical)
    {
        _viewportBounds = viewport;
        SetValue(ExtentWidthPropertyKey, _presentation.DesiredSize.Width);
        SetValue(ExtentHeightPropertyKey, _presentation.DesiredSize.Height);
        SetValue(ViewportWidthPropertyKey, _viewportBounds.Width);
        SetValue(ViewportHeightPropertyKey, _viewportBounds.Height);
        SetValue(ScrollableWidthPropertyKey, ScrollableLength(ExtentWidth, ViewportWidth, HorizontalScrollBarVisibility));
        SetValue(ScrollableHeightPropertyKey, ScrollableLength(ExtentHeight, ViewportHeight, VerticalScrollBarVisibility));
        SetValue(ComputedHorizontalScrollBarVisibilityPropertyKey, horizontal ? Visibility.Visible : Visibility.Collapsed);
        SetValue(ComputedVerticalScrollBarVisibilityPropertyKey, vertical ? Visibility.Visible : Visibility.Collapsed);
        SetValue(HorizontalOffsetPropertyKey, Math.Clamp(_pendingHorizontalOffset ?? HorizontalOffset, 0, ScrollableWidth));
        SetValue(VerticalOffsetPropertyKey, Math.Clamp(_pendingVerticalOffset ?? VerticalOffset, 0, ScrollableHeight));
        NotifyScrollMetrics();
    }

    /// <summary>Positions the content subtree inside the viewport.</summary>
    private void ArrangeViewport()
    {
        _viewport.Arrange(_viewportBounds);
        _presentation.Arrange(new(-HorizontalOffset, -VerticalOffset, Math.Max(ViewportWidth, ExtentWidth), Math.Max(ViewportHeight, ExtentHeight)));
    }

    /// <summary>Provides an intermediate visual whose bounds exclude scrollbar gutters.</summary>
    private sealed class ViewportHost : FrameworkElement
    {
        /// <summary>Attaches the content presenter.</summary>
        /// <param name="content">The composed presenter.</param>
        internal void SetContent(UIElement content) => AttachVisual(content);
    }
}
