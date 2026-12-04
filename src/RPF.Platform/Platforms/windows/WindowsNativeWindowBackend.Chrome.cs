// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Provides the chrome services of the Win32 backend.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeWindowChromeBackend
{
    /// <inheritdoc />
    public Thickness GetNonClientFrameBorder(ulong handle) => _windows.TryGetValue(handle, out var window) ? window.NonClientFrameBorder() : default;

    /// <inheritdoc />
    public ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden)
    {
        var window = WindowsWindow.Create(Encoding.UTF8.GetString(title), checked((int)width), checked((int)height), show: !hidden, owner: 0, chrome);
        try
        {
            var handle = _nextHandle++;
            _windows.Add(handle, window);
            return handle;
        }
        catch
        {
            window.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public void SetChrome(ulong handle, in NativeWindowChrome chrome)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return;
        }

        window.SetChrome(chrome);
    }
}
