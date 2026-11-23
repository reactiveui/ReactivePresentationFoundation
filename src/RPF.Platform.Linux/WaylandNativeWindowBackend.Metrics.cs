// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>Reports the outputs, the key repeat and the pointer of the compositor to the system parameters.</summary>
internal sealed partial class WaylandNativeWindowBackend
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
