// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland;

namespace RPF.Platform.Linux;

/// <summary>Maps the window of a <c>WS_CHILD</c> source to the subsurface that stands for it on Wayland.</summary>
internal static class WaylandChildSource
{
    /// <summary>Converts the position and size of a child window, which are device pixels of its parent, to the logical units of the parent surface.</summary>
    /// <param name="creation">The creation of the source window.</param>
    /// <param name="scale">The scale of the parent window.</param>
    /// <returns>The position, which is the origin when the parameters leave it to the system, and the size, which is at least one unit.</returns>
    internal static PopupBounds ToBounds(NativeHwndSourceCreation creation, double scale) => new(
        creation.X == NativeHwndSourceCreation.UseDefault ? 0 : WaylandSubsurfaceGeometry.ToSurface(creation.X, scale),
        creation.Y == NativeHwndSourceCreation.UseDefault ? 0 : WaylandSubsurfaceGeometry.ToSurface(creation.Y, scale),
        Math.Max(1, WaylandSubsurfaceGeometry.ToSurface(creation.Width, scale)),
        Math.Max(1, WaylandSubsurfaceGeometry.ToSurface(creation.Height, scale)));

    /// <summary>Finds the window whose surface a native parent handle names.</summary>
    /// <param name="windows">The open windows.</param>
    /// <param name="handle">The handle of the parent, which is the object id of the <c>wl_surface</c>.</param>
    /// <returns>The window; null when none has the surface.</returns>
    internal static WaylandWindow? FindBySurface(Dictionary<ulong, WaylandWindow>.ValueCollection windows, long handle)
    {
        if (handle is <= 0 or > uint.MaxValue)
        {
            return null;
        }

        foreach (var window in windows)
        {
            if (window.SurfaceId == (uint)handle)
            {
                return window;
            }
        }

        return null;
    }
}
