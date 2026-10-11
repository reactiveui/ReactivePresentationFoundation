// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the Windows message box and GTK window entry points the message box presenter uses.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the focused window on the calling thread.</summary>
    /// <returns>The focused window handle.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    internal static partial nint GetFocus();

    /// <summary>Sets focus to a window on the calling thread.</summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The previously focused window.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    internal static partial nint SetFocus(nint window);

    /// <summary>Checks whether a window handle is valid.</summary>
    /// <param name="window">The window handle.</param>
    /// <returns>Whether the handle identifies a window.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsWindow(nint window);

    /// <summary>Gets the length of a window title.</summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The title length in characters.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    internal static partial int GetWindowTextLength(nint window);

    /// <summary>Copies a window title into a buffer.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="text">The destination buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of characters copied.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW")]
    internal static unsafe partial int GetWindowText(nint window, char* text, int capacity);

    /// <summary>Calls MessageBoxW.</summary>
    /// <param name="owner">The owner HWND, or zero.</param>
    /// <param name="text">The message text.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="type">The combined button, icon, default button and option flags.</param>
    /// <returns>The Win32 button identifier, or zero on failure.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int ShowMessageBox(nint owner, string text, string caption, int type);

    /// <summary>Calls gtk_window_set_title.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="title">The title text.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_window_set_title", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetTitle(nint window, string title);

    /// <summary>Calls gtk_widget_set_direction.</summary>
    /// <param name="widget">The native widget.</param>
    /// <param name="direction">The GTK text direction.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_set_direction")]
    internal static partial void SetDirection(nint widget, int direction);
}
