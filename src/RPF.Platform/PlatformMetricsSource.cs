// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>
/// Answers the screen metrics, the key repeat and the presence of the pointer from the display server of a backend, and leaves every other
/// metric and the fonts to the desktop. A display server such as Wayland shows an application neither a task bar nor a work area: the
/// work area is the screen.
/// </summary>
internal sealed class PlatformMetricsSource : ISystemMetricsSource
{
    /// <summary>The milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The slowest interval between key repeats, in milliseconds, that the keyboard speed setting of Windows can express.</summary>
    private const double SlowestRepeat = 400;

    /// <summary>The fastest interval between key repeats, in milliseconds, that the keyboard speed setting of Windows can express.</summary>
    private const double FastestRepeat = 33;

    /// <summary>The highest value of the keyboard speed setting of Windows.</summary>
    private const int MaximumSpeed = 31;

    /// <summary>The highest value of the keyboard delay setting of Windows.</summary>
    private const int MaximumDelay = 3;

    /// <summary>The step of the keyboard delay setting of Windows, in milliseconds.</summary>
    private const double DelayStep = 250;

    /// <summary>The backend that knows the display server.</summary>
    private readonly INativeMetricsBackend _backend;

    /// <summary>The source that answers what the backend does not.</summary>
    private readonly ISystemMetricsSource _desktop;

    /// <summary>Initializes a new instance of the <see cref="PlatformMetricsSource"/> class.</summary>
    /// <param name="backend">The backend that knows the display server.</param>
    /// <param name="desktop">The source that answers what the backend does not.</param>
    internal PlatformMetricsSource(INativeMetricsBackend backend, ISystemMetricsSource desktop)
    {
        _backend = backend;
        _desktop = desktop;
    }

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        if (metric <= SystemMetric.MaximizedPrimaryScreenHeight)
        {
            return TryGetScreenMetric(_backend.GetScreens(), metric, out value) || _desktop.TryGetMetric(metric, out value);
        }

        if (metric is SystemMetric.KeyboardDelay or SystemMetric.KeyboardSpeed && TryGetKeyRepeat(metric, out value))
        {
            return true;
        }

        if (metric == SystemMetric.IsMousePresent && _backend.TryGetPointerPresent(out var present))
        {
            value = present ? 1 : 0;
            return true;
        }

        return _desktop.TryGetMetric(metric, out value);
    }

    /// <inheritdoc/>
    public bool TryGetFont(SystemFontRole role, out SystemFontDescription font) => _desktop.TryGetFont(role, out font);

    /// <summary>Converts the delay before a key repeats to the keyboard delay setting of Windows.</summary>
    /// <param name="milliseconds">The delay.</param>
    /// <returns>0 for 250 ms up to 3 for 1000 ms.</returns>
    internal static int ToKeyboardDelay(double milliseconds) => Math.Clamp((int)Math.Round((milliseconds / DelayStep) - 1), 0, MaximumDelay);

    /// <summary>Converts the interval between key repeats to the keyboard speed setting of Windows.</summary>
    /// <param name="milliseconds">The interval.</param>
    /// <returns>0 for the slowest repeat up to 31 for the fastest.</returns>
    internal static int ToKeyboardSpeed(double milliseconds) =>
        Math.Clamp((int)Math.Round(MaximumSpeed - ((milliseconds - FastestRepeat) * MaximumSpeed / (SlowestRepeat - FastestRepeat))), 0, MaximumSpeed);

    /// <summary>Reads a screen metric from the screens of the display server.</summary>
    /// <param name="screens">The screens, the primary one first.</param>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value in logical units.</param>
    /// <returns>True when there is a screen and the metric is one of the screens.</returns>
    internal static bool TryGetScreenMetric(IReadOnlyList<NativeScreen> screens, SystemMetric metric, out double value)
    {
        value = 0;
        if (screens.Count == 0)
        {
            return false;
        }

        var primary = screens[0];
        var left = primary.X;
        var top = primary.Y;
        var right = primary.X + primary.Width;
        var bottom = primary.Y + primary.Height;
        for (var index = 1; index < screens.Count; index++)
        {
            left = Math.Min(left, screens[index].X);
            top = Math.Min(top, screens[index].Y);
            right = Math.Max(right, screens[index].X + screens[index].Width);
            bottom = Math.Max(bottom, screens[index].Y + screens[index].Height);
        }

        value = metric switch
        {
            SystemMetric.PrimaryScreenWidth or SystemMetric.WorkAreaWidth or SystemMetric.FullPrimaryScreenWidth or SystemMetric.MaximizedPrimaryScreenWidth => primary.Width,
            SystemMetric.PrimaryScreenHeight or SystemMetric.WorkAreaHeight or SystemMetric.FullPrimaryScreenHeight or SystemMetric.MaximizedPrimaryScreenHeight => primary.Height,
            SystemMetric.WorkAreaLeft => primary.X,
            SystemMetric.WorkAreaTop => primary.Y,
            SystemMetric.VirtualScreenLeft => left,
            SystemMetric.VirtualScreenTop => top,
            SystemMetric.VirtualScreenWidth => right - left,
            SystemMetric.VirtualScreenHeight => bottom - top,
            _ => double.NaN,
        };

        return !double.IsNaN(value);
    }

    /// <summary>Reads the key repeat of the seat.</summary>
    /// <param name="metric">The keyboard delay or the keyboard speed.</param>
    /// <param name="value">The setting of Windows.</param>
    /// <returns>True when the seat has a keyboard, and its repeat is on for the speed.</returns>
    private bool TryGetKeyRepeat(SystemMetric metric, out double value)
    {
        value = 0;
        if (!_backend.TryGetKeyRepeat(out var delay, out var rate))
        {
            return false;
        }

        if (metric == SystemMetric.KeyboardDelay)
        {
            value = ToKeyboardDelay(delay);
            return true;
        }

        if (rate <= 0)
        {
            return false;
        }

        value = ToKeyboardSpeed(MillisecondsPerSecond / rate);
        return true;
    }
}
