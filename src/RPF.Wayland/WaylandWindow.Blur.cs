// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Asks the compositor to blur what is behind the window.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The blur of the surface, or null while the window has none.</summary>
    private KwinBlur? _blur;

    /// <summary>Gets a value indicating whether the compositor blurs what is behind the window.</summary>
    internal bool HasBlur => _blur is not null;

    /// <summary>Turns the blur behind the window on or off. The frames of the window get an alpha channel while the blur is on, because the compositor blurs only where they are not opaque.</summary>
    /// <param name="enabled">Whether to blur.</param>
    /// <returns>Whether the compositor took the request; false when the window is closed or the compositor has no blur protocol.</returns>
    internal bool SetBlur(bool enabled)
    {
        if (!IsOpen || _client.GetBlurManager() is not { } manager)
        {
            return false;
        }

        if (enabled == HasBlur)
        {
            return true;
        }

        if (enabled)
        {
            _blur = manager.Create(_surface);
            _blur.Commit();
        }
        else
        {
            manager.Unset(_surface);
            _blur?.Release();
            _blur = null;
        }

        // The buffers have another pixel format with and without alpha, so the next frame creates new ones.
        _framebuffer?.Dispose();
        _framebuffer = null;
        _surface.Commit();
        _client.Connection.Flush();
        return true;
    }
}
