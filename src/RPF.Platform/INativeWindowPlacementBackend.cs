// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for reading and changing the position of a top-level window.</summary>
/// <remarks>A platform whose compositor places windows itself, such as Wayland, does not implement this interface.</remarks>
internal interface INativeWindowPlacementBackend
{
    /// <summary>Reads the outer bounds of the window as they are when the window is neither minimized nor maximized.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="bounds">The bounds in logical screen units.</param>
    /// <returns>Whether the bounds are known.</returns>
    bool TryGetBounds(ulong handle, out NativeWindowBounds bounds);

    /// <summary>Moves the window without activating it.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="left">The left edge of the outer bounds in logical screen units.</param>
    /// <param name="top">The top edge of the outer bounds in logical screen units.</param>
    void SetPosition(ulong handle, double left, double top);

    /// <summary>Reads the work area of the monitor that holds the mouse pointer.</summary>
    /// <param name="handle">The native window identity, whose scale converts the work area to logical units.</param>
    /// <param name="workArea">The work area in logical screen units.</param>
    /// <returns>Whether the work area is known.</returns>
    bool TryGetPointerWorkArea(ulong handle, out Rect workArea);
}
