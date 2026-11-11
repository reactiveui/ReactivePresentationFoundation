// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the Windows message box and GTK window entry points the message box presenter uses.</summary>
internal static partial class NativeMethods
{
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
