// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Platform.Linux;

/// <summary>Maps the chrome of a window to the decoration, size and buffer requests of the compositor.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeWindowChromeBackend
{
    /// <inheritdoc />
    public ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden)
    {
        var window = WaylandWindow.Open(Client(), title, checked((int)width), checked((int)height), ToWaylandChrome(chrome));
        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public void SetChrome(ulong handle, in NativeWindowChrome chrome)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetChrome(ToWaylandChrome(chrome));
    }

    /// <summary>Maps the chrome of a window to what the compositor is asked for.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The Wayland chrome.</returns>
    internal static WaylandWindowChrome ToWaylandChrome(in NativeWindowChrome chrome) => new(
        chrome.Style != WindowStyle.None,
        chrome.ResizeMode is ResizeMode.NoResize or ResizeMode.CanMinimize,
        chrome.AllowsTransparency);
}
