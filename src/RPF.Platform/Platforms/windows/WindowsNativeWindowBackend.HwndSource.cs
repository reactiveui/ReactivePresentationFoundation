// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Provides the window source service of the Win32 backend: windows created from creation parameters whose window procedure offers every message to a hook.</summary>
internal sealed partial class WindowsNativeWindowBackend
{
    /// <inheritdoc />
    public bool SupportsWindowMessages => true;

    /// <inheritdoc />
    public ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook)
    {
        var window = WindowsWindow.CreateSource(creation, hook);
        var handle = _nextHandle++;
        _windows.Add(handle, window);
        return handle;
    }

    /// <inheritdoc />
    public nint GetNativeHandle(ulong identity) => GetWindowHandle(identity);

    /// <inheritdoc />
    public void SetMessageHook(ulong identity, INativeWindowMessageHook? hook)
    {
        if (_windows.TryGetValue(identity, out var window))
        {
            window.SetMessageHook(hook);
        }
    }

    /// <inheritdoc />
    public bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize) =>
        _windows.TryGetValue(identity, out var window) && window.IsOpen && window.Resize(pixelWidth, pixelHeight, isClientSize);
}
