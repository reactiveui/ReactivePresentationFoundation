// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for the screen geometry a popup is placed against: the monitor of a rectangle and the size of the mouse cursor.</summary>
internal interface INativePopupGeometryBackend
{
    /// <summary>Finds the monitor that holds most of an area, or the nearest one.</summary>
    /// <param name="handle">The native window identity, whose scale converts between logical units and pixels.</param>
    /// <param name="area">The area in logical screen units.</param>
    /// <param name="monitor">The monitor in logical screen units.</param>
    /// <returns>Whether a monitor is known.</returns>
    bool TryGetMonitor(ulong handle, Rect area, out NativeMonitor monitor);

    /// <summary>Reads the size of the mouse cursor that is shown now.</summary>
    /// <param name="handle">The native window identity, whose scale converts pixels to logical units.</param>
    /// <param name="size">The size of the visible part of the cursor image in logical units; empty when no cursor is shown.</param>
    /// <param name="hotSpot">The position of the hot spot relative to the top left corner of that part.</param>
    /// <returns>Whether the platform reports the cursor.</returns>
    bool TryGetCursorSize(ulong handle, out Size size, out Point hotSpot);

    /// <summary>Reads the position of the mouse pointer.</summary>
    /// <param name="handle">The native window identity, whose scale converts pixels to logical units.</param>
    /// <param name="position">The position in logical screen units.</param>
    /// <returns>Whether the platform reports the pointer.</returns>
    bool TryGetPointerPosition(ulong handle, out Point position)
    {
        position = default;
        return false;
    }
}
