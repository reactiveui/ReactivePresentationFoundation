// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Appearance/WindowBackdropManager.cs.
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Draws the system backdrop behind a window and sets its dark title bar through the desktop window manager, as <c>WindowBackdropManager</c> of WPF does.</summary>
/// <param name="api">The calls into the desktop window manager.</param>
internal sealed class WindowsBackdrop(IWindowsDwmApi api)
{
    /// <summary>The <c>DWMWA_USE_IMMERSIVE_DARK_MODE</c> attribute.</summary>
    internal const uint UseImmersiveDarkMode = 20;

    /// <summary>The <c>DWMWA_SYSTEMBACKDROP_TYPE</c> attribute.</summary>
    internal const uint SystemBackdropType = 38;

    /// <summary>The <c>DWMSBT_NONE</c> value.</summary>
    internal const int BackdropNone = 1;

    /// <summary>The <c>DWMSBT_MAINWINDOW</c> value, Mica.</summary>
    internal const int BackdropMainWindow = 2;

    /// <summary>The <c>DWMSBT_TRANSIENTWINDOW</c> value, acrylic.</summary>
    internal const int BackdropTransientWindow = 3;

    /// <summary>The <c>DWMSBT_TABBEDWINDOW</c> value, Mica Alt.</summary>
    internal const int BackdropTabbedWindow = 4;

    /// <summary>The build number of Windows 11, the first that has the dark title bar attribute and Mica.</summary>
    internal const int Windows11Build = 22_000;

    /// <summary>The build number of Windows 11 22H2, the first that sets the system backdrop type.</summary>
    internal const int Windows11Build22H2 = 22_621;

    /// <summary>The build number of Windows 7, the first with the desktop window manager frame that glass needs.</summary>
    private const int Windows7Build = 7600;

    /// <summary>Gets the instance that calls the desktop window manager of this machine.</summary>
    internal static WindowsBackdrop Shared { get; } = new(Win32DwmApi.Instance);

    /// <summary>Maps a backdrop to the <c>DWM_SYSTEMBACKDROP_TYPE</c> that WPF sets for it.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>The system backdrop type.</returns>
    internal static int BackdropOf(WindowBackdropKind kind) => kind switch
    {
        WindowBackdropKind.Auto or WindowBackdropKind.TabbedWindow => BackdropTabbedWindow,
        WindowBackdropKind.MainWindow => BackdropMainWindow,
        WindowBackdropKind.TransientWindow => BackdropTransientWindow,
        _ => BackdropNone,
    };

    /// <summary>Tells whether the system can draw a backdrop.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether it is supported, by the build of the operating system as WPF checks it.</returns>
    internal bool IsSupported(WindowBackdropKind kind) => kind switch
    {
        WindowBackdropKind.Auto or WindowBackdropKind.TabbedWindow => api.BuildNumber >= Windows11Build22H2,
        WindowBackdropKind.MainWindow => api.BuildNumber >= Windows11Build,
        WindowBackdropKind.TransientWindow => api.BuildNumber >= Windows7Build,
        WindowBackdropKind.None => true,
        _ => false,
    };

    /// <summary>Draws a backdrop behind a window, or removes it: the glass is extended over the whole window and the backdrop type is set.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether the system accepted the backdrop. A system older than Windows 11 22H2 does not.</returns>
    internal bool SetBackdrop(nint window, WindowBackdropKind kind)
    {
        if (window == 0 || api.BuildNumber < Windows11Build22H2 || !IsSupported(kind))
        {
            return false;
        }

        var margins = kind == WindowBackdropKind.None ? default : DwmMargins.SheetOfGlass;
        _ = api.ExtendFrameIntoClientArea(window, margins);
        return api.SetWindowAttribute(window, SystemBackdropType, BackdropOf(kind)) == 0;
    }

    /// <summary>Switches the title bar of a window to the dark mode, or back.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the system accepted the mode. A system older than Windows 11 does not.</returns>
    internal bool SetImmersiveDarkMode(nint window, bool useDarkMode) =>
        window != 0 && api.BuildNumber >= Windows11Build && api.SetWindowAttribute(window, UseImmersiveDarkMode, useDarkMode ? 1 : 0) == 0;
}
