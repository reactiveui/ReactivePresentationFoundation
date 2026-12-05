// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace RPF.Platform.Linux;

/// <summary>Reports the outputs, the key repeat and the pointer of the compositor to the system parameters.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativePopupGeometryBackend
{
    /// <inheritdoc />
    public event EventHandler? MetricsChanged
    {
        add => Client().MetricsChanged += value;
        remove => Client().MetricsChanged -= value;
    }

    /// <inheritdoc />
    public IReadOnlyList<NativeScreen> GetScreens()
    {
        var screens = Client().GetScreens();
        var result = new NativeScreen[screens.Count];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = new(screens[index].X, screens[index].Y, screens[index].Width, screens[index].Height);
        }

        return result;
    }

    /// <inheritdoc />
    public bool TryGetMonitor(ulong handle, Rect area, out NativeMonitor monitor)
    {
        monitor = default;
        if (!_windows.ContainsKey(handle))
        {
            return false;
        }

        // The compositor reports the logical rectangle of each output, and no area that panels reserve, so the work area is the output.
        var screens = Client().GetScreens();
        var monitors = new NativeMonitor[screens.Count];
        for (var index = 0; index < monitors.Length; index++)
        {
            Rect bounds = new(screens[index].X, screens[index].Y, screens[index].Width, screens[index].Height);
            monitors[index] = new(bounds, bounds);
        }

        return NativeMonitorLookup.TryFind(monitors, area, out monitor);
    }

    /// <inheritdoc />
    public bool TryGetCursorSize(ulong handle, out Size size, out Point hotSpot)
    {
        // A Wayland client draws its own cursor image and cannot ask the compositor for the size of the one that is shown.
        size = default;
        hotSpot = default;
        return false;
    }

    /// <inheritdoc />
    public bool TryGetKeyRepeat(out int delayMilliseconds, out int ratePerSecond)
    {
        var client = Client();
        delayMilliseconds = client.RepeatDelay;
        ratePerSecond = client.RepeatRate;
        return client.HasKeyboard;
    }

    /// <inheritdoc />
    public bool TryGetPointerPresent(out bool present)
    {
        present = Client().HasPointer;
        return true;
    }
}
