// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (UpdateHwndState, DragMove).
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Minimizes, maximizes, restores and moves the window.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>The SW_MAXIMIZE show command.</summary>
    private const int ShowMaximize = 3;

    /// <summary>The SW_MINIMIZE show command.</summary>
    private const int ShowMinimize = 6;

    /// <summary>The SW_RESTORE show command.</summary>
    private const int ShowRestore = 9;

    /// <summary>The WM_NCLBUTTONDOWN message.</summary>
    private const uint NonClientLeftButtonDown = 0x00A1;

    /// <summary>The HTCAPTION hit test code.</summary>
    private const nuint HitCaption = 2;

    /// <summary>Reads whether the window is minimized, maximized or normal.</summary>
    /// <returns>The state.</returns>
    internal WindowState State()
    {
        if (Handle == 0)
        {
            return WindowState.Normal;
        }

        if (UnsafeNativeMethods.IsIconic(Handle) != 0)
        {
            return WindowState.Minimized;
        }

        return UnsafeNativeMethods.IsZoomed(Handle) != 0 ? WindowState.Maximized : WindowState.Normal;
    }

    /// <summary>Minimizes, maximizes or restores the window.</summary>
    /// <param name="state">The requested state.</param>
    internal void SetState(WindowState state)
    {
        if (Handle == 0)
        {
            return;
        }

        var command = state switch
        {
            WindowState.Minimized => ShowMinimize,
            WindowState.Maximized => ShowMaximize,
            _ => ShowRestore,
        };
        _ = UnsafeNativeMethods.ShowWindow(Handle, command);
    }

    /// <summary>Starts the system move loop from the pointer press in progress, as a drag of the caption does.</summary>
    /// <returns>Whether the move loop ran.</returns>
    internal bool BeginMove()
    {
        if (Handle == 0 || !LeftButtonDown)
        {
            return false;
        }

        _ = UnsafeNativeMethods.ReleaseCapture();
        _ = UnsafeNativeMethods.SendMessage(Handle, NonClientLeftButtonDown, HitCaption, 0);
        return true;
    }
}
