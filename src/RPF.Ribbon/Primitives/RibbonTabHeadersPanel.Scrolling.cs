// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonTabHeadersPanel.cs.
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <content>The horizontal scrolling of the tab headers, which is the only scrolling the panel supports.</content>
public partial class RibbonTabHeadersPanel
{
    /// <summary>The distance a line of scrolling moves by.</summary>
    private const double LineDelta = 16.0;

    /// <summary>The data of the scrolling; null while nothing scrolls.</summary>
    private ScrollData _scrollData;

    /// <summary>Gets or sets a value indicating whether the content scrolls vertically, which it does not.</summary>
    public bool CanVerticallyScroll
    {
        get => false;
        set { }
    }

    /// <summary>Gets or sets a value indicating whether the content scrolls horizontally, which it does.</summary>
    public bool CanHorizontallyScroll
    {
        get => true;
        set { }
    }

    /// <summary>Gets the height of the content, which is none.</summary>
    public double ExtentHeight => 0.0;

    /// <summary>Gets the width of all the tab headers.</summary>
    public double ExtentWidth => ScrollState.ExtentWidth;

    /// <summary>Gets the horizontal offset of the tab headers.</summary>
    public double HorizontalOffset => ScrollState.OffsetX;

    /// <summary>Gets the vertical offset of the content, which is none.</summary>
    public double VerticalOffset => 0.0;

    /// <summary>Gets the height of the visible part of the content, which is none.</summary>
    public double ViewportHeight => 0.0;

    /// <summary>Gets the width of the visible part of the tab headers.</summary>
    public double ViewportWidth => ScrollState.ViewportWidth;

    /// <summary>Gets or sets the scroll viewer the panel scrolls for; the ribbon follows its scrolling.</summary>
    public ScrollViewer ScrollOwner
    {
        get => ScrollState.ScrollOwner;
        set
        {
            if (ReferenceEquals(ScrollState.ScrollOwner, value))
            {
                return;
            }

            Ribbon?.NotifyTabHeadersScrollOwnerChanged(ScrollState.ScrollOwner, value);
            ScrollState.ScrollOwner = value;
        }
    }

    /// <summary>Gets the data of the scrolling, creating it when the panel is scrolled for the first time.</summary>
    private ScrollData ScrollState => _scrollData ??= new();

    /// <summary>Scrolls to an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <exception cref="ArgumentOutOfRangeException">The offset is not a number.</exception>
    public void SetHorizontalOffset(double offset)
    {
        var newValue = ValidateInputOffset(offset, nameof(offset));
        if (DoubleUtil.AreClose(ScrollState.OffsetX, newValue))
        {
            return;
        }

        ScrollState.OffsetX = newValue;
        InvalidateMeasure();
    }

