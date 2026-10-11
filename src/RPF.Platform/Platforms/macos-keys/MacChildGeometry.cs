// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>Converts the rectangles of a hosted child view from device pixels with the origin at the top left to Cocoa points with the origin at the bottom left.</summary>
internal static class MacChildGeometry
{
    /// <summary>Gets the frame of a child view inside its parent view.</summary>
    /// <param name="x">The left edge in device pixels.</param>
    /// <param name="y">The top edge in device pixels.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <param name="parentHeight">The height of the parent view in points.</param>
    /// <returns>The frame in points, with the origin at the bottom left corner of the parent.</returns>
    internal static MacFrame Frame(int x, int y, int width, int height, double scale, double parentHeight) =>
        new(x / scale, parentHeight - ((y + height) / scale), width / scale, height / scale);

    /// <summary>Gets the visible rectangle of a child view in the coordinates of the view.</summary>
    /// <param name="x">The left edge of the visible part, relative to the child, in device pixels.</param>
    /// <param name="y">The top edge of the visible part, relative to the child, in device pixels.</param>
    /// <param name="width">The width of the visible part in device pixels.</param>
    /// <param name="height">The height of the visible part in device pixels.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <param name="childHeight">The height of the child view in points.</param>
    /// <param name="flipped">Whether the child view measures y from the top.</param>
    /// <returns>The rectangle in points.</returns>
    internal static MacFrame Mask(int x, int y, int width, int height, double scale, double childHeight, bool flipped) =>
        new(x / scale, flipped ? y / scale : childHeight - ((y + height) / scale), width / scale, height / scale);

    /// <summary>Gets the size of a view in device pixels.</summary>
    /// <param name="points">The size in points.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <returns>The size rounded to whole pixels.</returns>
    internal static int Pixels(double points, double scale) => (int)Math.Round(points * scale, MidpointRounding.AwayFromZero);
}
