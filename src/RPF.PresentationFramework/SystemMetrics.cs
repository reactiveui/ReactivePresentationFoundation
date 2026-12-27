// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Holds the metrics of the desktop that <see cref="SystemParameters"/> and <see cref="SystemFonts"/> expose. WPF reads Windows once and
/// again when Windows reports a changed setting; here each value comes from the source of a host or a test, otherwise from the source of
/// the running desktop, and is at most a second old. A change the platform reports reads everything again and returns what differs.
/// </summary>
internal static partial class SystemMetrics
{
    /// <summary>The number of metrics.</summary>
    private const int MetricCount = (int)SystemMetric.MenuHeight + 1;

    /// <summary>The number of fonts.</summary>
    private const int FontCount = (int)SystemFontRole.Icon + 1;

    /// <summary>The age in milliseconds after which a value is read again.</summary>
    private const long MaximumAge = 1000;

    /// <summary>Guards the state.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Serializes the refreshes, which the timer, the platform and a host can start at the same time.</summary>
    private static readonly Lock RefreshGate = new();

    /// <summary>The values as they were last read.</summary>
    private static readonly double[] Values = new double[MetricCount];

    /// <summary>Whether the source had the value when it was last read.</summary>
    private static readonly bool[] Present = new bool[MetricCount];

    /// <summary>The time each value was last read; zero before the first read and after the source changed.</summary>
    private static readonly long[] ReadAt = new long[MetricCount];

    /// <summary>The values a notification refresh last compared.</summary>
    private static readonly double[] Notified = new double[MetricCount];

    /// <summary>Whether the source had the value when a notification refresh last compared it.</summary>
    private static readonly bool[] NotifiedPresent = new bool[MetricCount];

    /// <summary>The fonts as they were last read.</summary>
    private static readonly SystemFontDescription[] Fonts = new SystemFontDescription[FontCount];

    /// <summary>Whether the source had the font when it was last read.</summary>
    private static readonly bool[] FontPresent = new bool[FontCount];

    /// <summary>The time each font was last read; zero before the first read and after the source changed.</summary>
    private static readonly long[] FontReadAt = new long[FontCount];

    /// <summary>The fonts a notification refresh last compared.</summary>
    private static readonly SystemFontDescription[] NotifiedFonts = new SystemFontDescription[FontCount];

    /// <summary>Whether the source had the font when a notification refresh last compared it.</summary>
    private static readonly bool[] NotifiedFontPresent = new bool[FontCount];

    /// <summary>The source a host or a test supplied; null to read the desktop.</summary>
    private static ISystemMetricsSource? _source;

    /// <summary>The source of the running desktop, once it was needed.</summary>
    private static ISystemMetricsSource? _desktop;

    /// <summary>Whether a notification refresh has compared the values once, which gives later refreshes something to differ from.</summary>
    private static bool _hasBaseline;

    /// <summary>The number of refreshes that found a font changed.</summary>
    private static int _fontVersion;

    /// <summary>Gets or sets the source that replaces the one of the running desktop.</summary>
    internal static ISystemMetricsSource? Source
    {
        get
        {
            lock (Gate)
            {
                return _source;
            }
        }

        set
        {
            lock (Gate)
            {
                _source = value;
                Array.Clear(ReadAt);
                Array.Clear(FontReadAt);
            }
        }
    }

