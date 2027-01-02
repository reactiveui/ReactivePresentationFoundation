// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Reads the system colors, the accent color and the dark mode setting of macOS and reports their changes.</summary>
/// <remarks>
/// Windows keeps the colors of its classic palette in dark mode, and the themes of WPF mix that palette with fixed light colors. This
/// source does the same: it reads the light values unless the user increases contrast, where the Classic theme draws with the palette alone.
/// </remarks>
internal sealed class MacSystemColorSource : ISystemColorSource, IDisposable
{
    /// <summary>The number of colors that macOS supplies.</summary>
    private const int ColorCapacity = 32;

    /// <summary>The share of white in the first lighter accent shade, as in the Windows default accent.</summary>
    private const double FirstLight = 0.26;

    /// <summary>The share of white in the second lighter accent shade.</summary>
    private const double SecondLight = 0.48;

    /// <summary>The share of white in the third lighter accent shade.</summary>
    private const double ThirdLight = 0.78;

    /// <summary>The share of black in the first darker accent shade.</summary>
    private const double FirstDark = 0.25;

    /// <summary>The share of black in the second darker accent shade.</summary>
    private const double SecondDark = 0.43;

    /// <summary>The share of black in the third darker accent shade.</summary>
    private const double ThirdDark = 0.65;

    /// <summary>The application property that changes with dark mode and with increased contrast.</summary>
    private const string EffectiveAppearance = "effectiveAppearance";

    /// <summary>The notification for a new accent or highlight color.</summary>
    private const string SystemColorsChanged = "NSSystemColorsDidChangeNotification";

    /// <summary>The notification for a change of the contrast setting.</summary>
    private const string DisplayOptionsChanged = "NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification";

    /// <summary>Called on the main thread after the colors were read again.</summary>
    private readonly Action _changed;

    /// <summary>The captured colors, which are replaced as a whole.</summary>
    private Dictionary<string, Color> _colors = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The observer of the application appearance.</summary>
    private IDisposable? _appearance;

    /// <summary>The observer of the system colors.</summary>
    private NSObject? _systemColors;

    /// <summary>The observer of the contrast setting.</summary>
    private NSObject? _displayOptions;

    /// <summary>Whether the application appearance is light.</summary>
    private bool _isLight = true;

    /// <summary>Initializes a new instance of the <see cref="MacSystemColorSource"/> class and reads the colors on the main thread.</summary>
    /// <param name="changed">Called on the main thread after a change.</param>
    internal MacSystemColorSource(Action changed)
    {
        _changed = changed;
        Capture();
    }

    /// <inheritdoc />
    public bool? PrefersLightColors => Volatile.Read(ref _isLight);

    /// <inheritdoc />
    public bool TryGetColor(string name, out Color color) => Volatile.Read(ref _colors).TryGetValue(name, out color);

    /// <inheritdoc />
    public void Dispose()
    {
        _appearance?.Dispose();
        _appearance = null;
        Remove(NSNotificationCenter.DefaultCenter, ref _systemColors);
        Remove(NSWorkspace.SharedWorkspace.NotificationCenter, ref _displayOptions);
    }

    /// <summary>Starts to follow the system settings, once.</summary>
    internal void Start()
    {
        if (_appearance is not null)
        {
            return;
        }

        _appearance = NSApplication.SharedApplication.AddObserver(EffectiveAppearance, NSKeyValueObservingOptions.New, _ => Refresh());
        _systemColors = NSNotificationCenter.DefaultCenter.AddObserver(new(SystemColorsChanged), _ => Refresh());
        _displayOptions = NSWorkspace.SharedWorkspace.NotificationCenter.AddObserver(new(DisplayOptionsChanged), _ => Refresh());
    }

    /// <summary>Reads the colors again and reports them.</summary>
    internal void Refresh()
    {
        Capture();
        _changed();
    }

    /// <summary>Removes a notification observer.</summary>
    /// <param name="center">The center that holds it.</param>
    /// <param name="observer">The observer, which is cleared.</param>
    private static void Remove(NSNotificationCenter center, ref NSObject? observer)
    {
        if (observer is null)
        {
            return;
        }

        center.RemoveObserver(observer);
        observer.Dispose();
        observer = null;
    }

