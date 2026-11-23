// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Holds the scrolling state shared by the logical scrolling elements through composition.</summary>
internal sealed class ScrollMetrics
{
    /// <summary>The device-independent distance of one line step.</summary>
    internal const double LineDelta = 16;

    /// <summary>The rounding tolerance for offsets.</summary>
    internal const double Tolerance = 1.53e-06;

    /// <summary>Gets the device-independent distance of one mouse wheel step: the wheel scroll lines of the system, a line each.</summary>
    internal static double WheelDelta => SystemParameters.WheelScrollLines * LineDelta;

    /// <summary>Gets the number of items scrolled by one wheel step in item units: the wheel scroll lines of the system.</summary>
    internal static double WheelItems => SystemParameters.WheelScrollLines;

    /// <summary>Gets or sets whether the owner scrolls horizontally.</summary>
    internal bool CanHorizontallyScroll { get; set; }

    /// <summary>Gets or sets whether the owner scrolls vertically.</summary>
    internal bool CanVerticallyScroll { get; set; }

    /// <summary>Gets or sets the scroll viewer that owns the element.</summary>
    internal ScrollViewer? ScrollOwner { get; set; }

    /// <summary>Gets the extent of the content.</summary>
    internal Size Extent { get; private set; }

    /// <summary>Gets the size of the viewport.</summary>
    internal Size Viewport { get; private set; }

    /// <summary>Gets the offset of the viewport.</summary>
    internal Vector Offset { get; private set; }

    /// <summary>Computes the origin of a descendant in an ancestor's coordinates from arranged bounds.</summary>
    /// <param name="ancestor">The ancestor visual.</param>
    /// <param name="visual">The descendant visual.</param>
    /// <returns>The accumulated arranged offset.</returns>
    internal static Vector OffsetWithin(Visual ancestor, Visual visual)
    {
        var offset = default(Vector);
        for (var current = visual; current is not null && !ReferenceEquals(current, ancestor); current = current.ParentVisual)
        {
            offset += new Vector(current.Bounds.X, current.Bounds.Y);
        }

        return offset;
    }

    /// <summary>Limits an offset to the scrollable range.</summary>
    /// <param name="offset">The requested offset.</param>
    /// <param name="extent">The content length.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <returns>The coerced offset.</returns>
    internal static double CoerceOffset(double offset, double extent, double viewport) => Math.Max(0, Math.Min(offset, extent - viewport));

    /// <summary>Validates an externally supplied offset.</summary>
    /// <param name="offset">The requested offset.</param>
    /// <param name="parameterName">The name reported for an invalid value.</param>
    /// <returns>The nonnegative offset.</returns>
    internal static double ValidateInputOffset(double offset, string parameterName)
    {
        return double.IsNaN(offset) ? throw new ArgumentOutOfRangeException(parameterName) : Math.Max(0, offset);
    }

    /// <summary>Computes the offset that reveals an interval with the least movement.</summary>
    /// <param name="offset">The current offset.</param>
    /// <param name="start">The interval start in viewport coordinates.</param>
    /// <param name="end">The interval end in viewport coordinates.</param>
    /// <param name="viewport">The viewport length.</param>
    /// <returns>The new offset.</returns>
    internal static double ComputeMinimalOffset(double offset, double start, double end, double viewport)
    {
        var above = start < 0 && end < viewport;
        var below = end > viewport && start > 0;
        var larger = end - start > viewport;
        if ((above && !larger) || (below && larger))
        {
            return offset + start;
        }

        return above || below ? offset + end - viewport : offset;
    }

    /// <summary>Records new content and viewport sizes and coerces the stored offset.</summary>
    /// <param name="extent">The content size.</param>
    /// <param name="viewport">The viewport size.</param>
    /// <param name="coerceOffset">
    /// Whether to keep the offset inside the new range. A measure without a limit reports a viewport as large as the content, which
    /// is not the viewport the content will get, so the offset is left alone then.
    /// </param>
    /// <returns>Whether any published value changed.</returns>
    internal bool Update(Size extent, Size viewport, bool coerceOffset = true)
    {
        var offset = coerceOffset
            ? new Vector(CoerceOffset(Offset.X, extent.Width, viewport.Width), CoerceOffset(Offset.Y, extent.Height, viewport.Height))
            : Offset;
        var changed = extent != Extent || viewport != Viewport || offset != Offset;
        Extent = extent;
        Viewport = viewport;
        Offset = offset;
        return changed;
    }

    /// <summary>Stores a new horizontal offset.</summary>
    /// <param name="offset">The validated offset.</param>
    /// <returns>Whether the offset changed.</returns>
    internal bool SetHorizontal(double offset)
    {
        if (Math.Abs(Offset.X - offset) < Tolerance)
        {
            return false;
        }

        Offset = new(offset, Offset.Y);
        return true;
    }

    /// <summary>Stores a new vertical offset.</summary>
    /// <param name="offset">The validated offset.</param>
    /// <returns>Whether the offset changed.</returns>
    internal bool SetVertical(double offset)
    {
        if (Math.Abs(Offset.Y - offset) < Tolerance)
        {
            return false;
        }

        Offset = new(Offset.X, offset);
        return true;
    }
}
