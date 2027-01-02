// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>GTK 3 places sidebar operations.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the row URI.</summary>
    /// <param name="row">The native row argument.</param>
    /// <param name="property">The native property argument.</param>
    /// <param name="uri">The native uri argument.</param>
    /// <param name="terminator">The native terminator argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void ReadUri(nint row, string property, out nint uri, nint terminator);

    /// <summary>Gets desktop visibility.</summary>
    /// <param name="sidebar">The native sidebar argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_places_sidebar_get_show_desktop")]
    internal static partial int ShowDesktop(nint sidebar);

    /// <summary>Sets desktop visibility.</summary>
    /// <param name="sidebar">The native sidebar argument.</param>
    /// <param name="show">The native show argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_places_sidebar_set_show_desktop")]
    internal static partial void ShowDesktop(nint sidebar, int show);

    /// <summary>Activates a GTK row.</summary>
    /// <param name="list">The native list argument.</param>
    /// <param name="signal">The native signal argument.</param>
    /// <param name="row">The native row argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void ActivateRow(nint list, string signal, nint row);
}
