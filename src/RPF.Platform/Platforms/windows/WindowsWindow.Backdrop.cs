// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Appearance/WindowBackdropManager.cs.
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Draws the system backdrop behind the window and switches its title bar to the dark mode.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>The backdrop that the window has; the glass of a chrome follows it while it is not <see cref="WindowBackdropKind.None"/>.</summary>
    private WindowBackdropKind _backdrop = WindowBackdropKind.None;

    /// <summary>Gets a value indicating whether what is behind the window shows through the transparent pixels of its frames: a backdrop or extended glass.</summary>
    internal bool ShowsBehind => _backdrop != WindowBackdropKind.None || _glassEnabled;

    /// <summary>Draws a backdrop behind the window, or removes it, and keeps the glass of a window chrome consistent with it.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether the system accepted the backdrop.</returns>
    internal bool SetBackdrop(WindowBackdropKind kind)
    {
        if (!WindowsBackdrop.Shared.SetBackdrop(Handle, kind))
        {
            return false;
        }

        _backdrop = kind;
        if (kind == WindowBackdropKind.None && _customFrame is not null)
        {
            UpdateFrameState(force: true);
        }

        return true;
    }

    /// <summary>Switches the title bar of the window to the dark mode, or back.</summary>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the system accepted the mode.</returns>
    internal bool SetImmersiveDarkMode(bool useDarkMode) => WindowsBackdrop.Shared.SetImmersiveDarkMode(Handle, useDarkMode);
}
