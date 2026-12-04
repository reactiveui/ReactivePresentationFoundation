// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_SetRoundingRegion, _CreateRoundRectRgn, _IsUniform).
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Plans the window region that gives a window with a <c>WindowChrome</c> its rounded corners, as <c>_SetRoundingRegion</c> of WPF does. Nothing here calls into the system.</summary>
internal static class WindowsRoundingRegion
{
    /// <summary>The most pieces a plan has: one for each corner.</summary>
    internal const int MaximumPieces = 4;

    /// <summary>The distance below which two corner radii are the same.</summary>
    private const double Closeness = 0.00001;

    /// <summary>The number to divide by to get the half of a length.</summary>
    private const double Half = 2;

    /// <summary>Plans the region of a window that is not maximized.</summary>
    /// <param name="width">The width of the window in device pixels.</param>
    /// <param name="height">The height of the window in device pixels.</param>
    /// <param name="radii">The corner radii in device-independent units.</param>
    /// <param name="scale">The device pixels per device-independent unit.</param>
    /// <param name="pieces">Receives the pieces, at least <see cref="MaximumPieces"/> of them.</param>
    /// <returns>The number of pieces: one when all corners are alike, else four whose union is the region.</returns>
    internal static int Plan(double width, double height, CornerRadius radii, double scale, Span<WindowRegionPiece> pieces)
    {
        var limit = Math.Min(width, height) / Half;
        var topLeft = Math.Min(radii.TopLeft * scale, limit);
        if (IsUniform(radii))
        {
            pieces[0] = Piece(0, 0, width, height, topLeft);
            return 1;
        }

        // Each corner gets a rectangle that reaches into the two adjacent quadrants by its radius, so no corner is etched into the middle of the window.
        var topRight = Math.Min(radii.TopRight * scale, limit);
        var bottomLeft = Math.Min(radii.BottomLeft * scale, limit);
        var bottomRight = Math.Min(radii.BottomRight * scale, limit);
        var halfWidth = width / Half;
        var halfHeight = height / Half;
        pieces[0] = Piece(0, 0, halfWidth + topLeft, halfHeight + topLeft, topLeft);
        pieces[1] = Piece(halfWidth - topRight, 0, width, halfHeight + topRight, topRight);
        pieces[2] = Piece(0, halfHeight - bottomLeft, halfWidth + bottomLeft, height, bottomLeft);
        pieces[3] = Piece(halfWidth - bottomRight, halfHeight - bottomRight, width, height, bottomRight);
        return MaximumPieces;
    }

    /// <summary>Plans the region of a maximized window: the work area of its monitor, so that the border the system removes does not overhang.</summary>
    /// <param name="work">The work area of the monitor in screen pixels.</param>
    /// <param name="left">The left edge of the window in screen pixels.</param>
    /// <param name="top">The top edge of the window in screen pixels.</param>
    /// <returns>The single rectangle, relative to the window.</returns>
    internal static WindowRegionPiece Maximized(NativeRect work, int left, int top) =>
        new(work.Left - left, work.Top - top, work.Right - left, work.Bottom - top, 0);

    /// <summary>Tells whether all four corners have the same radius.</summary>
    /// <param name="radii">The radii.</param>
    /// <returns>Whether they are alike.</returns>
    internal static bool IsUniform(CornerRadius radii) =>
        Close(radii.BottomLeft, radii.BottomRight) && Close(radii.TopLeft, radii.TopRight) && Close(radii.BottomLeft, radii.TopRight);

    /// <summary>Rounds a rectangle outwards, as <c>_CreateRoundRectRgn</c> does.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    /// <param name="radius">The corner radius in device pixels.</param>
    /// <returns>The piece; a rounded one has one more pixel on the bottom and the right edge.</returns>
    private static WindowRegionPiece Piece(double left, double top, double right, double bottom, double radius)
    {
        var first = (int)Math.Floor(left);
        var second = (int)Math.Floor(top);
        var third = (int)Math.Ceiling(right);
        var fourth = (int)Math.Ceiling(bottom);
        return Close(0, radius) ? new(first, second, third, fourth, 0) : new(first, second, third + 1, fourth + 1, (int)Math.Ceiling(radius));
    }

    /// <summary>Tells whether two lengths are the same.</summary>
    /// <param name="first">The first length.</param>
    /// <param name="second">The second length.</param>
    /// <returns>Whether they differ by less than a hundred thousandth.</returns>
    private static bool Close(double first, double second) => Math.Abs(first - second) < Closeness;
}
