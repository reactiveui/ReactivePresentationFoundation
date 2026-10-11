// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <summary>Holds the corners and the center of a rectangle, the points that popup placement lines up.</summary>
/// <param name="TopLeft">The top left corner.</param>
/// <param name="TopRight">The top right corner.</param>
/// <param name="BottomLeft">The bottom left corner.</param>
/// <param name="BottomRight">The bottom right corner.</param>
/// <param name="Center">The center.</param>
internal readonly record struct PopupInterestPoints(Point TopLeft, Point TopRight, Point BottomLeft, Point BottomRight, Point Center)
{
    /// <summary>The factor that takes half of a length.</summary>
    private const double Half = 0.5;

    /// <summary>Takes the points of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The five points.</returns>
    internal static PopupInterestPoints FromRect(Rect rect) =>
        new(rect.TopLeft, rect.TopRight, rect.BottomLeft, rect.BottomRight, new(rect.Left + (rect.Width * Half), rect.Top + (rect.Height * Half)));

    /// <summary>Gets one of the points.</summary>
    /// <param name="point">Which point.</param>
    /// <returns>The point.</returns>
    internal Point Get(PopupInterestPoint point) => point switch
    {
        PopupInterestPoint.TopLeft => TopLeft,
        PopupInterestPoint.TopRight => TopRight,
        PopupInterestPoint.BottomLeft => BottomLeft,
        PopupInterestPoint.BottomRight => BottomRight,
        _ => Center,
    };

    /// <summary>Exchanges the left and the right points, as for a rectangle that is read in the other flow direction.</summary>
    /// <returns>The points with left and right exchanged.</returns>
    internal PopupInterestPoints SwapSides() => this with { TopLeft = TopRight, TopRight = TopLeft, BottomLeft = BottomRight, BottomRight = BottomLeft };

    /// <summary>Maps every point through a transform, then moves it.</summary>
    /// <param name="transform">The transform; a point it cannot map stays where it is.</param>
    /// <param name="offset">The displacement applied after the transform.</param>
    /// <returns>The mapped points.</returns>
    internal PopupInterestPoints Map(GeneralTransform transform, Vector offset) => new(
        Map(transform, TopLeft) + offset,
        Map(transform, TopRight) + offset,
        Map(transform, BottomLeft) + offset,
        Map(transform, BottomRight) + offset,
        Map(transform, Center) + offset);

    /// <summary>Gets the smallest rectangle that holds every point.</summary>
    /// <returns>The bounding rectangle.</returns>
    internal Rect GetBounds()
    {
        var left = Math.Min(Math.Min(TopLeft.X, TopRight.X), Math.Min(Math.Min(BottomLeft.X, BottomRight.X), Center.X));
        var right = Math.Max(Math.Max(TopLeft.X, TopRight.X), Math.Max(Math.Max(BottomLeft.X, BottomRight.X), Center.X));
        var top = Math.Min(Math.Min(TopLeft.Y, TopRight.Y), Math.Min(Math.Min(BottomLeft.Y, BottomRight.Y), Center.Y));
        var bottom = Math.Max(Math.Max(TopLeft.Y, TopRight.Y), Math.Max(Math.Max(BottomLeft.Y, BottomRight.Y), Center.Y));
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Maps a point through a transform.</summary>
    /// <param name="transform">The transform.</param>
    /// <param name="point">The point.</param>
    /// <returns>The mapped point, or the point itself when the transform cannot map it.</returns>
    private static Point Map(GeneralTransform transform, Point point) => transform.TryTransform(point, out var result) ? result : point;
}
