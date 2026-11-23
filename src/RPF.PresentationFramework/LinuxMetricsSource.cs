// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Reads the pointer, keyboard, animation and font settings of a Linux desktop from its settings: GSettings for GNOME, the configuration
/// files of KDE, and the settings file of GTK, in the order that suits the desktop. The screens and the pointer devices are the business of
/// the display server, which the platform host reports through its own source.
/// </summary>
internal sealed partial class LinuxMetricsSource : ISystemMetricsSource
{
    /// <summary>The schema of the interface settings of GNOME.</summary>
    private const string InterfaceSchema = "org.gnome.desktop.interface";

    /// <summary>The schema of the mouse settings of GNOME.</summary>
    private const string MouseSchema = "org.gnome.desktop.peripherals.mouse";

    /// <summary>The schema of the mouse settings the settings daemon of GNOME kept before the mouse schema had them.</summary>
    private const string DaemonMouseSchema = "org.gnome.settings-daemon.peripherals.mouse";

    /// <summary>The schema of the keyboard settings of GNOME.</summary>
    private const string KeyboardSchema = "org.gnome.desktop.peripherals.keyboard";

    /// <summary>The file with the general settings of KDE.</summary>
    private const string KdeGlobals = "kdeglobals";

    /// <summary>The file with the input settings of KDE.</summary>
    private const string KdeInput = "kcminputrc";

    /// <summary>The group of KDE settings that holds the behavior of the pointer and the animations.</summary>
    private const string KdeGroup = "KDE";

    /// <summary>The group of the input settings of KDE that holds the keyboard.</summary>
    private const string KdeKeyboardGroup = "Keyboard";

    /// <summary>The name of the setting of the drag threshold in the mouse schemas.</summary>
    private const string DragThresholdKey = "drag-threshold";

    /// <summary>The name of the setting of the double click interval in the mouse schemas.</summary>
    private const string DoubleClickKey = "double-click";

    /// <summary>The text of a switch that is on.</summary>
    private const string TrueText = "true";

    /// <summary>The text of a switch that is off.</summary>
    private const string FalseText = "false";

    /// <summary>The rectangle around the first click of a double click is twice the distance GTK counts as a double click.</summary>
    private const double DistanceToSize = 2;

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

    /// <summary>The number of milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The settings of the desktop.</summary>
    private readonly ILinuxSettings _settings;

    /// <summary>Initializes a new instance of the <see cref="LinuxMetricsSource"/> class.</summary>
    /// <param name="settings">The settings of the desktop.</param>
    internal LinuxMetricsSource(ILinuxSettings settings) => _settings = settings;

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        // The animation switches are the last metrics of the enumeration.
        if (metric is >= SystemMetric.ClientAreaAnimation and <= SystemMetric.UIEffects)
        {
            return TryGetAnimationMetric(out value);
        }

        if (IsPointerMetric(metric))
        {
            return TryGetPointerMetric(metric, out value);
        }

        if (IsKeyboardMetric(metric))
        {
            return TryGetKeyboardMetric(metric, out value);
        }

