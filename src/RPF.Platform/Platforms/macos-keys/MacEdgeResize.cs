// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>Computes the frame of a window while the user drags one of its edges or corners. AppKit has no call that starts such a resize, so the host follows the pointer itself.</summary>
internal static class MacEdgeResize
{
    /// <summary>Moves the grabbed edges of a frame by the movement of the pointer.</summary>
    /// <param name="start">The frame when the drag began.</param>
    /// <param name="deltaX">The horizontal movement of the pointer since then, positive to the right.</param>
    /// <param name="deltaY">The vertical movement of the pointer since then, positive upward as in Cocoa.</param>
    /// <param name="direction">The edge or corner that was grabbed.</param>
    /// <param name="limits">The smallest and the largest size of the window.</param>
    /// <returns>The new frame; the edge opposite to the grabbed one does not move, also when a limit stops the size.</returns>
    internal static MacFrame Resize(in MacFrame start, double deltaX, double deltaY, ResizeGripDirection direction, in MacSizeLimits limits)
    {
        var width = start.Width;
        var x = start.X;
        if (IsRight(direction))
        {
            width = limits.ConstrainWidth(start.Width + deltaX);
        }
        else if (IsLeft(direction))
        {
            width = limits.ConstrainWidth(start.Width - deltaX);
            x = start.X + start.Width - width;
        }

        var height = start.Height;
        var y = start.Y;
        if (IsTop(direction))
        {
            height = limits.ConstrainHeight(start.Height + deltaY);
        }
        else if (IsBottom(direction))
        {
            height = limits.ConstrainHeight(start.Height - deltaY);
            y = start.Y + start.Height - height;
        }

        return new(x, y, width, height);
    }

    /// <summary>Tells whether a direction grabs the left edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the left edge moves.</returns>
    private static bool IsLeft(ResizeGripDirection direction) =>
        direction is ResizeGripDirection.Left or ResizeGripDirection.TopLeft or ResizeGripDirection.BottomLeft;

    /// <summary>Tells whether a direction grabs the right edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the right edge moves.</returns>
    private static bool IsRight(ResizeGripDirection direction) =>
        direction is ResizeGripDirection.Right or ResizeGripDirection.TopRight or ResizeGripDirection.BottomRight;

    /// <summary>Tells whether a direction grabs the top edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the top edge moves.</returns>
    private static bool IsTop(ResizeGripDirection direction) =>
        direction is ResizeGripDirection.Top or ResizeGripDirection.TopLeft or ResizeGripDirection.TopRight;

    /// <summary>Tells whether a direction grabs the bottom edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the bottom edge moves.</returns>
    private static bool IsBottom(ResizeGripDirection direction) =>
        direction is ResizeGripDirection.Bottom or ResizeGripDirection.BottomLeft or ResizeGripDirection.BottomRight;
}