    /// <summary>Reads every color with the current drawing appearance.</summary>
    /// <param name="colors">The colors to fill.</param>
    private static void Read(Dictionary<string, Color> colors)
    {
        var window = Resolve(NSColor.TextBackground, Colors.White);
        var control = Resolve(NSColor.WindowBackground, window);
        var controlText = Resolve(NSColor.ControlText, control);
        var selection = Resolve(NSColor.SelectedContentBackground, window);
        var selectionText = Resolve(NSColor.AlternateSelectedControlText, selection);
        var inactive = Resolve(NSColor.UnemphasizedSelectedContentBackground, window);
        colors["WindowColor"] = window;
        colors["WindowTextColor"] = Resolve(NSColor.Text, window);
        colors["ControlColor"] = control;
        colors["ControlTextColor"] = controlText;
        colors["GrayTextColor"] = Resolve(NSColor.DisabledControlText, control);
        colors["HighlightColor"] = selection;
        colors["HighlightTextColor"] = selectionText;
        colors["InactiveSelectionHighlight"] = inactive;
        colors["InactiveSelectionHighlightText"] = Resolve(NSColor.UnemphasizedSelectedText, inactive);
        colors["HotTrackColor"] = Resolve(NSColor.Link, window);
        colors["MenuColor"] = control;
        colors["MenuBarColor"] = control;
        colors["MenuTextColor"] = controlText;
        colors["MenuHighlightColor"] = selection;
        colors["AppWorkspaceColor"] = Resolve(NSColor.UnderPageBackground, window);
        ReadAccent(colors, Resolve(NSColor.ControlAccent, window));
    }

    /// <summary>Adds the accent color and its shades, which macOS does not define.</summary>
    /// <param name="colors">The colors to fill.</param>
    /// <param name="accent">The accent color of the user.</param>
    private static void ReadAccent(Dictionary<string, Color> colors, Color accent)
    {
        colors["AccentColor"] = accent;
        colors["AccentColorLight1"] = MacPalette.Lighten(accent, FirstLight);
        colors["AccentColorLight2"] = MacPalette.Lighten(accent, SecondLight);
        colors["AccentColorLight3"] = MacPalette.Lighten(accent, ThirdLight);
        colors["AccentColorDark1"] = MacPalette.Darken(accent, FirstDark);
        colors["AccentColorDark2"] = MacPalette.Darken(accent, SecondDark);
        colors["AccentColorDark3"] = MacPalette.Darken(accent, ThirdDark);
    }

    /// <summary>Converts a dynamic color to an opaque sRGB color.</summary>
    /// <param name="color">The AppKit color.</param>
    /// <param name="background">The color that shows through a translucent color.</param>
    /// <returns>The opaque color, or the background when the color has no sRGB form.</returns>
    private static Color Resolve(NSColor color, Color background)
    {
        using var converted = color.UsingColorSpace(NSColorSpace.SRGBColorSpace);
        if (converted is null)
        {
            return background;
        }

        converted.GetRgba(out var red, out var green, out var blue, out var alpha);
        return MacPalette.Flatten(Color.FromArgb(MacPalette.ToByte(alpha), MacPalette.ToByte(red), MacPalette.ToByte(green), MacPalette.ToByte(blue)), background);
    }

    /// <summary>Publishes the current colors and the light preference.</summary>
    private void Capture()
    {
        using var pool = new NSAutoreleasePool();
        var effective = NSApplication.SharedApplication.EffectiveAppearance;
        string light = NSAppearance.NameAqua;
        string dark = NSAppearance.NameDarkAqua;
        var isLight = effective.FindBestMatch([light, dark]) != dark;
        var contrast = NSWorkspace.SharedWorkspace.AccessibilityDisplayShouldIncreaseContrast;
        var appearance = contrast || isLight ? effective : NSAppearance.GetAppearance(NSAppearance.NameAqua) ?? effective;
        Dictionary<string, Color> colors = [with(capacity: ColorCapacity, comparer: StringComparer.Ordinal)];
        appearance.PerformAsCurrentDrawingAppearance(() => Read(colors));
        Volatile.Write(ref _isLight, isLight);
        Volatile.Write(ref _colors, colors);
    }
}
