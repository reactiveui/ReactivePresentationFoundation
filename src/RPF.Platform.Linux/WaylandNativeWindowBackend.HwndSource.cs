// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using RPF.Wayland;

namespace RPF.Platform.Linux;

/// <summary>
/// Provides the window source service of the Wayland backend: an xdg_toplevel for a top-level source. Wayland has no window messages, so message hooks are kept by the source and
/// never called. A window cannot choose its position on Wayland, so the position is ignored; WS_THICKFRAME decides whether the compositor may resize the window.
/// </summary>
internal sealed partial class WaylandNativeWindowBackend
{
    /// <inheritdoc />
    public bool SupportsWindowMessages => false;

    /// <inheritdoc />
    public ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook)
    {
        if (creation.IsChild)
        {
            // A subsurface needs the wl_subcompositor protocol, which the client does not bind yet.
            return 0;
        }

        var client = Client();
        var scale = Math.Max(client.OutputScale, 1);
        var width = Math.Max(1, creation.Width / scale);
        var height = Math.Max(1, creation.Height / scale);
        var window = WaylandWindow.Open(client, Encoding.UTF8.GetBytes(creation.Name ?? string.Empty), width, height);
        if (!creation.IsResizable)
        {
            window.SetSizeConstraints(width, height, width, height);
        }

        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public nint GetNativeHandle(ulong identity) => _windows.TryGetValue(identity, out var window) && window.IsOpen ? (nint)window.SurfaceId : 0;

    /// <inheritdoc />
    public void SetMessageHook(ulong identity, INativeWindowMessageHook? hook)
    {
    }

    /// <inheritdoc />
    public bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize)
    {
        if (!_windows.TryGetValue(identity, out var window) || !window.IsOpen)
        {
            return false;
        }

        var scale = Math.Max(window.ScaleFactor, 1);
        window.SetRequestedSize((double)pixelWidth / scale, (double)pixelHeight / scale);
        return true;
    }
}
