// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Gives the toplevel its window icon.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The buffers of the icon that the compositor shows, or null when the window has none.</summary>
    private WaylandToplevelIcon? _icon;

    /// <summary>Shows an image as the icon of the window. A compositor without the xdg-toplevel-icon protocol leaves the icon unchanged.</summary>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels as blue, green, red and alpha bytes with straight alpha, or null to restore the icon that the compositor picks.</param>
    /// <returns>Whether the compositor shows the icon.</returns>
    internal bool SetIcon(int width, int height, byte[]? bgra)
    {
        if (_toplevel is null || !IsOpen || _client.GetToplevelIconManager() is not { } manager)
        {
            return false;
        }

        if (bgra is null)
        {
            manager.SetIcon(_toplevel, null);
            ReleaseIcon(null);
            _client.Connection.Flush();
            return true;
        }

        var sides = WaylandIconImage.ChooseSides(manager.IconSizes, width, height);
        var icon = new WaylandToplevelIcon(_client.Shm, manager, width, height, bgra, sides);

        // The compositor keeps what it needs once it has the icon, so the object is destroyed while the buffers stay until replaced.
        manager.SetIcon(_toplevel, icon.Icon);
        icon.Icon.Destroy();
        ReleaseIcon(icon);
        _client.Connection.Flush();
        return true;
    }

    /// <summary>Replaces the retained icon buffers and destroys the earlier ones.</summary>
    /// <param name="replacement">The new buffers, or null when the icon is removed.</param>
    private void ReleaseIcon(WaylandToplevelIcon? replacement)
    {
        var previous = _icon;
        _icon = replacement;
        previous?.Dispose();
    }
}
