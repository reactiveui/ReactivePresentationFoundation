// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Presentation;

namespace System.Windows;

/// <summary>The cursor and icon sizes of the desktop.</summary>
internal sealed partial class LinuxMetricsSource
{
    /// <summary>The group of the pointer settings in the input settings of KDE.</summary>
    private const string KdeMouseGroup = "Mouse";

    /// <summary>The name of the setting of the cursor size in the input settings of KDE.</summary>
    private const string KdeCursorSizeKey = "cursorSize";

    /// <summary>The group of the icon settings of KDE that holds the icons of the desktop, the largest default icons.</summary>
    private const string KdeDesktopIconsGroup = "DesktopIcons";

    /// <summary>The group of the icon settings of KDE that holds the small icons of menus and title bars.</summary>
    private const string KdeSmallIconsGroup = "SmallIcons";

    /// <summary>The name of the size setting in a group of icon settings of KDE.</summary>
    private const string KdeIconSizeKey = "Size";

    /// <summary>The name of the setting of GTK that holds the cursor size.</summary>
    private const string GtkCursorSizeKey = "gtk-cursor-theme-size";

    /// <summary>The name of the setting of GTK that holds the sizes of its icon sizes.</summary>
    private const string GtkIconSizesKey = "gtk-icon-sizes";

    /// <summary>The name of the icon size of GTK that menus use.</summary>
    private const string GtkMenuIconSize = "gtk-menu";

    /// <summary>The name of the setting of the cursor size in the interface schema of GNOME.</summary>
    private const string GnomeCursorSizeKey = "cursor-size";

    /// <summary>The separator of the icon sizes in the value of <c>gtk-icon-sizes</c>.</summary>
    private const char IconSizeSeparator = ':';

    /// <summary>The separator of the name and the size in an icon size of <c>gtk-icon-sizes</c>.</summary>
    private const char IconSizeAssignment = '=';

    /// <summary>The separator of the width and the height in an icon size of <c>gtk-icon-sizes</c>.</summary>
    private const char IconSizeDimensions = ',';

    /// <summary>Checks whether a metric is the size of the cursor or of an icon.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>True for the cursor, icon and small icon sizes.</returns>
    private static bool IsShellMetric(SystemMetric metric) => metric is >= SystemMetric.CursorWidth and <= SystemMetric.SmallIconHeight;

    /// <summary>Reads a length that is a positive number.</summary>
    /// <param name="text">The text; null when the setting is not there.</param>
    /// <param name="value">The length.</param>
    /// <returns>True when the text is a number above zero; a setting of zero means the default of the desktop.</returns>
    private static bool TryLength(string? text, out double value) => TryNumber(text, out value) && value > 0;

    /// <summary>Finds the size of an icon size in the value of <c>gtk-icon-sizes</c>.</summary>
    /// <param name="sizes">The value, as <c>gtk-menu=16,16:gtk-button=20,20</c>; null when the setting is not there.</param>
    /// <param name="name">The name of the icon size.</param>
    /// <param name="height">Whether the height is wanted, otherwise the width.</param>
    /// <param name="value">The length.</param>
    /// <returns>True when the icon size is listed with a positive size.</returns>
    private static bool TryGetGtkIconSize(string? sizes, string name, bool height, out double value)
    {
        value = 0;
        if (sizes is null)
        {
            return false;
        }

        var rest = sizes.AsSpan();
        while (!rest.IsEmpty)
        {
            var separator = rest.IndexOf(IconSizeSeparator);
            var entry = separator < 0 ? rest : rest[..separator];
            rest = separator < 0 ? ReadOnlySpan<char>.Empty : rest[(separator + 1)..];
            if (TryReadIconSizeEntry(entry, name, height, out value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the size of one entry of <c>gtk-icon-sizes</c> when it has the name.</summary>
    /// <param name="entry">The entry, as <c>gtk-menu=16,16</c>.</param>
    /// <param name="name">The name of the icon size.</param>
    /// <param name="height">Whether the height is wanted, otherwise the width.</param>
    /// <param name="value">The length.</param>
    /// <returns>True when the entry has the name and a positive size.</returns>
    private static bool TryReadIconSizeEntry(ReadOnlySpan<char> entry, string name, bool height, out double value)
    {
        value = 0;
        var assignment = entry.IndexOf(IconSizeAssignment);
        if (assignment < 0 || !entry[..assignment].Trim().SequenceEqual(name))
        {
            return false;
        }

        var size = entry[(assignment + 1)..];
        var dimensions = size.IndexOf(IconSizeDimensions);
        if (dimensions < 0)
        {
            return false;
        }

        var text = height ? size[(dimensions + 1)..] : size[..dimensions];
        return double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && value > 0;
    }

    /// <summary>Reads the size of the cursor or of an icon.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The length.</param>
    /// <returns>True when a setting has the metric.</returns>
    private bool TryGetShellMetric(SystemMetric metric, out double value) => metric switch
    {
        SystemMetric.CursorWidth or SystemMetric.CursorHeight => TryGetCursorSize(out value),
        SystemMetric.IconWidth or SystemMetric.IconHeight => TryGetDesktopIconSize(out value),
        _ => TryGetSmallIconSize(metric == SystemMetric.SmallIconHeight, out value),
    };

    /// <summary>Reads the desktop Folder View before the legacy KDE global icon preference.</summary>
    /// <param name="value">The icon size in logical pixels.</param>
    /// <returns>Whether a desktop icon size is available.</returns>
    private bool TryGetDesktopIconSize(out double value)
    {
        if (_settings.IsKde && _settings.PlasmaIconSize is > 0 and int pixels)
        {
            value = pixels;
            return true;
        }

        return TryLength(_settings.ReadKdeSetting(KdeGlobals, KdeDesktopIconsGroup, KdeIconSizeKey), out value);
    }

    /// <summary>Reads the size of the mouse cursor.</summary>
    /// <param name="value">The size in pixels; the cursor is square.</param>
    /// <returns>True when a setting has the size.</returns>
    private bool TryGetCursorSize(out double value) => TryLength(
        Pick(
            _settings.ReadGSetting(InterfaceSchema, GnomeCursorSizeKey),
            _settings.ReadKdeSetting(KdeInput, KdeMouseGroup, KdeCursorSizeKey),
            _settings.ReadGtkSetting(GtkCursorSizeKey)),
        out value);

    /// <summary>Reads the size of the small icon of a title bar or a menu.</summary>
    /// <param name="height">Whether the height is wanted, otherwise the width.</param>
    /// <param name="value">The length.</param>
    /// <returns>True when a setting has the size.</returns>
    private bool TryGetSmallIconSize(bool height, out double value) => _settings.IsKde
        ? TryLength(_settings.ReadKdeSetting(KdeGlobals, KdeSmallIconsGroup, KdeIconSizeKey), out value)
            || TryGetGtkIconSize(_settings.ReadGtkSetting(GtkIconSizesKey), GtkMenuIconSize, height, out value)
        : TryGetGtkIconSize(_settings.ReadGtkSetting(GtkIconSizesKey), GtkMenuIconSize, height, out value)
            || TryLength(_settings.ReadKdeSetting(KdeGlobals, KdeSmallIconsGroup, KdeIconSizeKey), out value);
}
