// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows a presentation host to report and change the position of its native window. This interface is an RPF addition to WPF.</summary>
public interface IWindowPlacementHost
{
    /// <summary>Reads the outer bounds the native window has when it is neither minimized nor maximized.</summary>
    /// <param name="bounds">The position and outer size in logical screen units.</param>
    /// <returns>Whether the host knows where the native window is. A host on a platform that cannot position windows returns false.</returns>
    bool TryGetNativeBounds(out Rect bounds);

    /// <summary>Moves the native window.</summary>
    /// <param name="left">The new left edge of the outer bounds in logical screen units.</param>
    /// <param name="top">The new top edge of the outer bounds in logical screen units.</param>
    void SetNativePosition(double left, double top);

    /// <summary>Reads the work area of the monitor that holds the native window.</summary>
    /// <param name="workArea">The work area in logical screen units.</param>
    /// <returns>Whether the host reports the work area.</returns>
    bool TryGetWorkArea(out Rect workArea);

    /// <summary>Reads the work area of the monitor that holds the mouse pointer.</summary>
    /// <param name="workArea">The work area in logical screen units.</param>
    /// <returns>Whether the host reports the work area.</returns>
    bool TryGetPointerWorkArea(out Rect workArea);

    /// <summary>Asks the native window to have a client area of the given size, whatever the size of its frame.</summary>
    /// <param name="width">The client width, or NaN to keep it.</param>
    /// <param name="height">The client height, or NaN to keep it.</param>
    void RequestNativeClientSize(double width, double height);
}
