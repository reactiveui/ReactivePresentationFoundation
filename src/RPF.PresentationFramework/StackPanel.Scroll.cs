// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Physical scrolling support for <see cref="StackPanel"/>.</summary>
public partial class StackPanel
{
    /// <summary>The scroll viewer that owns the panel.</summary>
    private ScrollViewer? _scrollOwner;

    /// <summary>Whether horizontal scrolling is enabled.</summary>
    private bool _canHorizontallyScroll;

    /// <summary>Whether vertical scrolling is enabled.</summary>
    private bool _canVerticallyScroll;

    /// <summary>The content extent.</summary>
    private Size _extent;

    /// <summary>The viewport size.</summary>
    private Size _viewport;

    /// <summary>The viewport offset.</summary>
    private Vector _offset;

    /// <summary>Gets or sets a value indicating whether the panel can scroll horizontally.</summary>
    [DefaultValue(false)]
    public bool CanHorizontallyScroll
    {
        get => _canHorizontallyScroll;
        set
        {
            if (_canHorizontallyScroll == value)
            {
                return;
            }

            _canHorizontallyScroll = value;
            InvalidateMeasure();
        }
    }

    /// <summary>Gets or sets a value indicating whether the panel can scroll vertically.</summary>
    [DefaultValue(false)]
    public bool CanVerticallyScroll
    {
        get => _canVerticallyScroll;
        set
        {
            if (_canVerticallyScroll == value)
            {
                return;
            }

            _canVerticallyScroll = value;
            InvalidateMeasure();
        }
    }

    /// <summary>Gets the height of the scrollable content.</summary>
    public double ExtentHeight => _extent.Height;

    /// <summary>Gets the width of the scrollable content.</summary>
    public double ExtentWidth => _extent.Width;

    /// <summary>Gets the horizontal offset of the viewport into the content.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double HorizontalOffset => _offset.X;

    /// <summary>Gets or sets the scroll viewer that owns the panel.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScrollViewer ScrollOwner { get => _scrollOwner!; set => _scrollOwner = value; }

    /// <summary>Gets the vertical offset of the viewport into the content.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double VerticalOffset => _offset.Y;

    /// <summary>Gets the height of the viewport.</summary>
    public double ViewportHeight => _viewport.Height;

    /// <summary>Gets the width of the viewport.</summary>
    public double ViewportWidth => _viewport.Width;

    /// <summary>Scrolls down by one line.</summary>
    public void LineDown() => SetVerticalOffset(VerticalOffset + ScrollMetrics.LineDelta);

    /// <summary>Scrolls left by one line.</summary>
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - ScrollMetrics.LineDelta);

    /// <summary>Scrolls right by one line.</summary>
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + ScrollMetrics.LineDelta);

    /// <summary>Scrolls up by one line.</summary>
    public void LineUp() => SetVerticalOffset(VerticalOffset - ScrollMetrics.LineDelta);

    /// <summary>Scrolls the viewport so that a rectangle of a visual is visible.</summary>
    /// <param name="visual">The visual that contains the rectangle.</param>
    /// <param name="rectangle">The rectangle, in the coordinates of the visual.</param>
    /// <returns>The rectangle that is visible after scrolling.</returns>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (visual is null || rectangle.IsEmpty || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        var origin = ScrollMetrics.OffsetWithin(this, visual);
        var target = new Rect(rectangle.X + origin.X + HorizontalOffset, rectangle.Y + origin.Y + VerticalOffset, rectangle.Width, rectangle.Height);
        SetHorizontalOffset(Reveal(HorizontalOffset, ViewportWidth, target.Left, target.Right));
        SetVerticalOffset(Reveal(VerticalOffset, ViewportHeight, target.Top, target.Bottom));
        return rectangle;
    }

    /// <summary>Scrolls down in response to a mouse wheel step.</summary>
    public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + ScrollMetrics.WheelDelta);

    /// <summary>Scrolls left in response to a mouse wheel step.</summary>
    public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - ScrollMetrics.WheelDelta);

    /// <summary>Scrolls right in response to a mouse wheel step.</summary>
    public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + ScrollMetrics.WheelDelta);

    /// <summary>Scrolls up in response to a mouse wheel step.</summary>
    public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - ScrollMetrics.WheelDelta);

    /// <summary>Scrolls down by one page.</summary>
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);

    /// <summary>Scrolls left by one page.</summary>
    public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);

    /// <summary>Scrolls right by one page.</summary>
    public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

    /// <summary>Scrolls up by one page.</summary>
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);

    /// <summary>Sets the horizontal offset of the viewport.</summary>
    /// <param name="offset">The new horizontal offset.</param>
    public void SetHorizontalOffset(double offset)
    {
        var clamped = ClampOffset(offset, ExtentWidth, ViewportWidth);
        if (Math.Abs(clamped - _offset.X) < ScrollMetrics.Tolerance)
        {
            return;
        }

        _offset.X = clamped;
        InvalidateArrange();
        _scrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Sets the vertical offset of the viewport.</summary>
    /// <param name="offset">The new vertical offset.</param>
    public void SetVerticalOffset(double offset)
    {
        var clamped = ClampOffset(offset, ExtentHeight, ViewportHeight);
        if (Math.Abs(clamped - _offset.Y) < ScrollMetrics.Tolerance)
        {
            return;
        }

        _offset.Y = clamped;
        InvalidateArrange();
        _scrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>Clamps an offset to the scrollable range.</summary>
    /// <param name="offset">The requested offset.</param>
    /// <param name="extent">The content length.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <returns>The clamped offset.</returns>
    private static double ClampOffset(double offset, double extent, double viewport)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        return Math.Clamp(offset, 0, Math.Max(0, extent - viewport));
    }

    /// <summary>Computes the offset that brings a range into view.</summary>
    /// <param name="offset">The current offset.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <param name="start">The range start in content coordinates.</param>
    /// <param name="end">The range end in content coordinates.</param>
    /// <returns>The new offset.</returns>
    private static double Reveal(double offset, double viewport, double start, double end)
    {
        if (start >= offset && end <= offset + viewport)
        {
            return offset;
        }

        return start < offset || end - start > viewport ? start : end - viewport;
    }

    /// <summary>Publishes the extent and viewport after a measure pass.</summary>
    /// <param name="desired">The size of the stacked content.</param>
    /// <param name="available">The size offered by the owner.</param>
    /// <returns>The size the panel requests.</returns>
    private Size UpdateScrollData(Size desired, Size available)
    {
        var viewport = new Size(
            double.IsInfinity(available.Width) ? desired.Width : available.Width,
            double.IsInfinity(available.Height) ? desired.Height : available.Height);
        var changed = viewport != _viewport || desired != _extent;
        _viewport = viewport;
        _extent = desired;
        _offset = new(ClampOffset(_offset.X, desired.Width, viewport.Width), ClampOffset(_offset.Y, desired.Height, viewport.Height));
        if (changed)
        {
            _scrollOwner?.InvalidateScrollInfo();
        }

        return new(Math.Min(desired.Width, viewport.Width), Math.Min(desired.Height, viewport.Height));
    }
}
