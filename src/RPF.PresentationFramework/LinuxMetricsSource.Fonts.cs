// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the fonts of a Linux desktop.</summary>
internal sealed partial class LinuxMetricsSource
{
    /// <summary>The schema of the window manager settings of GNOME.</summary>
    private const string WindowManagerSchema = "org.gnome.desktop.wm.preferences";

    /// <summary>The group of the KDE settings that holds the fonts.</summary>
    private const string KdeGeneralGroup = "General";

    /// <summary>The group of the KDE settings that holds the window manager.</summary>
    private const string KdeWindowGroup = "WM";

    /// <summary>Reads the font of a role from the settings of the desktop.</summary>
    /// <param name="role">The role the font has.</param>
    /// <param name="font">The font.</param>
    /// <returns>True when a setting has the font.</returns>
    private bool ReadFont(SystemFontRole role, out SystemFontDescription font) => role switch
    {
        SystemFontRole.Caption or SystemFontRole.SmallCaption => TryGetCaptionFont(out font) || TryGetInterfaceFont(out font),
        SystemFontRole.Menu => TryGetMenuFont(out font) || TryGetInterfaceFont(out font),
        _ => TryGetInterfaceFont(out font),
    };

    /// <summary>Reads the font of the interface: the font of the message boxes and the default font of controls.</summary>
    /// <param name="font">The font.</param>
    /// <returns>True when a setting has it.</returns>
    private bool TryGetInterfaceFont(out SystemFontDescription font)
    {
        var scale = TryNumber(_settings.ReadGSetting(InterfaceSchema, "text-scaling-factor"), out var factor) && factor > 0 ? factor : 1;
        if (_settings.IsKde && DesktopFontStrings.TryParseQt(_settings.ReadKdeSetting(KdeGlobals, KdeGeneralGroup, "font"), out font))
        {
            return true;
        }

        if (DesktopFontStrings.TryParsePango(_settings.ReadGSetting(InterfaceSchema, "font-name"), scale, out font))
        {
            return true;
        }

        if (DesktopFontStrings.TryParsePango(_settings.ReadGtkSetting("gtk-font-name"), scale, out font))
        {
            return true;
        }

        return DesktopFontStrings.TryParseQt(_settings.ReadKdeSetting(KdeGlobals, KdeGeneralGroup, "font"), out font);
    }

    /// <summary>Reads the font of the title bar.</summary>
    /// <param name="font">The font.</param>
    /// <returns>True when a setting has it.</returns>
    private bool TryGetCaptionFont(out SystemFontDescription font)
    {
        if (_settings.IsKde && DesktopFontStrings.TryParseQt(_settings.ReadKdeSetting(KdeGlobals, KdeWindowGroup, "activeFont"), out font))
        {
            return true;
        }

        var scale = TryNumber(_settings.ReadGSetting(InterfaceSchema, "text-scaling-factor"), out var factor) && factor > 0 ? factor : 1;
        return DesktopFontStrings.TryParsePango(_settings.ReadGSetting(WindowManagerSchema, "titlebar-font"), scale, out font);
    }

    /// <summary>Reads the font of menus, which only KDE sets apart from the interface font.</summary>
    /// <param name="font">The font.</param>
    /// <returns>True when a setting has it.</returns>
    private bool TryGetMenuFont(out SystemFontDescription font) =>
        DesktopFontStrings.TryParseQt(_settings.ReadKdeSetting(KdeGlobals, KdeGeneralGroup, "menuFont"), out font) && _settings.IsKde;
}
