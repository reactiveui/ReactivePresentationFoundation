// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 system menu calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>Gets the menu of the frame of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="revert">Nonzero to reset the menu to its default state.</param>
    /// <returns>The borrowed menu, or zero when the window has none.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetSystemMenu")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetSystemMenu(nint window, int revert);

    /// <summary>Enables, disables or grays an item of a menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="command">The command of the item.</param>
    /// <param name="flags">The <c>MF_*</c> flags.</param>
    /// <returns>The previous state of the item, or -1 when there is no such item.</returns>
    [LibraryImport("user32.dll", EntryPoint = "EnableMenuItem")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int EnableMenuItem(nint menu, uint command, uint flags);

    /// <summary>Shows a menu at a screen position and waits until it closes.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="flags">The tracking options.</param>
    /// <param name="x">The horizontal screen position in device pixels.</param>
    /// <param name="y">The vertical screen position in device pixels.</param>
    /// <param name="window">The window that owns the menu.</param>
    /// <param name="parameters">An area the menu must not cover, or zero.</param>
    /// <returns>The chosen command when the options ask for it; otherwise zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "TrackPopupMenuEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint parameters);

    /// <summary>Queues a message for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>Nonzero when the message was queued.</returns>
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int PostMessage(nint window, uint message, nuint wordParameter, nint longParameter);
}
