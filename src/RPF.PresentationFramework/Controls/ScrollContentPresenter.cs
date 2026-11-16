// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Presents the content of a scroll viewer and scrolls it by logical or physical offsets.</summary>
/// <remarks>
/// The presenter measures its content with unrestricted scrolling axes and shifts the arranged content by the current offsets.
/// When <see cref="CanContentScroll"/> is true and the content implements <see cref="IScrollInfo"/>, scrolling is delegated to it.
/// <see cref="ScrollViewer"/> does not yet read scroll information from its presenter, so offsets are driven through the
/// <see cref="IScrollInfo"/> members.
/// </remarks>
public sealed class ScrollContentPresenter : ContentPresenter, IScrollInfo
{
    /// <summary>Identifies the <see cref="CanContentScroll"/> dependency property.</summary>
    public static readonly DependencyProperty CanContentScrollProperty = ScrollViewer.CanContentScrollProperty.AddOwner(
        typeof(ScrollContentPresenter),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Holds the physical scrolling state.</summary>
    private readonly ScrollMetrics _metrics = new();

    /// <summary>Initializes a new instance of the <see cref="ScrollContentPresenter"/> class.</summary>
    public ScrollContentPresenter() => ClipToBounds = true;

    /// <summary>Gets the adorner layer that applies to the presented content.</summary>
    public System.Windows.Documents.AdornerLayer AdornerLayer => System.Windows.Documents.AdornerLayer.GetAdornerLayer(this);

    /// <summary>Gets or sets whether the content scrolls by logical units when it implements <see cref="IScrollInfo"/>.</summary>
    public bool CanContentScroll
    {
        get => (bool)GetValue(CanContentScrollProperty)!;
        set => SetValue(CanContentScrollProperty, value);
    }

    /// <inheritdoc/>
    public bool CanHorizontallyScroll
    {
        get => LogicalContent?.CanHorizontallyScroll ?? _metrics.CanHorizontallyScroll;
        set
        {
            if (LogicalContent is { } logical)
            {
                logical.CanHorizontallyScroll = value;
            }

            var changed = _metrics.CanHorizontallyScroll != value;
            _metrics.CanHorizontallyScroll = value;
            InvalidateIf(changed);
        }
    }

    /// <inheritdoc/>
    public bool CanVerticallyScroll
    {
        get => LogicalContent?.CanVerticallyScroll ?? _metrics.CanVerticallyScroll;
        set
        {
            if (LogicalContent is { } logical)
            {
                logical.CanVerticallyScroll = value;
            }

            var changed = _metrics.CanVerticallyScroll != value;
            _metrics.CanVerticallyScroll = value;
            InvalidateIf(changed);
        }
    }

    /// <inheritdoc/>
    public double ExtentWidth => LogicalContent?.ExtentWidth ?? _metrics.Extent.Width;

    /// <inheritdoc/>
    public double ExtentHeight => LogicalContent?.ExtentHeight ?? _metrics.Extent.Height;

    /// <inheritdoc/>
    public double ViewportWidth => LogicalContent?.ViewportWidth ?? _metrics.Viewport.Width;

    /// <inheritdoc/>
    public double ViewportHeight => LogicalContent?.ViewportHeight ?? _metrics.Viewport.Height;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double HorizontalOffset => LogicalContent?.HorizontalOffset ?? _metrics.Offset.X;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double VerticalOffset => LogicalContent?.VerticalOffset ?? _metrics.Offset.Y;

    /// <inheritdoc/>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScrollViewer ScrollOwner
    {
        get => _metrics.ScrollOwner!;
        set
        {
            _metrics.ScrollOwner = value;
            LogicalContent?.ScrollOwner = value;
        }
    }

    /// <summary>
    /// Gets the content that scrolls itself, or null when physical scrolling applies. As in WPF, that is the content itself or,
    /// when the content is an items presenter, the panel that hosts the items.
    /// </summary>
    private IScrollInfo? LogicalContent => CanContentScroll ? Content as IScrollInfo ?? FindItemsHost(Content as ItemsPresenter) : null;

    /// <inheritdoc/>
    public void LineUp() => Scroll(static scroll => scroll.LineUp(), 0, -ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineDown() => Scroll(static scroll => scroll.LineDown(), 0, ScrollMetrics.LineDelta);

    /// <inheritdoc/>
    public void LineLeft() => Scroll(static scroll => scroll.LineLeft(), -ScrollMetrics.LineDelta, 0);

    /// <inheritdoc/>
    public void LineRight() => Scroll(static scroll => scroll.LineRight(), ScrollMetrics.LineDelta, 0);

    /// <inheritdoc/>
    public void PageUp() => Scroll(static scroll => scroll.PageUp(), 0, -ViewportHeight);

    /// <inheritdoc/>
    public void PageDown() => Scroll(static scroll => scroll.PageDown(), 0, ViewportHeight);

    /// <inheritdoc/>
    public void PageLeft() => Scroll(static scroll => scroll.PageLeft(), -ViewportWidth, 0);

    /// <inheritdoc/>
    public void PageRight() => Scroll(static scroll => scroll.PageRight(), ViewportWidth, 0);

    /// <inheritdoc/>
    public void MouseWheelUp() => Scroll(static scroll => scroll.MouseWheelUp(), 0, -ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void MouseWheelDown() => Scroll(static scroll => scroll.MouseWheelDown(), 0, ScrollMetrics.WheelDelta);

    /// <inheritdoc/>
    public void MouseWheelLeft() => Scroll(static scroll => scroll.MouseWheelLeft(), -ScrollMetrics.WheelDelta, 0);

    /// <inheritdoc/>
    public void MouseWheelRight() => Scroll(static scroll => scroll.MouseWheelRight(), ScrollMetrics.WheelDelta, 0);

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset)
    {
        var validated = ScrollMetrics.ValidateInputOffset(offset, nameof(offset));
        if (LogicalContent is { } logical)
        {
            logical.SetHorizontalOffset(validated);
        }
        else if (_metrics.SetHorizontal(validated))
        {
            InvalidateArrange();
        }
    }

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        var validated = ScrollMetrics.ValidateInputOffset(offset, nameof(offset));
        if (LogicalContent is { } logical)
        {
            logical.SetVerticalOffset(validated);
        }
        else if (_metrics.SetVertical(validated))
        {
            InvalidateArrange();
        }
    }

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (LogicalContent is { } logical)
        {
            return logical.MakeVisible(visual, rectangle);
        }

        if (rectangle.IsEmpty || visual is null || ReferenceEquals(visual, this) || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        var viewport = _metrics.Viewport;
        var origin = ScrollMetrics.OffsetWithin(this, visual);
        var target = new Rect(rectangle.X + origin.X, rectangle.Y + origin.Y, rectangle.Width, rectangle.Height);
        var horizontal = _metrics.CanHorizontallyScroll
            ? ScrollMetrics.ComputeMinimalOffset(_metrics.Offset.X, target.Left, target.Right, viewport.Width)
            : _metrics.Offset.X;
        var vertical = _metrics.CanVerticallyScroll
            ? ScrollMetrics.ComputeMinimalOffset(_metrics.Offset.Y, target.Top, target.Bottom, viewport.Height)
            : _metrics.Offset.Y;
        var moved = new Vector(horizontal - _metrics.Offset.X, vertical - _metrics.Offset.Y);
        SetHorizontalOffset(horizontal);
        SetVerticalOffset(vertical);
        var visible = new Rect(target.X - moved.X, target.Y - moved.Y, target.Width, target.Height);
        return Rect.Intersect(visible, new(0, 0, viewport.Width, viewport.Height));
    }

    /// <summary>Measures the content, leaving scrollable axes unrestricted.</summary>
    /// <param name="availableSize">The space available to the presenter.</param>
    /// <returns>The size required by the content.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        // As in WPF, the presenter in the template of a scroll viewer is the one that scrolls its content.
        if (TemplatedParent is ScrollViewer owner && !ReferenceEquals(owner.ScrollInfo, this))
        {
            owner.AttachScrollInfo(this);
        }

        if (LogicalContent is { } logical)
        {
            logical.ScrollOwner = _metrics.ScrollOwner!;
            return base.MeasureControlContent(availableSize);
        }

        var content = base.MeasureControlContent(new(
            _metrics.CanHorizontallyScroll ? double.PositiveInfinity : availableSize.Width,
            _metrics.CanVerticallyScroll ? double.PositiveInfinity : availableSize.Height));
        var viewport = new Size(
            double.IsInfinity(availableSize.Width) ? content.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? content.Height : availableSize.Height);
        _ = _metrics.Update(content, viewport, !double.IsInfinity(availableSize.Width) && !double.IsInfinity(availableSize.Height));
        return new(Math.Min(content.Width, viewport.Width), Math.Min(content.Height, viewport.Height));
    }

