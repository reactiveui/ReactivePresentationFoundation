// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>The conversion between the experimental <see cref="ThemeMode"/> and the value the framework works with.</summary>
internal static partial class ThemeManager
{
    /// <summary>Gets the kind of a theme mode, when it is one that the framework defines.</summary>
    /// <param name="themeMode">The theme mode.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>True when the theme mode is None, Light, Dark or System.</returns>
    [Experimental("WPF0001")]
    internal static bool TryGetKind(ThemeMode themeMode, out ThemeModeKind kind)
    {
        kind = ThemeModeKind.None;
        if (themeMode == ThemeMode.None)
        {
            return true;
        }

        if (themeMode == ThemeMode.Light)
        {
            kind = ThemeModeKind.Light;
            return true;
        }

        if (themeMode == ThemeMode.Dark)
        {
            kind = ThemeModeKind.Dark;
            return true;
        }

        kind = ThemeModeKind.System;
        return themeMode == ThemeMode.System;
    }

    /// <summary>Gets the theme mode of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The theme mode.</returns>
    [Experimental("WPF0001")]
    internal static ThemeMode ToThemeMode(ThemeModeKind kind) => kind switch
    {
        ThemeModeKind.Light => ThemeMode.Light,
        ThemeModeKind.Dark => ThemeMode.Dark,
        ThemeModeKind.System => ThemeMode.System,
        _ => ThemeMode.None,
    };
}