    /// <summary>Scrolls a line to the left.</summary>
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - LineDelta);

    /// <summary>Scrolls a line to the right.</summary>
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + LineDelta);

    /// <summary>Scrolls a descendant into view; only horizontal scrolling is supported.</summary>
    /// <param name="visual">The descendant.</param>
    /// <param name="rectangle">The part of the descendant to show.</param>
    /// <returns>The part of the rectangle that is visible, in the coordinate space of the viewport; an empty rectangle when the visual is not a descendant.</returns>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        // We can only work on visuals that are our children, and an empty rectangle has no size or position.
        if (rectangle.IsEmpty || visual is null || ReferenceEquals(visual, this) || !IsAncestorOf(visual))
        {
            return Rect.Empty;
        }

        // Compute the rectangle of the child relative to the origin of the panel.
        rectangle = visual.TransformToAncestor(this).TransformBounds(rectangle);
        var viewport = new Rect(HorizontalOffset, rectangle.Top, ViewportWidth, rectangle.Height);
        rectangle.X += viewport.X;
        var minX = ComputeScrollOffsetWithMinimalScroll(viewport.Left, viewport.Right, rectangle.Left, rectangle.Right);
        var originalOffset = ScrollState.OffsetX;
        SetHorizontalOffset(minX);
        if (!DoubleUtil.AreClose(originalOffset, ScrollState.OffsetX))
        {
            ScrollOwner?.InvalidateScrollInfo();
        }

        // Compute the visible rectangle of the child relative to the viewport.
        viewport.X = minX;
        rectangle.Intersect(viewport);
        rectangle.X -= viewport.X;
        return rectangle;
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void MouseWheelDown()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void MouseWheelLeft()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void MouseWheelRight()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void MouseWheelUp()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void LineDown()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void LineUp()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void PageDown()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void PageLeft()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void PageRight()
    {
    }

    /// <summary>Does nothing: only line left and line right scroll.</summary>
    public void PageUp()
    {
    }

    /// <summary>Does nothing: only horizontal scrolling is supported.</summary>
    /// <param name="offset">The offset, which is not looked at.</param>
    public void SetVerticalOffset(double offset)
    {
    }

    /// <summary>Returns an offset coerced into the range from none to the extent less the viewport.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="extent">The size of the content.</param>
    /// <param name="viewport">The size of the visible part.</param>
    /// <returns>The coerced offset.</returns>
    internal static double CoerceOffset(double offset, double extent, double viewport)
    {
        if (DoubleUtil.GreaterThan(offset, extent - viewport))
        {
            offset = extent - viewport;
        }

        return DoubleUtil.LessThan(offset, 0) ? 0 : offset;
    }

    /// <summary>Validates an offset the caller asks for.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="parameterName">The name of the parameter that held the offset.</param>
    /// <returns>The offset, not less than zero.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The offset is not a number.</exception>
    internal static double ValidateInputOffset(double offset, string parameterName)
    {
        if (double.IsNaN(offset))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

        return Math.Max(0.0, offset);
    }

    /// <summary>Computes the offset that scrolls a child into view with the least scrolling.</summary>
    /// <param name="topView">The start of the viewport.</param>
    /// <param name="bottomView">The end of the viewport.</param>
    /// <param name="topChild">The start of the child.</param>
    /// <param name="bottomChild">The end of the child.</param>
    /// <returns>The offset.</returns>
    internal static double ComputeScrollOffsetWithMinimalScroll(double topView, double bottomView, double topChild, double bottomChild)
    {
        // A child above the viewport scrolls to its top when it fits and to its bottom when it does not; a child below the viewport the other way around.
        // A child inside the viewport or spanning it does not scroll.
        var above = DoubleUtil.LessThan(topChild, topView) && DoubleUtil.LessThan(bottomChild, bottomView);
        var below = DoubleUtil.GreaterThan(bottomChild, bottomView) && DoubleUtil.GreaterThan(topChild, topView);
        var larger = (bottomChild - topChild) > (bottomView - topView);
        if ((above && !larger) || (below && larger))
        {
            return topChild;
        }

        return above || below ? bottomChild - (bottomView - topView) : topView;
    }

    /// <summary>
    /// Takes the viewport and the extent that were just computed, coerces the offset into the range they give, and tells the scroll viewer when
    /// any of them changed.
    /// </summary>
    /// <param name="viewportWidth">The width of the visible part.</param>
    /// <param name="extentWidth">The width of the content.</param>
    private void VerifyScrollData(double viewportWidth, double extentWidth)
    {
        if (double.IsInfinity(viewportWidth))
        {
            viewportWidth = extentWidth;
        }

        var state = ScrollState;
        var offsetX = CoerceOffset(state.OffsetX, extentWidth, viewportWidth);
        var valid = DoubleUtil.AreClose(viewportWidth, state.ViewportWidth)
            && DoubleUtil.AreClose(extentWidth, state.ExtentWidth)
            && DoubleUtil.AreClose(state.OffsetX, offsetX);
        state.ViewportWidth = viewportWidth;
        state.ExtentWidth = extentWidth;
        state.OffsetX = offsetX;
        if (valid)
        {
            return;
        }

        state.ScrollOwner?.InvalidateScrollInfo();
    }

    /// <summary>The data of the scrolling: it exists while a scroll viewer scrolls the panel.</summary>
    private sealed class ScrollData
    {
        /// <summary>Gets or sets the scroll viewer the panel scrolls for.</summary>
        public ScrollViewer ScrollOwner { get; set; }

        /// <summary>Gets or sets the horizontal offset.</summary>
        public double OffsetX { get; set; }

        /// <summary>Gets or sets the width of the visible part.</summary>
        public double ViewportWidth { get; set; }

        /// <summary>Gets or sets the width of the content.</summary>
        public double ExtentWidth { get; set; }
    }
}
