// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemCommands.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Shows the menu of the frame of a window. On Windows the menu of the operating system is shown, as WPF does. Where the window
/// has no such menu, a menu with the same window commands is shown instead.
/// </summary>
internal static class WindowSystemMenu
{
    /// <summary>The header of the item that returns a window to its normal size.</summary>
    internal const string RestoreHeader = "Restore";

    /// <summary>The header of the item that minimizes a window.</summary>
    internal const string MinimizeHeader = "Minimize";

    /// <summary>The header of the item that maximizes a window.</summary>
    internal const string MaximizeHeader = "Maximize";

    /// <summary>The header of the item that closes a window.</summary>
    internal const string CloseHeader = "Close";

    /// <summary>The tracking option that returns the chosen command instead of sending it.</summary>
    private const uint TrackReturnCommand = 0x0100;

    /// <summary>The message that carries a command of the frame of a window.</summary>
    private const uint SystemCommandMessage = 0x0112;

    /// <summary>Shows the menu for a window. A window that is not shown has no menu, so nothing happens, as in WPF.</summary>
    /// <param name="window">The window.</param>
    /// <param name="screenLocation">The location of the menu on the screen, in device-independent units.</param>
    internal static void Show(Window window, Point screenLocation)
    {
        if (window.NativeHost is not IWindowHost { IsOpen: true } host)
        {
            return;
        }

        if (OperatingSystem.IsWindows() && host is IWin32WindowHost win32 && TryShowNative(window, win32.WindowHandle, screenLocation))
        {
            return;
        }

        var menu = Create(window);
        menu.Placement = PlacementMode.AbsolutePoint;
        menu.PlacementTarget = window;
        menu.HorizontalOffset = screenLocation.X;
        menu.VerticalOffset = screenLocation.Y;
        menu.IsOpen = true;
    }

    /// <summary>Creates the menu with the commands of a window: restore, minimize, maximize and close.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The menu.</returns>
    internal static ContextMenu Create(Window window)
    {
        var state = window.WindowState;
        var resize = window.ResizeMode;
        var menu = new ContextMenu();
        Add(menu, RestoreHeader, state != WindowState.Normal, window, SystemCommands.RestoreWindow);
        Add(menu, MinimizeHeader, resize != ResizeMode.NoResize && state != WindowState.Minimized, window, SystemCommands.MinimizeWindow);
        Add(
            menu,
            MaximizeHeader,
            resize is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip && state != WindowState.Maximized,
            window,
            SystemCommands.MaximizeWindow);
        _ = menu.Items.Add(new Separator());
        Add(menu, CloseHeader, true, window, SystemCommands.CloseWindow);
        return menu;
    }

    /// <summary>Adds an item that performs a window command.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="header">The header of the item.</param>
    /// <param name="enabled">Whether the command applies to the current state of the window.</param>
    /// <param name="window">The window.</param>
    /// <param name="action">The command.</param>
    private static void Add(ContextMenu menu, string header, bool enabled, Window window, Action<Window> action)
    {
        var item = new MenuItem { Header = header, IsEnabled = enabled };
        item.Click += (_, _) => action(window);
        _ = menu.Items.Add(item);
    }

    /// <summary>Shows the menu the operating system gives the frame of a window and performs the chosen command.</summary>
    /// <param name="window">The window.</param>
    /// <param name="handle">The handle of the window.</param>
    /// <param name="screenLocation">The location of the menu on the screen, in device-independent units.</param>
    /// <returns>Whether the window has such a menu.</returns>
    private static bool TryShowNative(Window window, nint handle, Point screenLocation)
    {
        if (handle == 0)
        {
            return false;
        }

        var menu = NativeMethods.GetSystemMenu(handle, false);
        if (menu == 0)
        {
            return false;
        }

        var device = PresentationSource.FromVisual(window)?.CompositionTarget is { } target
            ? target.TransformToDevice.Transform(screenLocation)
            : screenLocation;
        var command = NativeMethods.TrackPopupMenuEx(menu, TrackReturnCommand, (int)device.X, (int)device.Y, handle, 0);
        if (command == 0)
        {
            return true;
        }

        _ = NativeMethods.PostSystemCommand(handle, SystemCommandMessage, (nint)command, 0);
        return true;
    }
}
