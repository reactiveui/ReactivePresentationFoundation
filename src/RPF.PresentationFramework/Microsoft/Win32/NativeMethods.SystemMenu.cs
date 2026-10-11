// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the APIs that show the menu of a window frame on Windows.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the menu of the frame of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="revert">True to reset the menu to its default state.</param>
    /// <returns>The borrowed menu, or zero when the window has none.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    internal static partial nint GetSystemMenu(nint window, [MarshalAs(UnmanagedType.Bool)] bool revert);

    /// <summary>Shows a menu at a screen location and waits until it closes.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="flags">The tracking options.</param>
    /// <param name="x">The horizontal screen position in device pixels.</param>
    /// <param name="y">The vertical screen position in device pixels.</param>
    /// <param name="window">The window that owns the menu.</param>
    /// <param name="parameters">An area the menu must not cover, or zero.</param>
    /// <returns>The chosen command when the options ask for it; otherwise zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    internal static partial uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint parameters);

    /// <summary>Queues a message for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>True when the message was queued.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool PostSystemCommand(nint window, uint message, nint wordParameter, nint longParameter);
}
