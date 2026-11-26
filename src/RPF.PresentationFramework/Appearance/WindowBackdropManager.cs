// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Appearance/WindowBackdropManager.cs.
namespace System.Windows.Appearance;

/// <summary>
/// Sets the backdrop of a window and the dark mode of its title bar, when the Fluent theme is in use. What WPF does through the compositor of Windows
/// (Mica and acrylic behind the window, the dark title bar) is platform bound: a platform host installs handlers on <see cref="BackdropHandler"/>,
/// <see cref="BackdropSupport"/> and <see cref="DarkModeHandler"/>, and without them the calls do nothing.
/// </summary>
internal static class WindowBackdropManager
{
    /// <summary>The name of the switch that turns the backdrop of the Fluent theme off.</summary>
    private const string DisableBackdropSwitch = "Switch.System.Windows.Appearance.DisableFluentThemeWindowBackdrop";

    /// <summary>Gets or sets the handler that sets the backdrop of a window, which takes the window and the name of the backdrop type.</summary>
    internal static Func<Window, string, bool>? BackdropHandler { get; set; }

    /// <summary>Gets or sets the handler that tells whether the platform supports a backdrop, which takes the name of the backdrop type.</summary>
    internal static Func<string, bool>? BackdropSupport { get; set; }

    /// <summary>Gets or sets the handler that switches the title bar of a window to the dark mode or back, which takes the window and the mode.</summary>
    internal static Func<Window, bool, bool>? DarkModeHandler { get; set; }

    /// <summary>Gets a value indicating whether the backdrop is not switched off by the application.</summary>
    internal static bool IsBackdropEnabled => !AppContext.TryGetSwitch(DisableBackdropSwitch, out var disabled) || !disabled;

    /// <summary>Tells whether the platform supports a backdrop.</summary>
    /// <param name="backdropType">The backdrop.</param>
    /// <returns>Whether it is supported; <see cref="WindowBackdropType.None"/> always is.</returns>
    internal static bool IsSupported(WindowBackdropType backdropType) =>
        backdropType == WindowBackdropType.None || (BackdropSupport?.Invoke(backdropType.ToString()) ?? false);

    /// <summary>Sets the backdrop of a window, when the window has a Fluent theme and the platform supports the backdrop.</summary>
    /// <param name="window">The window.</param>
    /// <param name="backdropType">The backdrop.</param>
    /// <returns>Whether the backdrop was set.</returns>
    internal static bool SetBackdrop(Window window, WindowBackdropType backdropType)
    {
        if (BackdropHandler is not { } handler || window.AllowsTransparency || !IsSupported(backdropType) || !IsBackdropEnabled)
        {
            return false;
        }

        if (!ThemeManager.IsFluentThemeEnabled && window.ThemeKind == ThemeModeKind.None)
        {
            return false;
        }

        return handler(window, backdropType.ToString());
    }

    /// <summary>Switches the title bar of a window to the dark mode through the platform.</summary>
    /// <param name="window">The window.</param>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the mode was changed.</returns>
    internal static bool SetImmersiveDarkMode(Window window, bool useDarkMode) => DarkModeHandler?.Invoke(window, useDarkMode) ?? false;
}
