// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Reads the raw settings of a Linux desktop as text, from the places the desktops keep them.</summary>
internal interface ILinuxSettings
{
    /// <summary>Gets a value indicating whether the desktop is KDE, whose settings then come before the ones of GNOME and GTK.</summary>
    bool IsKde { get; }

    /// <summary>Gets the logical icon size of the primary Plasma desktop, if Folder View is active.</summary>
    int? PlasmaIconSize => null;

    /// <summary>Reads a setting of GSettings, which is what GNOME keeps its settings in.</summary>
    /// <param name="schema">The schema, such as org.gnome.desktop.interface.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value as text: a number in invariant format, true or false, or the string itself; null when the schema or the key is not installed or the setting has no value to use.</returns>
    string? ReadGSetting(string schema, string key);

    /// <summary>Reads a setting of a KDE configuration file.</summary>
    /// <param name="file">The name of the file in the configuration directory, such as kdeglobals.</param>
    /// <param name="group">The group, without brackets.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value; null when the file or the key is not there.</returns>
    string? ReadKdeSetting(string file, string group, string key);

    /// <summary>Reads a setting of the GTK settings file.</summary>
    /// <param name="key">The key of the Settings group, such as gtk-double-click-time.</param>
    /// <returns>The value; null when the file or the key is not there.</returns>
    string? ReadGtkSetting(string key);
}
