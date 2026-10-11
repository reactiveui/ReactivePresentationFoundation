// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Provides the hidden creation, position, show and icon services of the Cocoa backend.</summary>
internal sealed partial class MacNativeWindowBackend : IHiddenNativeWindowBackend, INativeWindowShowBackend, INativeWindowPlacementBackend, INativeWindowIconBackend,
    INativeWindowResizeBackend, INativePopupGeometryBackend
{
    /// <inheritdoc />
    public bool TryGetMonitor(ulong handle, Rect area, out NativeMonitor monitor)
    {
        monitor = default;
        return _windows.ContainsKey(handle) && NativeMonitorLookup.TryFind(MacWindow.GetMonitors(), area, out monitor);
    }

    /// <inheritdoc />
    public bool TryGetCursorSize(ulong handle, out Size size, out Point hotSpot)
    {
        size = default;
        hotSpot = default;
        return _windows.ContainsKey(handle) && MacWindow.TryGetCursorSize(out size, out hotSpot);
    }

    /// <inheritdoc />
    public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height)
    {
        var window = MacWindow.Create(Encoding.UTF8.GetString(title), checked((int)width), checked((int)height), show: false);
        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public int ShowPrepared(ulong handle) => ShowPrepared(handle, activate: true);

    /// <inheritdoc />
    public int ShowPrepared(ulong handle, bool activate)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        window.Show(activate);
        return 0;
    }

    /// <inheritdoc />
    public bool TryGetBounds(ulong handle, out NativeWindowBounds bounds)
    {
        bounds = default;
        return _windows.TryGetValue(handle, out var window) && window.TryGetBounds(out bounds);
    }

    /// <inheritdoc />
    public void SetPosition(ulong handle, double left, double top)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetPosition(left, top);
    }

    /// <inheritdoc />
    public bool TryGetPointerWorkArea(ulong handle, out Rect workArea)
    {
        workArea = Rect.Empty;
        return _windows.ContainsKey(handle) && MacWindow.TryGetPointerWorkArea(out workArea);
    }

    /// <inheritdoc />
    public void SetRequestedSize(ulong handle, double width, double height)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetRequestedSize(width, height);
    }

    /// <inheritdoc />
    public bool SetIcon(ulong handle, int width, int height, byte[]? bgra) => _windows.ContainsKey(handle) && MacWindow.SetApplicationIcon(width, height, bgra);
}
