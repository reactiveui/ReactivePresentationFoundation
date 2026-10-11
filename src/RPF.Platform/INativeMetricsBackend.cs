// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Reports the screens, the key repeat and the pointer of the display server, for the system parameters of a backend whose desktop settings do not know them.</summary>
internal interface INativeMetricsBackend
{
    /// <summary>Occurs when the display server reports a change to the screens, the key repeat or the devices; the event may come from any thread.</summary>
    event EventHandler? MetricsChanged;

    /// <summary>Gets the screens in logical units, the primary one first.</summary>
    /// <returns>The screens; empty when the display server has not told the size of any.</returns>
    IReadOnlyList<NativeScreen> GetScreens();

    /// <summary>Gets the key repeat the display server announced.</summary>
    /// <param name="delayMilliseconds">The time a key is held before it repeats.</param>
    /// <param name="ratePerSecond">The number of repeats per second; zero when the repeat is off.</param>
    /// <returns>True when a keyboard is present.</returns>
    bool TryGetKeyRepeat(out int delayMilliseconds, out int ratePerSecond);

    /// <summary>Gets whether the seat has a pointer.</summary>
    /// <param name="present">Whether it has one.</param>
    /// <returns>True when the display server tells.</returns>
    bool TryGetPointerPresent(out bool present);
}
