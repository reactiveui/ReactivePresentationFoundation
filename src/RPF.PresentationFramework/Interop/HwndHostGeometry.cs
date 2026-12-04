// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Interop;

/// <summary>Converts the rectangles of a hosted window between device independent units and device pixels.</summary>
internal static class HwndHostGeometry
{
    /// <summary>Converts a rectangle to device pixels, rounding each edge to the nearest pixel as WPF does for a hosted window.</summary>
    /// <param name="rect">The rectangle in device independent units.</param>
    /// <param name="scaleX">The horizontal scale.</param>
    /// <param name="scaleY">The vertical scale.</param>
    /// <returns>The rectangle in whole device pixels.</returns>
    internal static Rect ToDevice(Rect rect, double scaleX, double scaleY)
    {
        if (rect.IsEmpty)
        {
            return default;
        }

        var left = RoundEdge(rect.Left * scaleX);
        var top = RoundEdge(rect.Top * scaleY);
        var right = RoundEdge(rect.Right * scaleX);
        var bottom = RoundEdge(rect.Bottom * scaleY);
        return new(left, top, Math.Max(right - left, 0), Math.Max(bottom - top, 0));
    }

    /// <summary>Intersects two rectangles.</summary>
    /// <param name="first">The first rectangle.</param>
    /// <param name="second">The second rectangle.</param>
    /// <returns>The common part, or an empty rectangle of zero size when they do not overlap.</returns>
    internal static Rect Intersect(Rect first, Rect second)
    {
        var left = Math.Max(first.Left, second.Left);
        var top = Math.Max(first.Top, second.Top);
        var right = Math.Min(first.Right, second.Right);
        var bottom = Math.Min(first.Bottom, second.Bottom);
        return right > left && bottom > top ? new(left, top, right - left, bottom - top) : new(left, top, 0, 0);
    }

    /// <summary>Moves a rectangle so its origin is measured from the left top corner of another.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="origin">The rectangle whose left top corner becomes the origin.</param>
    /// <returns>The moved rectangle.</returns>
    internal static Rect RelativeTo(Rect rect, Rect origin) => new(rect.X - origin.X, rect.Y - origin.Y, rect.Width, rect.Height);

    /// <summary>Rounds a coordinate half away from zero.</summary>
    /// <param name="value">The coordinate.</param>
    /// <returns>The nearest whole pixel.</returns>
    private static double RoundEdge(double value) => Math.Round(value, MidpointRounding.AwayFromZero);
}
