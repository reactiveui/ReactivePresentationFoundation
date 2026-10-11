// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows a presentation host to draw the backdrop of a window and to switch its title bar to the dark mode. This interface is an RPF addition to WPF.</summary>
public interface IWindowBackdropHost
{
    /// <summary>Tells whether the host can draw a backdrop.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether the host supports it.</returns>
    bool IsBackdropSupported(WindowBackdropKind kind);

    /// <summary>Draws a backdrop behind the window, or removes it.</summary>
    /// <param name="kind">The backdrop; <see cref="WindowBackdropKind.None"/> removes it.</param>
    /// <returns>Whether the backdrop was set.</returns>
    bool SetBackdrop(WindowBackdropKind kind);

    /// <summary>Switches the title bar of the window to the dark mode or back.</summary>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the mode was changed.</returns>
    bool SetImmersiveDarkMode(bool useDarkMode);
}
