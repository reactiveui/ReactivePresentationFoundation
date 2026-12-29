// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>GTK 3 places sidebar operations.</summary>
internal static partial class NativeMethods
{
    /// <summary>Creates a places sidebar.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_places_sidebar_new")]
    internal static partial nint CreateSidebar();

    /// <summary>Registers a shortcut.</summary>
    /// <param name="sidebar">The native sidebar argument.</param>
    /// <param name="file">The native file argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_places_sidebar_add_shortcut")]
    internal static partial void RegisterPlace(nint sidebar, nint file);

    /// <summary>Takes ownership of the sidebar.</summary>
    /// <param name="sidebar">The native sidebar argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_ref_sink")]
    internal static partial nint SinkSidebar(nint sidebar);

    /// <summary>Gets the row URI.</summary>
    /// <param name="row">The native row argument.</param>
    /// <param name="property">The native property argument.</param>
    /// <param name="uri">The native uri argument.</param>
    /// <param name="terminator">The native terminator argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void ReadUri(nint row, string property, out nint uri, nint terminator);
}