        value = 0;
        return false;
    }

    /// <summary>Converts the delay before a key repeats to the keyboard delay setting of Windows.</summary>
    /// <param name="milliseconds">The delay.</param>
    /// <returns>0 for 250 ms up to 3 for 1000 ms.</returns>
    internal static int ToKeyboardDelay(double milliseconds) =>
        Math.Clamp((int)Math.Round((milliseconds / DelayStep) - 1), 0, MaximumDelay);

    /// <summary>Converts the interval between key repeats to the keyboard speed setting of Windows.</summary>
    /// <param name="milliseconds">The interval.</param>
    /// <returns>0 for the slowest repeat up to 31 for the fastest.</returns>
    internal static int ToKeyboardSpeed(double milliseconds) =>
        Math.Clamp((int)Math.Round(MaximumSpeed - ((milliseconds - FastestRepeat) * MaximumSpeed / (SlowestRepeat - FastestRepeat))), 0, MaximumSpeed);

    /// <summary>Checks whether a metric is one of the pointer settings.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>True for the double click, drag, wheel and button metrics.</returns>
    private static bool IsPointerMetric(SystemMetric metric) =>
        metric is SystemMetric.DoubleClickTime or SystemMetric.DoubleClickWidth or SystemMetric.DoubleClickHeight
            or SystemMetric.MinimumHorizontalDragDistance or SystemMetric.MinimumVerticalDragDistance
            or SystemMetric.WheelScrollLines or SystemMetric.SwapButtons;

    /// <summary>Checks whether a metric is one of the keyboard, caret and menu settings.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>True for the key repeat, caret blink and menu delay metrics.</returns>
    private static bool IsKeyboardMetric(SystemMetric metric) =>
        metric is SystemMetric.KeyboardDelay or SystemMetric.KeyboardSpeed or SystemMetric.CaretBlinkTime or SystemMetric.MenuShowDelay;

    /// <summary>Reads a number from text.</summary>
    /// <param name="text">The text; null when the setting is not there.</param>
    /// <param name="value">The number.</param>
    /// <returns>True when the text is a finite number.</returns>
    private static bool TryNumber(string? text, out double value)
    {
        if (text is not null && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value))
        {
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>Reads a switch from text.</summary>
    /// <param name="text">The text; null when the setting is not there.</param>
    /// <param name="value">The switch.</param>
    /// <returns>True when the text is true, false, 1 or 0.</returns>
    private static bool TryBoolean(string? text, out bool value)
    {
        value = false;
        if (text is null)
        {
            return false;
        }

        if (text.Equals(TrueText, StringComparison.OrdinalIgnoreCase) || text == "1")
        {
            value = true;
            return true;
        }

        return text.Equals(FalseText, StringComparison.OrdinalIgnoreCase) || text == "0";
    }

    /// <summary>Picks the setting of the source that comes first for the desktop.</summary>
    /// <param name="gnome">The GSettings value.</param>
    /// <param name="kde">The KDE value.</param>
    /// <param name="gtk">The GTK value.</param>
    /// <returns>The first value that exists; null when none does.</returns>
    private string? Pick(string? gnome, string? kde, string? gtk) => _settings.IsKde ? kde ?? gnome ?? gtk : gnome ?? gtk ?? kde;

    /// <summary>Reads the double click, drag, wheel and button settings.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when a setting has the metric.</returns>
    private bool TryGetPointerMetric(SystemMetric metric, out double value) => metric switch
    {
        SystemMetric.DoubleClickTime => TryNumber(
            Pick(
                _settings.ReadGSetting(MouseSchema, DoubleClickKey) ?? _settings.ReadGSetting(DaemonMouseSchema, DoubleClickKey),
                _settings.ReadKdeSetting(KdeGlobals, KdeGroup, "DoubleClickInterval"),
                _settings.ReadGtkSetting("gtk-double-click-time")),
            out value),
        SystemMetric.DoubleClickWidth or SystemMetric.DoubleClickHeight => TryGetDoubleClickSize(out value),
        SystemMetric.MinimumHorizontalDragDistance or SystemMetric.MinimumVerticalDragDistance => TryNumber(
            Pick(
                _settings.ReadGSetting(MouseSchema, DragThresholdKey) ?? _settings.ReadGSetting(DaemonMouseSchema, DragThresholdKey),
                _settings.ReadKdeSetting(KdeGlobals, KdeGroup, "StartDragDist"),
                _settings.ReadGtkSetting("gtk-dnd-drag-threshold")),
            out value),
        SystemMetric.WheelScrollLines => TryNumber(_settings.ReadKdeSetting(KdeGlobals, KdeGroup, "WheelScrollLines"), out value),
        _ => TryGetSwapButtons(out value),
    };

    /// <summary>Reads the size of the rectangle around the first click in which the second click of a double click must land.</summary>
    /// <param name="value">The size.</param>
    /// <returns>True when GTK has the distance.</returns>
    private bool TryGetDoubleClickSize(out double value)
    {
        var found = TryNumber(_settings.ReadGtkSetting("gtk-double-click-distance"), out var distance);
        value = distance * DistanceToSize;
        return found;
    }

    /// <summary>Reads whether the primary button of the mouse is the right one.</summary>
    /// <param name="value">1 when the buttons are swapped, otherwise 0.</param>
    /// <returns>True when a setting says.</returns>
    private bool TryGetSwapButtons(out double value)
    {
        value = 0;
        if (TryBoolean(_settings.ReadGSetting(MouseSchema, "left-handed"), out var leftHanded))
        {
            value = leftHanded ? 1 : 0;
            return true;
        }

        if (_settings.ReadKdeSetting(KdeInput, "Mouse", "MouseButtonMapping") is not { } mapping)
        {
            return false;
        }

        value = mapping.Equals("LeftHanded", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        return true;
    }

    /// <summary>Reads the key repeat, caret blink and menu delay settings.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when a setting has the metric.</returns>
    private bool TryGetKeyboardMetric(SystemMetric metric, out double value) => metric switch
    {
        SystemMetric.KeyboardDelay => TryGetKeyboardDelay(out value),
        SystemMetric.KeyboardSpeed => TryGetKeyboardSpeed(out value),
        SystemMetric.CaretBlinkTime => TryGetCaretBlinkTime(out value),
        _ => TryNumber(_settings.ReadGtkSetting("gtk-menu-popup-delay"), out value),
    };

    /// <summary>Reads the delay before a key repeats.</summary>
    /// <param name="value">The keyboard delay setting of Windows.</param>
    /// <returns>True when a setting has the delay.</returns>
    private bool TryGetKeyboardDelay(out double value)
    {
        var found = TryNumber(
            Pick(_settings.ReadGSetting(KeyboardSchema, "delay"), _settings.ReadKdeSetting(KdeInput, KdeKeyboardGroup, "RepeatDelay"), null),
            out var delay);
        value = ToKeyboardDelay(delay);
        return found;
    }

    /// <summary>Reads the speed of a repeating key.</summary>
    /// <param name="value">The keyboard speed setting of Windows.</param>
    /// <returns>True when a setting has the speed.</returns>
    private bool TryGetKeyboardSpeed(out double value)
    {
        value = 0;
        if (TryNumber(_settings.ReadGSetting(KeyboardSchema, "repeat-interval"), out var interval) && interval > 0)
        {
            value = ToKeyboardSpeed(interval);
            return true;
        }

        if (!TryNumber(_settings.ReadKdeSetting(KdeInput, KdeKeyboardGroup, "RepeatRate"), out var rate) || rate <= 0)
        {
            return false;
        }

        value = ToKeyboardSpeed(MillisecondsPerSecond / rate);
        return true;
    }

    /// <summary>Reads the blink time of the caret.</summary>
    /// <param name="value">The time of one blink in milliseconds; 0 when the caret does not blink.</param>
    /// <returns>True when a setting has the time.</returns>
    private bool TryGetCaretBlinkTime(out double value)
    {
        value = 0;
        var blinks = TryBoolean(_settings.ReadGSetting(InterfaceSchema, "cursor-blink") ?? _settings.ReadGtkSetting("gtk-cursor-blink"), out var on);
        if (blinks && !on)
        {
            return true;
        }

        return TryNumber(_settings.ReadGSetting(InterfaceSchema, "cursor-blink-time") ?? _settings.ReadGtkSetting("gtk-cursor-blink-time"), out value);
    }

    /// <summary>Reads whether the desktop animates.</summary>
    /// <param name="value">1 when the animations are on, otherwise 0.</param>
    /// <returns>True when a setting says.</returns>
    private bool TryGetAnimationMetric(out double value)
    {
        value = 0;
        string? kde = null;
        if (_settings.ReadKdeSetting(KdeGlobals, KdeGroup, "AnimationDurationFactor") is { } factor)
        {
            kde = factor == "0" ? FalseText : TrueText;
        }

        var setting = Pick(_settings.ReadGSetting(InterfaceSchema, "enable-animations"), kde, _settings.ReadGtkSetting("gtk-enable-animations"));
        if (!TryBoolean(setting, out var animated))
        {
            return false;
        }

        value = animated ? 1 : 0;
        return true;
    }
}
