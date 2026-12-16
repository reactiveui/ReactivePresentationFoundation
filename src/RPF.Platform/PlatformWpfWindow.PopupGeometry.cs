// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Reports the monitor of a rectangle and the size of the mouse cursor to the popups of the framework.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <inheritdoc />
    bool IPopupWindowHost.TryGetMonitor(Rect area, out Rect monitor, out Rect workArea)
    {
        VerifyAccess();
        monitor = default;
        workArea = default;

        // Where the compositor places popups, the rectangle is relative to the owner and says nothing about a monitor.
        if (!HasNativeWindow || CoordinateSpace == PopupCoordinateSpace.OwnerClient || _backend is not INativePopupGeometryBackend geometry
            || !geometry.TryGetMonitor(_handle, area, out var found))
        {
            return false;
        }

        monitor = found.Bounds;
        workArea = found.WorkArea;
        return true;
    }

    /// <inheritdoc />
    bool IPopupWindowHost.TryGetCursorSize(out Size size, out Point hotSpot)
    {
        VerifyAccess();
        size = default;
        hotSpot = default;
        return HasNativeWindow && _backend is INativePopupGeometryBackend geometry && geometry.TryGetCursorSize(_handle, out size, out hotSpot);
    }

    /// <inheritdoc />
    bool IPopupWindowHost.TryGetPointerPosition(out Point position)
    {
        VerifyAccess();
        position = default;
        return HasNativeWindow && _backend is INativePopupGeometryBackend geometry && geometry.TryGetPointerPosition(_handle, out position);
    }
}
