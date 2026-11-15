// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonTabsPanel.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Stacks the tabs of the ribbon on top of each other, each with the whole space of the panel; only the selected tab is visible.</summary>
public class RibbonTabsPanel : Panel, IScrollInfo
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

    /// <summary>Gets the width of the content.</summary>
    public double ExtentWidth => ScrollState.ExtentWidth;

    /// <summary>Gets the horizontal offset.</summary>
    public double HorizontalOffset => ScrollState.OffsetX;

    /// <summary>Gets the vertical offset of the content, which is none.</summary>
    public double VerticalOffset => 0.0;

    /// <summary>Gets the height of the visible part of the content, which is none.</summary>
    public double ViewportHeight => 0.0;

    /// <summary>Gets the width of the visible part of the content.</summary>
    public double ViewportWidth => ScrollState.ViewportWidth;

    /// <summary>Gets or sets the scroll viewer the panel scrolls for.</summary>
    public ScrollViewer ScrollOwner
    {
        get => ScrollState.ScrollOwner;
        set => ScrollState.ScrollOwner = value;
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

    /// <summary>Checks the offset a scroll viewer asks the panel to scroll to.</summary>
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

    /// <summary>Measures every tab with the available size.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The largest width and the largest height of the tabs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var children = InternalChildren;
        var returnSize = default(Size);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Measure(availableSize);
            var childSize = children[i].DesiredSize;
            returnSize = new(Math.Max(returnSize.Width, childSize.Width), Math.Max(returnSize.Height, childSize.Height));
        }

        return returnSize;
    }

    /// <summary>Arranges every tab over the whole panel.</summary>
    /// <param name="finalSize">The space the panel has.</param>
    /// <returns>The size the panel takes, which is all of the space it has.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        }

        return finalSize;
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
