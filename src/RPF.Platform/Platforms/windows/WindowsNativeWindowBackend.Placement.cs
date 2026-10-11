// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Provides the position, show and icon services of the Win32 backend.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeWindowPlacementBackend, INativeWindowShowBackend, INativeWindowIconBackend, INativePopupGeometryBackend
{
    /// <inheritdoc />
    public bool TryGetMonitor(ulong handle, Rect area, out NativeMonitor monitor)
    {
        monitor = default;
        return _windows.TryGetValue(handle, out var window) && window.IsOpen && window.TryGetMonitor(area, out monitor);
    }

    /// <inheritdoc />
    public bool TryGetCursorSize(ulong handle, out Size size, out Point hotSpot)
    {
        size = default;
        hotSpot = default;

        // Genuine WPF 11 on Windows 11 places a popup at the mouse 17 pixels below the pointer for every cursor (arrow and busy cursors compared),
        // which is the sixteen units that popups assume without a report, so the measured image is not reported here.
        return false;
    }

    /// <inheritdoc />
    public bool TryGetPointerPosition(ulong handle, out Point position)
    {
        position = default;
        return _windows.TryGetValue(handle, out var window) && window.IsOpen && window.TryGetPointerPosition(out position);
    }

    /// <inheritdoc />
    public bool TryGetBounds(ulong handle, out NativeWindowBounds bounds)
    {
        bounds = default;
        return _windows.TryGetValue(handle, out var window) && window.IsOpen && window.TryGetBounds(out bounds);
    }

    /// <inheritdoc />
    public void SetPosition(ulong handle, double left, double top)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return;
        }

        window.SetPosition(left, top);
    }

    /// <inheritdoc />
    public bool TryGetPointerWorkArea(ulong handle, out Rect workArea)
    {
        workArea = Rect.Empty;
        return _windows.TryGetValue(handle, out var window) && window.IsOpen && window.TryGetPointerWorkArea(out workArea);
    }

    /// <inheritdoc />
    public int ShowPrepared(ulong handle, bool activate)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen || window.Handle == 0)
        {
            return InvalidHandle;
        }

        window.Show(activate);
        return window.IsOpen && window.Handle != 0 ? 0 : InvalidHandle;
    }

    /// <inheritdoc />
    public bool SetIcon(ulong handle, int width, int height, byte[]? bgra) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen && window.SetIcon(width, height, bgra);
}
