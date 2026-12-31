// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the calls that place the child windows an HwndHost hosts; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Reads a system color requested by a text service.</summary>
    /// <param name="index">The Win32 color index.</param>
    /// <returns>A Win32 color reference.</returns>
    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetSysColor(int index);

    /// <summary>Tells whether a handle identifies an existing window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero if the window exists.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsWindow(nint window);

    /// <summary>Gets the parent of a child window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The parent, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetParent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetParent(nint window);

    /// <summary>Changes the parent of a child window.</summary>
    /// <param name="window">The child window.</param>
    /// <param name="parent">The new parent, zero for the desktop or HWND_MESSAGE for a message-only window.</param>
    /// <returns>The previous parent, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetParent", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetParent(nint window, nint parent);

    /// <summary>Shows or hides a window without waiting for the thread that owns it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">The show command.</param>
    /// <returns>Nonzero if the request was posted.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ShowWindowAsync")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int PostShowWindow(nint window, int command);

    /// <summary>Enables or disables input for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="enable">Nonzero to enable.</param>
    /// <returns>Nonzero if the window was disabled before.</returns>
    [LibraryImport("user32.dll", EntryPoint = "EnableWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int EnableWindow(nint window, int enable);

    /// <summary>Gives keyboard focus to a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The window that had focus, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetFocus", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetFocus(nint window);

    /// <summary>Gets the window that has keyboard focus on the calling thread.</summary>
    /// <returns>The window, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetFocus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetFocus();

    /// <summary>Tells whether a window is a child or descendant of another.</summary>
    /// <param name="parent">The ancestor window.</param>
    /// <param name="window">The window to test.</param>
    /// <returns>Nonzero if the window is a descendant.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsChild")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsChild(nint parent, nint window);

    /// <summary>Limits the visible area of a window to a region; the system owns the region afterwards.</summary>
    /// <param name="window">The window.</param>
    /// <param name="region">The region, or zero to remove the limit.</param>
    /// <param name="redraw">Nonzero to redraw the window.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowRgn")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetWindowRgn(nint window, nint region, int redraw);

    /// <summary>Gets the thread that created a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="processId">Receives the process.</param>
    /// <returns>The thread.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetWindowThreadProcessId(nint window, uint* processId);

    /// <summary>Gets the identifier of the calling thread.</summary>
    /// <returns>The thread.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetCurrentThreadId();

    /// <summary>Creates a rectangular region.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge, exclusive.</param>
    /// <param name="bottom">The bottom edge, exclusive.</param>
    /// <returns>The region, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateRectRgn")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateRectRgn(int left, int top, int right, int bottom);
}