    /// <summary>Arranges the content at least as large as its extent and shifts it by the scroll offsets.</summary>
    /// <param name="finalSize">The space assigned to the presenter.</param>
    /// <returns>The size used by the presenter.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (LogicalContent is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        _ = _metrics.Update(_metrics.Extent, finalSize);
        _ = base.ArrangeControlContent(new(Math.Max(finalSize.Width, _metrics.Extent.Width), Math.Max(finalSize.Height, _metrics.Extent.Height)));
        var offset = _metrics.Offset;
        var children = VisualChildren;
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is UIElement child)
            {
                child.Arrange(new(child.Bounds.X - offset.X, child.Bounds.Y - offset.Y, child.Bounds.Width, child.Bounds.Height));
            }
        }

        return finalSize;
    }

    /// <summary>Finds the panel that hosts the items of an items presenter, when that panel scrolls itself.</summary>
    /// <param name="presenter">The items presenter, or null.</param>
    /// <returns>The panel, or null.</returns>
    private static IScrollInfo? FindItemsHost(ItemsPresenter? presenter) =>
        presenter is not null && VisualTreeHelper.GetChildrenCount(presenter) > 0 ? VisualTreeHelper.GetChild(presenter, 0) as IScrollInfo : null;

    /// <summary>Performs a logical step on delegated content or a physical step on the presented content.</summary>
    /// <param name="logicalStep">The step to forward to delegated content.</param>
    /// <param name="deltaX">The horizontal physical distance.</param>
    /// <param name="deltaY">The vertical physical distance.</param>
    private void Scroll(Action<IScrollInfo> logicalStep, double deltaX, double deltaY)
    {
        if (LogicalContent is { } logical)
        {
            logicalStep(logical);
            return;
        }

        SetHorizontalOffset(_metrics.Offset.X + deltaX);
        SetVerticalOffset(_metrics.Offset.Y + deltaY);
    }

    /// <summary>Invalidates measure when a value changed.</summary>
    /// <param name="changed">Whether a value changed.</param>
    private void InvalidateIf(bool changed)
    {
        if (!changed)
        {
            return;
        }

        InvalidateMeasure();
    }
}
