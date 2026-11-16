// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>The measure and arrange of the complete layout box, including the margin, the size constraints and the layout transform.</content>
public partial class FrameworkElement
{
    /// <summary>Arranges the complete layout box.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    protected override void ArrangeLayoutCore(Rect finalRect)
    {
        if (_layoutTransformData is { } layoutTransform)
        {
            base.ArrangeLayoutCore(ArrangeTransformedLayout(finalRect, layoutTransform));
            return;
        }

        var margin = Margin;
        var rounder = GetLayoutRounder();
        var slot = GetLayoutClippingSize(finalRect.Size, rounder.GetMarginExtent(margin));
        if (rounder.IsEnabled || HasSizeConstraints() || IsLayoutSizeSmaller(slot, _unclippedDesiredSize))
        {
            base.ArrangeLayoutCore(ResolveConstrainedArrangeRect(finalRect, slot, margin));
        }
        else
        {
            _constraintLayoutClip = null;
            _needsLayoutClip = false;
            _arrangeMaximumSize = new(double.PositiveInfinity, double.PositiveInfinity);
            var contentSize = new Size(
                HorizontalAlignment == HorizontalAlignment.Stretch ? slot.Width : _unclippedDesiredSize.Width,
                VerticalAlignment == VerticalAlignment.Stretch ? slot.Height : _unclippedDesiredSize.Height);
            var offset = GetLayoutAlignmentOffset(slot, contentSize);
            base.ArrangeLayoutCore(new(finalRect.X + margin.Left + offset.X, finalRect.Y + margin.Top + offset.Y, contentSize.Width, contentSize.Height));
        }

        RecordRenderSizeClipping(slot);
    }

    /// <summary>Measures content and includes explicit dimensions and margins.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <returns>The desired layout size.</returns>
    protected override Size MeasureLayoutCore(Size availableSize)
    {
        _unclippedDesiredSizeFollowsDesiredSize = false;
        if (UpdateLayoutTransformData() is { } layoutTransform)
        {
            return MeasureTransformedLayout(availableSize, layoutTransform);
        }

        if (UseLayoutRounding)
        {
            return MeasureRoundedLayout(availableSize);
        }

        if (HasSizeConstraints())
        {
            return MeasureConstrainedLayout(availableSize);
        }

        var margin = Margin;
        var available = new Size(Math.Max(0, availableSize.Width - margin.Left - margin.Right), Math.Max(0, availableSize.Height - margin.Top - margin.Bottom));
        var desired = base.MeasureLayoutCore(available);
        _unclippedDesiredSize = desired;
        return new(
            Math.Max(0, Math.Min(availableSize.Width, desired.Width + margin.Left + margin.Right)),
            Math.Max(0, Math.Min(availableSize.Height, desired.Height + margin.Top + margin.Bottom)));
    }
}
