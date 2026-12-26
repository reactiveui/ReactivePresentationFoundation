// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Reads the high contrast setting of a Linux desktop: the accessibility setting of GNOME, which its settings application switches, and
/// otherwise a high contrast GTK theme chosen through the environment.
/// </summary>
internal sealed class GnomeHighContrastSource : IHighContrastSource, IDisposable
{
    /// <summary>The settings schema with the accessibility settings of the interface.</summary>
    private const string Schema = "org.gnome.desktop.a11y.interface";

    /// <summary>The key of the high contrast setting.</summary>
    private const string HighContrastSetting = "high-contrast";

    /// <summary>The environment variable that overrides the GTK theme.</summary>
    private const string ThemeVariable = "GTK_THEME";

    /// <summary>The part of the name every high contrast GTK theme has.</summary>
    private const string HighContrastTheme = "HighContrast";

    /// <summary>The settings object; null when the schema is not installed or GLib is not available.</summary>
    private readonly GSettingsHandle? _settings = OpenSettings();

    /// <summary>The directory of the configuration files, whose modification times tell that the setting may have changed.</summary>
    private readonly string _configDirectory = LinuxDesktopSettings.FindConfigDirectory();

    /// <summary>Guards the last value of the setting.</summary>
    private readonly Lock _gate = new();

    /// <summary>The change stamp the setting was last read at.</summary>
    private long _stamp;

    /// <summary>Whether the setting was read at all.</summary>
    private bool _known;

    /// <summary>The setting as it was last read.</summary>
    private bool _value;

    /// <inheritdoc/>
    public bool IsHighContrast => ReadSetting() || IsHighContrastThemeForced;

    /// <summary>Gets a value indicating whether the environment forces a high contrast GTK theme.</summary>
    private static bool IsHighContrastThemeForced =>
        Environment.GetEnvironmentVariable(ThemeVariable)?.Contains(HighContrastTheme, StringComparison.OrdinalIgnoreCase) == true;

    /// <inheritdoc/>
    public void Dispose() => _settings?.Dispose();

    /// <summary>Opens the accessibility settings when their schema and key are installed.</summary>
    /// <returns>The settings; null when they are not available.</returns>
    private static GSettingsHandle? OpenSettings()
    {
        try
        {
            if (NativeMethods.GetDefaultSettingsSchemaSource() is not (not 0 and var source) || NativeMethods.LookupSettingsSchema(source, Schema, 1) is not (not 0 and var schema))
            {
                return null;
            }

            var hasKey = NativeMethods.SettingsSchemaHasKey(schema, HighContrastSetting) != 0;
            NativeMethods.ReleaseSettingsSchema(schema);
            return hasKey ? new GSettingsHandle(NativeMethods.OpenSettings(Schema)) : null;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            // A desktop without GLib has no such setting.
            return null;
        }
    }

    /// <summary>Reads the setting of GNOME, again only when the files the settings live in were written to.</summary>
    /// <returns>True when the setting is on.</returns>
    private bool ReadSetting()
    {
        if (_settings is null)
        {
            return false;
        }

        var stamp = LinuxChangeStamp.Read(_configDirectory);
        lock (_gate)
        {
            if (_known && _stamp == stamp)
            {
                return _value;
            }

            _value = _settings.ReadBoolean(HighContrastSetting);
            _stamp = stamp;
            _known = true;
            return _value;
        }
    }
}
