// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Provides the window source service of the Cocoa backend. Cocoa has no window messages, so message hooks are kept by the source and never called.</summary>
internal sealed partial class MacNativeWindowBackend : INativeHwndSourceBackend
{
    /// <inheritdoc />
    public bool SupportsWindowMessages => false;

    /// <inheritdoc />
    public ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook)
    {
        var window = MacWindow.CreateSource(creation);
        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public nint GetNativeHandle(ulong identity) => _windows.TryGetValue(identity, out var window) && window.IsOpen ? window.NativeHandle : 0;

    /// <inheritdoc />
    public void SetMessageHook(ulong identity, INativeWindowMessageHook? hook)
    {
    }

    /// <inheritdoc />
    public bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize) =>
        _windows.TryGetValue(identity, out var window) && window.IsOpen && window.ResizeSource(pixelWidth, pixelHeight, isClientSize);
}
