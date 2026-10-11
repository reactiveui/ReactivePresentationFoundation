// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Linux;

/// <summary>Starts resizes of windows from their edges and corners through the compositor.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeWindowEdgeResizeBackend
{
    /// <summary>The resize_edge value for the top edge.</summary>
    private const uint EdgeTop = 1;

    /// <summary>The resize_edge value for the bottom edge.</summary>
    private const uint EdgeBottom = 2;

    /// <summary>The resize_edge value for the left edge.</summary>
    private const uint EdgeLeft = 4;

    /// <summary>The resize_edge value for the top left corner.</summary>
    private const uint EdgeTopLeft = 5;

    /// <summary>The resize_edge value for the bottom left corner.</summary>
    private const uint EdgeBottomLeft = 6;

    /// <summary>The resize_edge value for the right edge.</summary>
    private const uint EdgeRight = 8;

    /// <summary>The resize_edge value for the top right corner.</summary>
    private const uint EdgeTopRight = 9;

    /// <summary>The resize_edge value for the bottom right corner.</summary>
    private const uint EdgeBottomRight = 10;

    /// <inheritdoc />
    public bool BeginResize(ulong handle, ResizeGripDirection direction) =>
        _windows.TryGetValue(handle, out var window) && ToResizeEdge(direction) is var edge && edge != 0 && window.BeginResize(edge);

    /// <summary>Maps a resize direction to the resize_edge value of xdg_toplevel.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The edge value, or zero for no direction.</returns>
    internal static uint ToResizeEdge(ResizeGripDirection direction) => direction switch
    {
        ResizeGripDirection.Top => EdgeTop,
        ResizeGripDirection.Bottom => EdgeBottom,
        ResizeGripDirection.Left => EdgeLeft,
        ResizeGripDirection.TopLeft => EdgeTopLeft,
        ResizeGripDirection.BottomLeft => EdgeBottomLeft,
        ResizeGripDirection.Right => EdgeRight,
        ResizeGripDirection.TopRight => EdgeTopRight,
        ResizeGripDirection.BottomRight => EdgeBottomRight,
        _ => 0,
    };
}
