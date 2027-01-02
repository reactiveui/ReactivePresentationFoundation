// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Publishes immutable desktop palette snapshots without exposing desktop thread affinity to readers.</summary>
internal static class SystemColorPalette
{
    /// <summary>The palette slot used for highlighted text.</summary>
    private const string HighlightTextSlot = "HighlightTextColor";

    /// <summary>Serializes palette replacement and source installation.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Fallback values for desktops without a native implementation.</summary>
    private static readonly Dictionary<string, Color> Defaults = CreateDefaults();

    /// <summary>The handlers of <see cref="Changed"/>, one for each resource reference.</summary>
    private static readonly StaticEventHandlerList ChangedHandlers = new();

    /// <summary>The host override, or null for the native Windows/default source.</summary>
    private static ISystemColorSource? _source;

    /// <summary>The published preference of the source for light colors.</summary>
    private static bool? _prefersLightColors;

    /// <summary>The currently published frozen palette.</summary>
    private static Dictionary<string, SolidColorBrush> _brushes = Capture();

    /// <summary>Raised after publishing a changed snapshot.</summary>
    internal static event EventHandler? Changed
    {
        add => ChangedHandlers.Add(value);
        remove => ChangedHandlers.Remove(value);
    }

    /// <summary>Gets or sets the source, capturing it synchronously on the installing thread.</summary>
    internal static ISystemColorSource? Source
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
            }

            Refresh();
        }
    }

    /// <summary>Gets whether the source asks for light colors, or null when it tells no preference.</summary>
    internal static bool? PrefersLightColors
    {
        get
        {
            lock (Gate)
            {
                return _prefersLightColors;
            }
        }
    }

    /// <summary>Reads a color from the published snapshot.</summary>
    /// <param name="name">The palette slot.</param>
    /// <returns>The color.</returns>
    internal static Color GetColor(string name) => Volatile.Read(ref _brushes)[name].Color;

    /// <summary>Reads a frozen brush from the published snapshot.</summary>
    /// <param name="name">The palette slot.</param>
    /// <returns>The frozen brush.</returns>
    internal static SolidColorBrush GetBrush(string name)
    {
        var brushes = Volatile.Read(ref _brushes);
        if (SystemParameters.HighContrast && name == "InactiveSelectionHighlight")
        {
            return brushes["HighlightColor"];
        }

        if (SystemParameters.HighContrast && name == "InactiveSelectionHighlightText")
        {
            return brushes[HighlightTextSlot];
        }

        return name.StartsWith("AccentColor", StringComparison.Ordinal) && SystemParameters.HighContrast
            ? brushes[HighlightTextSlot]
            : brushes[name];
    }

    /// <summary>Notifies resource targets of a contrast change without querying an apartment-bound desktop source.</summary>
    internal static void NotifyHighContrastChanged() => ChangedHandlers.Raise(null, EventArgs.Empty);

    /// <summary>Captures the desktop on the calling thread and publishes only actual changes of a color or the light preference.</summary>
    internal static void Refresh()
    {
        lock (Gate)
        {
            var next = Capture();
            var prefersLightColors = _source?.PrefersLightColors;
            var unchanged = _prefersLightColors == prefersLightColors;
            _prefersLightColors = prefersLightColors;
            foreach (var pair in next)
            {
                if (_brushes[pair.Key].Color != pair.Value.Color)
                {
                    unchanged = false;
                    break;
                }
            }

            if (unchanged)
            {
                return;
            }

            Volatile.Write(ref _brushes, next);
        }

        ResourceDictionary.AdvanceVersion();
        ChangedHandlers.Raise(null, EventArgs.Empty);
    }

    /// <summary>Builds the deterministic fallback palette.</summary>
    /// <returns>The fallback colors.</returns>
    private static Dictionary<string, Color> CreateDefaults()
    {
        Dictionary<string, Color> defaults = [with(comparer: StringComparer.Ordinal)];

        defaults.Add("AccentColor", Color.FromRgb(0x00, 0x78, 0xD7));
        defaults.Add("AccentColorDark1", Color.FromRgb(0x00, 0x5A, 0x9E));
        defaults.Add("AccentColorDark2", Color.FromRgb(0x00, 0x45, 0x78));
        defaults.Add("AccentColorDark3", Color.FromRgb(0x00, 0x2A, 0x4D));
        defaults.Add("AccentColorLight1", Color.FromRgb(0x42, 0x9C, 0xE3));
        defaults.Add("AccentColorLight2", Color.FromRgb(0x7A, 0xB6, 0xEA));
        defaults.Add("AccentColorLight3", Color.FromRgb(0xC7, 0xE0, 0xF4));
        defaults.Add("ActiveBorderColor", Color.FromRgb(0xB4, 0xB4, 0xB4));
        defaults.Add("ActiveCaptionColor", Color.FromRgb(0x99, 0xB4, 0xD1));
        defaults.Add("ActiveCaptionTextColor", Color.FromRgb(0x00, 0x00, 0x00));
        defaults.Add("AppWorkspaceColor", Color.FromRgb(0xAB, 0xAB, 0xAB));
        defaults.Add("ControlColor", Color.FromRgb(0xF0, 0xF0, 0xF0));
        defaults.Add("ControlDarkColor", Color.FromRgb(0xA0, 0xA0, 0xA0));
        defaults.Add("ControlDarkDarkColor", Color.FromRgb(0x69, 0x69, 0x69));
        defaults.Add("ControlLightColor", Color.FromRgb(0xE3, 0xE3, 0xE3));
        defaults.Add("ControlLightLightColor", Color.FromRgb(0xFF, 0xFF, 0xFF));
        defaults.Add("ControlTextColor", Color.FromRgb(0x00, 0x00, 0x00));
        defaults.Add("DesktopColor", Color.FromRgb(0x00, 0x00, 0x00));
        defaults.Add("GradientActiveCaptionColor", Color.FromRgb(0xB9, 0xD1, 0xEA));
        defaults.Add("GradientInactiveCaptionColor", Color.FromRgb(0xD7, 0xE4, 0xF2));
        defaults.Add("GrayTextColor", Color.FromRgb(0x6D, 0x6D, 0x6D));
        defaults.Add("HighlightColor", Color.FromRgb(0x00, 0x78, 0xD7));
        defaults.Add(HighlightTextSlot, Color.FromRgb(0xFF, 0xFF, 0xFF));
        defaults.Add("HotTrackColor", Color.FromRgb(0x00, 0x66, 0xCC));
        defaults.Add("InactiveBorderColor", Color.FromRgb(0xF4, 0xF7, 0xFC));
        defaults.Add("InactiveCaptionColor", Color.FromRgb(0xF4, 0xF7, 0xFC));
        defaults.Add("InactiveCaptionTextColor", Color.FromRgb(0x43, 0x4E, 0x54));
        defaults.Add("InfoColor", Color.FromRgb(0xFF, 0xFF, 0xE1));
        defaults.Add("InfoTextColor", Color.FromRgb(0x00, 0x00, 0x00));
        defaults.Add("MenuBarColor", Color.FromRgb(0xF0, 0xF0, 0xF0));
        defaults.Add("MenuColor", Color.FromRgb(0xF0, 0xF0, 0xF0));
        defaults.Add("MenuHighlightColor", Color.FromRgb(0x00, 0x78, 0xD7));
        defaults.Add("MenuTextColor", Color.FromRgb(0x00, 0x00, 0x00));
        defaults.Add("ScrollBarColor", Color.FromRgb(0xC8, 0xC8, 0xC8));
        defaults.Add("WindowColor", Color.FromRgb(0xFF, 0xFF, 0xFF));
        defaults.Add("WindowFrameColor", Color.FromRgb(0x64, 0x64, 0x64));
        defaults.Add("WindowTextColor", Color.FromRgb(0x00, 0x00, 0x00));
        return defaults;
    }

    /// <summary>Captures one complete palette with all brushes already frozen.</summary>
    /// <returns>The complete snapshot.</returns>
    private static Dictionary<string, SolidColorBrush> Capture()
    {
        var source = _source;
        Dictionary<string, SolidColorBrush> brushes = [with(comparer: StringComparer.Ordinal)];
        foreach (var pair in Defaults)
        {
            var color = pair.Value;
            if (source is not null && source.TryGetColor(pair.Key, out var supplied))
            {
                color = supplied;
            }
            else if (OperatingSystem.IsWindows() && WindowsSystemColorNativeMethods.TryGetColor(pair.Key, out var native))
            {
                color = native;
            }

            var brush = new SolidColorBrush(color);
            brush.Freeze();
            brushes.Add(pair.Key, brush);
        }

        AddInactive("InactiveSelectionHighlight", "ControlColor");
        AddInactive("InactiveSelectionHighlightText", "ControlTextColor");
        return brushes;

        void AddInactive(string name, string fallback)
        {
            if (source is not null && source.TryGetColor(name, out var color))
            {
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                brushes.Add(name, brush);
            }
            else
            {
                brushes.Add(name, brushes[fallback]);
            }
        }
    }
}
