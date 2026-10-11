// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Provides the chrome services of the Cocoa backend.</summary>
internal sealed partial class MacNativeWindowBackend : INativeWindowChromeBackend
{
    /// <inheritdoc />
    public ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden)
    {
        var window = MacWindow.Create(Encoding.UTF8.GetString(title), checked((int)width), checked((int)height), show: !hidden, chrome);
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

        window.SetChrome(chrome);
    }
}
