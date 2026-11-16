// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Win32/UxThemeWrapper.cs.
namespace System.Windows;

/// <summary>
/// Reports the visual theme whose dictionaries give the controls their look. WPF reads the name and color of the Windows visual style
/// and maps "aero" to "Aero2" on Windows 8 and later; every supported Windows version is later, and Linux and macOS use the same theme.
/// High contrast turns the visual style off, which selects the classic theme.
/// </summary>
internal static class UxThemeWrapper
{
    /// <summary>The theme Windows 8 and later report as "aero", which WPF maps to its Aero2 theme dictionaries.</summary>
    internal const string DefaultThemeName = "Aero2";

    /// <summary>The color scheme of the default theme.</summary>
    internal const string DefaultThemeColor = "NormalColor";

    /// <summary>The name of the theme used while no visual style is active.</summary>
    internal const string ClassicThemeName = "classic";

    /// <summary>Guards the theme override.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The theme name that replaces the one of the system, as WPF's debug ThemeNameOverride setting does; null for the system theme.</summary>
    private static string? _themeNameOverride;

    /// <summary>The theme color that replaces the one of the system; null for the system color.</summary>
    private static string? _themeColorOverride;

    /// <summary>Gets whether a visual style is active, which it is unless the desktop uses high contrast.</summary>
    internal static bool IsActive => !SystemParameters.HighContrast;

    /// <summary>Gets the name of the current theme, such as Aero2, or classic while no visual style is active.</summary>
    internal static string ThemeName
    {
        get
        {
            if (!IsActive)
            {
                return ClassicThemeName;
            }

            lock (Gate)
            {
                return _themeNameOverride ?? DefaultThemeName;
            }
        }
    }

    /// <summary>Gets the color scheme of the current theme, such as NormalColor.</summary>
    internal static string ThemeColor
    {
        get
        {
            lock (Gate)
            {
                return _themeColorOverride ?? DefaultThemeColor;
            }
        }
    }

    /// <summary>Gets the resource name of the theme dictionary of the current theme, such as themes/aero2.normalcolor.</summary>
    internal static string ThemedResourceName =>
        IsActive ? $"themes/{ThemeName.ToLowerInvariant()}.{ThemeColor.ToLowerInvariant()}" : SystemResources.ClassicResourceName;

    /// <summary>Selects another theme and lets every element find its theme style again, as a change of the Windows visual style does.</summary>
    /// <param name="themeName">The theme name, or null for the system theme.</param>
    /// <param name="themeColor">The color scheme, or null for the system color scheme.</param>
    internal static void SetThemeOverride(string? themeName, string? themeColor)
    {
        lock (Gate)
        {
            _themeNameOverride = themeName;
            _themeColorOverride = themeColor;
        }

        SystemResources.OnThemeChanged();

        // Elements of this thread find their theme styles again now; those of other threads with their next lookup.
        ResourceDictionary.NotifyChanged();
    }
}
