// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Maps the Win32 style bits of a window source to the chrome of a Cocoa window. It uses no AppKit type, so it is tested on every platform.</summary>
internal static class MacSourceChrome
{
    /// <summary>Maps the style bits: a title bar from WS_CAPTION, a sizing border from WS_THICKFRAME, minimising from WS_MINIMIZEBOX,
    /// no dock tile from WS_EX_TOOLWINDOW, transparency from per-pixel opacity.</summary>
    /// <param name="creation">The description of the window.</param>
    /// <param name="isChild">Whether the window is attached to a parent window, so it has no chrome.</param>
    /// <returns>The chrome.</returns>
    internal static NativeWindowChrome Of(NativeHwndSourceCreation creation, bool isChild)
    {
        if (isChild)
        {
            return new(WindowStyle.None, ResizeMode.NoResize, false, creation.UsesPerPixelOpacity);
        }

        var style = creation.HasCaption ? WindowStyle.SingleBorderWindow : WindowStyle.None;
        return new(style, ResizeOf(creation), !creation.IsToolWindow, creation.UsesPerPixelOpacity);
    }

    /// <summary>Chooses how the user can resize the window.</summary>
    /// <param name="creation">The description of the window.</param>
    /// <returns>The resize mode.</returns>
    private static ResizeMode ResizeOf(NativeHwndSourceCreation creation)
    {
        if (creation.IsResizable)
        {
            return ResizeMode.CanResize;
        }

        return (creation.Style & NativeHwndSourceCreation.MinimizeBoxStyle) != 0 ? ResizeMode.CanMinimize : ResizeMode.NoResize;
    }
}
