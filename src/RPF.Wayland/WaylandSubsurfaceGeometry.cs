// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Works out the position, crop and size of a subsurface that carries a hosted child, in surface units.</summary>
internal static class WaylandSubsurfaceGeometry
{
    /// <summary>The value that unsets a viewport source or destination.</summary>
    internal const int Unset = -1;

    /// <summary>Converts a length in device pixels to surface units.</summary>
    /// <param name="pixels">The length in device pixels.</param>
    /// <param name="scale">The device pixels of one surface unit.</param>
    /// <returns>The length in surface units, rounded to the nearest unit.</returns>
    internal static int ToSurface(int pixels, int scale) => ToSurface(pixels, (double)scale);

    /// <summary>Converts a length in device pixels to surface units at a fractional scale.</summary>
    /// <param name="pixels">The length in device pixels.</param>
    /// <param name="scale">The device pixels of one surface unit.</param>
    /// <returns>The length in surface units, rounded to the nearest unit.</returns>
    internal static int ToSurface(int pixels, double scale) => (int)Math.Round(pixels / Math.Max(scale, 1), MidpointRounding.AwayFromZero);

    /// <summary>Works out the viewport of a child that shows a part of its bounds.</summary>
    /// <param name="boundsWidth">The width of the bounds of the child in device pixels.</param>
    /// <param name="boundsHeight">The height of the bounds of the child in device pixels.</param>
    /// <param name="bufferWidth">The width of the buffer of the child in device pixels.</param>
    /// <param name="bufferHeight">The height of the buffer of the child in device pixels.</param>
    /// <param name="scale">The device pixels of one surface unit.</param>
    /// <param name="clip">The visible part relative to the bounds in device pixels, or null when all shows.</param>
    /// <returns>The viewport plan.</returns>
    internal static WaylandViewportPlan Plan(int boundsWidth, int boundsHeight, int bufferWidth, int bufferHeight, int scale, (int X, int Y, int Width, int Height)? clip) =>
        Plan(boundsWidth, boundsHeight, bufferWidth, bufferHeight, scale, scale, clip);

    /// <summary>Works out the viewport of a child that shows a part of its bounds, in a window that may render at a fractional scale.</summary>
    /// <param name="boundsWidth">The width of the bounds of the child in device pixels.</param>
    /// <param name="boundsHeight">The height of the bounds of the child in device pixels.</param>
    /// <param name="bufferWidth">The width of the buffer of the child in device pixels.</param>
    /// <param name="bufferHeight">The height of the buffer of the child in device pixels.</param>
    /// <param name="bufferScale">The buffer scale of the surface of the child, which is one while a viewport maps a fractional scale.</param>
    /// <param name="scale">The device pixels of one surface unit.</param>
    /// <param name="clip">The visible part relative to the bounds in device pixels, or null when all shows.</param>
    /// <returns>The viewport plan.</returns>
    internal static WaylandViewportPlan Plan(int boundsWidth, int boundsHeight, int bufferWidth, int bufferHeight, int bufferScale, double scale, (int X, int Y, int Width, int Height)? clip)
    {
        var width = Math.Max(boundsWidth, 1);
        var height = Math.Max(boundsHeight, 1);
        var part = clip ?? (0, 0, width, height);
        var ratioX = (double)bufferWidth / width;
        var ratioY = (double)bufferHeight / height;
        var surfaceScale = (double)Math.Max(bufferScale, 1);
        return new(
            part.X * ratioX / surfaceScale,
            part.Y * ratioY / surfaceScale,
            part.Width * ratioX / surfaceScale,
            part.Height * ratioY / surfaceScale,
            Math.Max(ToSurface(part.Width, scale), 1),
            Math.Max(ToSurface(part.Height, scale), 1),
            ToSurface(part.X, scale),
            ToSurface(part.Y, scale),
            clip is null && bufferWidth == boundsWidth && bufferHeight == boundsHeight && Math.Abs(scale - bufferScale) < double.Epsilon);
    }
}
