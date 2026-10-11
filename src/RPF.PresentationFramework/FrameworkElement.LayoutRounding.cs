// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
namespace System.Windows;

/// <content>Layout rounding of the measure and arrange passes (MeasureCore and ArrangeCore with UseLayoutRounding).</content>
public partial class FrameworkElement
{
    /// <summary>Stores whether the last measure left the unclipped desired size to be derived from the desired size, as WPF does when nothing was clipped.</summary>
    private bool _unclippedDesiredSizeFollowsDesiredSize;

    /// <summary>Gets whether layout rounding applies to this element.</summary>
    internal override bool IsLayoutRoundingEnabled => UseLayoutRounding;

    /// <summary>Creates the rounder for this element's layout rounding setting and the DPI scale of its tree.</summary>
    /// <returns>A rounder that returns its input unchanged when layout rounding is off.</returns>
    internal LayoutRounder GetLayoutRounder()
    {
        var enabled = UseLayoutRounding;
        var dpi = enabled ? GetDpi() : default;
        return new(enabled, dpi.DpiScaleX, dpi.DpiScaleY);
    }

    /// <summary>Limits a dimension and records whether the limit applied.</summary>
    /// <param name="value">The dimension.</param>
    /// <param name="limit">The upper limit.</param>
    /// <param name="clipped">Set to true when the dimension exceeds the limit.</param>
    /// <returns>The limited dimension.</returns>
    private static double ClipDimension(double value, double limit, ref bool clipped)
    {
        if (value <= limit)
        {
            return value;
        }

        clipped = true;
        return limit;
    }

    /// <summary>Measures with layout rounding: the margins, the minimum and maximum, the available size and the desired size are rounded to device pixels.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <returns>The rounded desired size.</returns>
    private Size MeasureRoundedLayout(Size availableSize)
    {
        var rounder = GetLayoutRounder();
        var marginExtent = rounder.GetMarginExtent(Margin);
        GetEffectiveDimensionBounds(out var minimumWidth, out var maximumWidth, out var minimumHeight, out var maximumHeight);
        maximumWidth = rounder.RoundX(maximumWidth);
        maximumHeight = rounder.RoundY(maximumHeight);
        minimumWidth = rounder.RoundX(minimumWidth);
        minimumHeight = rounder.RoundY(minimumHeight);
        var availableWidth = Math.Max(availableSize.Width - marginExtent.X, 0);
        var availableHeight = Math.Max(availableSize.Height - marginExtent.Y, 0);
        var measured = MeasureCore(rounder.RoundSize(new(
            Math.Max(minimumWidth, Math.Min(availableWidth, maximumWidth)),
            Math.Max(minimumHeight, Math.Min(availableHeight, maximumHeight)))));
        var unclipped = new Size(Math.Max(measured.Width, minimumWidth), Math.Max(measured.Height, minimumHeight));

        // Starting from here the user-specified maximum clips the content, and the parent wins over the child.
        var clipped = false;
        var width = ClipDimension(unclipped.Width, maximumWidth, ref clipped) + marginExtent.X;
        var height = ClipDimension(unclipped.Height, maximumHeight, ref clipped) + marginExtent.Y;
        width = ClipDimension(width, availableSize.Width, ref clipped);
        height = ClipDimension(height, availableSize.Height, ref clipped);
        width = rounder.RoundX(width);
        height = rounder.RoundY(height);

        // The unclipped desired size can only be derived from the desired size later when nothing clipped it.
        _unclippedDesiredSize = unclipped;
        _unclippedDesiredSizeFollowsDesiredSize = !clipped && width >= 0 && height >= 0;
        return new(Math.Max(0, width), Math.Max(0, height));
    }

    /// <summary>Gets the size the element would need without clipping, as the arrange pass uses it.</summary>
    /// <param name="rounder">The rounder of this element.</param>
    /// <param name="margin">The element's margin.</param>
    /// <returns>The size stored by the measure pass, or with layout rounding the desired size minus the rounded margins when the measure clipped nothing.</returns>
    private Size GetArrangeUnclippedSize(LayoutRounder rounder, Thickness margin)
    {
        if (!rounder.IsEnabled || !_unclippedDesiredSizeFollowsDesiredSize)
        {
            return _unclippedDesiredSize;
        }

        var marginExtent = rounder.GetMarginExtent(margin);
        return new(Math.Max(0, DesiredSize.Width - marginExtent.X), Math.Max(0, DesiredSize.Height - marginExtent.Y));
    }
}