    /// <summary>Gets the source of the running desktop.</summary>
    internal static ISystemMetricsSource Desktop
    {
        get
        {
            lock (Gate)
            {
                return _desktop ??= CreateDesktopSource();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the settings have to be looked at regularly. On Windows the host reports a change of a setting through
    /// a window message, so nothing polls; where it cannot, and for a source a host or a test supplied, the settings are looked at once a second.
    /// </summary>
    internal static bool NeedsPolling => !OperatingSystem.IsWindows() || Source is not null;

    /// <summary>Gets the number of refreshes that found a font changed, which tells a consumer of the fonts to take them again.</summary>
    internal static int FontVersion
    {
        get
        {
            lock (Gate)
            {
                return _fontVersion;
            }
        }
    }

    /// <summary>Gets a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="fallback">The portable default, for a source without the metric.</param>
    /// <returns>The value of the source, or the default.</returns>
    internal static double Get(SystemMetric metric, double fallback) => TryGet(metric, out var value) ? value : fallback;

    /// <summary>Gets a metric that counts.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="fallback">The portable default, for a source without the metric.</param>
    /// <returns>The value of the source, or the default.</returns>
    internal static int GetInt32(SystemMetric metric, int fallback) => TryGet(metric, out var value) ? (int)Math.Round(value) : fallback;

    /// <summary>Gets a metric that is a switch.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="fallback">The portable default, for a source without the metric.</param>
    /// <returns>The value of the source, or the default.</returns>
    internal static bool GetBoolean(SystemMetric metric, bool fallback) => TryGet(metric, out var value) ? value != 0 : fallback;

    /// <summary>Reads the cached frame axes under one lock, falling back to normal lookups on expiry.</summary>
    /// <param name="includeCaption">Whether the top edge includes the title bar.</param>
    /// <param name="width">The portable side border width.</param>
    /// <param name="height">The portable top and bottom border height.</param>
    /// <param name="caption">The portable title bar height.</param>
    /// <returns>The thickness of the frame in logical units.</returns>
    internal static Thickness GetWindowFrame(bool includeCaption, double width, double height, double caption)
    {
        const int Side = (int)SystemMetric.ResizeFrameVerticalBorderWidth;
        const int Edge = (int)SystemMetric.ResizeFrameHorizontalBorderHeight;
        const int Title = (int)SystemMetric.WindowCaptionHeight;
        lock (Gate)
        {
            var now = Environment.TickCount64;
            if (IsCurrent(Side, now) && IsCurrent(Edge, now) && (!includeCaption || IsCurrent(Title, now)))
            {
                width = Present[Side] ? Values[Side] : width;
                height = Present[Edge] ? Values[Edge] : height;
                caption = Present[Title] ? Values[Title] : caption;
                return new(width, includeCaption ? height + caption : height, width, height);
            }
        }

        // A desktop provider may call back into the framework. Never query it under Gate.
        width = SystemParameters.ResizeFrameVerticalBorderWidth;
        height = SystemParameters.ResizeFrameHorizontalBorderHeight;
        return new(width, includeCaption ? height + SystemParameters.WindowCaptionHeight : height, width, height);
    }

    /// <summary>Gets a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when the source has the metric.</returns>
    internal static bool TryGet(SystemMetric metric, out double value)
    {
        var index = (int)metric;
        lock (Gate)
        {
            if (IsCurrent(index, Environment.TickCount64))
            {
                value = Values[index];
                return Present[index];
            }
        }

        var present = ReadMetric(metric, out value);
        lock (Gate)
        {
            Values[index] = value;
            Present[index] = present;
            ReadAt[index] = Math.Max(1, Environment.TickCount64);
        }

        return present;
    }

    /// <summary>Gets a font of the desktop as the source reported it, cached for a second.</summary>
    /// <param name="role">The font.</param>
    /// <param name="font">The font as the source reported it.</param>
    /// <returns>True when the source has the font.</returns>
    internal static bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
    {
        var index = (int)role;
        lock (Gate)
        {
            if (FontReadAt[index] != 0 && Environment.TickCount64 - FontReadAt[index] < MaximumAge)
            {
                font = Fonts[index];
                return FontPresent[index];
            }
        }

        var present = ReadFont(role, out font);
        lock (Gate)
        {
            Fonts[index] = font;
            FontPresent[index] = present;
            FontReadAt[index] = Math.Max(1, Environment.TickCount64);
        }

        return present;
    }

    /// <summary>Reads everything again and compares it with what the last refresh saw.</summary>
    /// <param name="changedNames">Receives the name of each <see cref="SystemParameters"/> property whose value differs, once.</param>
    /// <returns>True when a metric or a font differs; the first refresh only takes the values as its baseline.</returns>
    internal static bool Refresh(List<string> changedNames)
    {
        lock (RefreshGate)
        {
            return RefreshLocked(changedNames);
        }
    }

    /// <summary>Reads everything again and compares it with what the last refresh saw, while no other refresh runs.</summary>
    /// <param name="changedNames">Receives the name of each property whose value differs, once.</param>
    /// <returns>True when a metric or a font differs.</returns>
    private static bool RefreshLocked(List<string> changedNames)
    {
        var changed = false;
        var hadBaseline = _hasBaseline;
        for (var index = 0; index < MetricCount; index++)
        {
            var present = ReadMetric((SystemMetric)index, out var value);
            lock (Gate)
            {
                Values[index] = value;
                Present[index] = present;
                ReadAt[index] = Math.Max(1, Environment.TickCount64);
                var differs = hadBaseline && (present != NotifiedPresent[index] || (present && BitConverter.DoubleToInt64Bits(value) != BitConverter.DoubleToInt64Bits(Notified[index])));
                Notified[index] = value;
                NotifiedPresent[index] = present;
                if (differs)
                {
                    changed = true;
                    AddPropertyNames((SystemMetric)index, changedNames);
                }
            }
        }

        var fontsChanged = RefreshFonts(hadBaseline);
        changed |= fontsChanged;
        lock (Gate)
        {
            _hasBaseline = true;
            if (fontsChanged)
            {
                _fontVersion++;
            }
        }

        return changed;
    }

    /// <summary>Reads the fonts again and compares them with what the last refresh saw.</summary>
    /// <param name="hadBaseline">Whether an earlier refresh has compared the values.</param>
    /// <returns>True when a font differs.</returns>
    private static bool RefreshFonts(bool hadBaseline)
    {
        var changed = false;
        for (var index = 0; index < FontCount; index++)
        {
            var present = ReadFont((SystemFontRole)index, out var font);
            lock (Gate)
            {
                Fonts[index] = font;
                FontPresent[index] = present;
                FontReadAt[index] = Math.Max(1, Environment.TickCount64);
                changed |= hadBaseline && FontDiffers(index, present, in font);
                NotifiedFonts[index] = font;
                NotifiedFontPresent[index] = present;
            }
        }

        return changed;
    }

    /// <summary>Checks whether a font differs from the one a notification refresh last compared, in what a consumer of the font can see.</summary>
    /// <param name="index">The index of the font.</param>
    /// <param name="present">Whether the source has the font.</param>
    /// <param name="font">The font as the source reports it now.</param>
    /// <returns>True when the font appeared, vanished or resolves to another family, size, weight, style or decoration.</returns>
    private static bool FontDiffers(int index, bool present, in SystemFontDescription font)
    {
        if (present != NotifiedFontPresent[index])
        {
            return true;
        }

        return present && font != NotifiedFonts[index] && !ObservablyEqual(in NotifiedFonts[index], in font);
    }

    /// <summary>Checks the age of a cached metric while holding the metrics lock.</summary>
    /// <param name="index">The metric index.</param>
    /// <param name="now">The current tick count.</param>
    /// <returns>Whether the metric has a current answer, including a cached absence.</returns>
    private static bool IsCurrent(int index, long now) => ReadAt[index] != 0 && now - ReadAt[index] < MaximumAge;

    /// <summary>Reads a metric from the source in use.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when the source has the metric.</returns>
    private static bool ReadMetric(SystemMetric metric, out double value)
    {
        var source = CurrentSource();
        if (source.TryGetMetric(metric, out value) && double.IsFinite(value))
        {
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>Reads a font of the desktop now from the source of the host or the desktop.</summary>
    /// <param name="role">The font.</param>
    /// <param name="font">The font read from the source.</param>
    /// <returns>True when the source has the font.</returns>
    private static bool ReadFont(SystemFontRole role, out SystemFontDescription font)
    {
        var source = CurrentSource();
        if (source.TryGetFont(role, out font) && !string.IsNullOrWhiteSpace(font.Family) && double.IsFinite(font.Size) && font.Size > 0)
        {
            return true;
        }

        font = default;
        return false;
    }

    /// <summary>Gets the source in use.</summary>
    /// <returns>The source of the host or test, otherwise the one of the desktop.</returns>
    private static ISystemMetricsSource CurrentSource()
    {
        lock (Gate)
        {
            return _source ?? (_desktop ??= CreateDesktopSource());
        }
    }

    /// <summary>Creates the source of the running desktop.</summary>
    /// <returns>The source.</returns>
    private static ISystemMetricsSource CreateDesktopSource()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsMetricsSource();
        }

        return OperatingSystem.IsMacOS() ? new MacMetricsSource() : new LinuxMetricsSource(new LinuxDesktopSettings());
    }
}
