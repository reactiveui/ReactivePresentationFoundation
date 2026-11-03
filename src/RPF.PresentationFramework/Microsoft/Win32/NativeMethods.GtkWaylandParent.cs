// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the GTK Wayland foreign-parent ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Realizes the GTK top-level widget.</summary>
    /// <param name="widget">The GTK widget.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_realize")]
    internal static partial void RealizeWaylandParentWidget(nint widget);

    /// <summary>Gets the borrowed GDK window associated with the widget.</summary>
    /// <param name="widget">The GTK widget.</param>
    /// <returns>The borrowed GDK window, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_window")]
    internal static partial nint GetWaylandParentWindow(nint widget);

    /// <summary>Gets the GDK Wayland window type.</summary>
    /// <returns>The native GType.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_window_get_type")]
    internal static partial nuint GetWaylandWindowType();

    /// <summary>Tests an object's GType.</summary>
    /// <param name="instance">The object instance.</param>
    /// <param name="type">The GType to test.</param>
    /// <returns>Nonzero if the instance has the specified type.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
    internal static partial int IsInstanceOf(nint instance, nuint type);

    /// <summary>Imports an xdg-foreign handle as a transient parent.</summary>
    /// <param name="window">The GDK Wayland window.</param>
    /// <param name="parentHandle">The raw exported handle.</param>
    /// <returns>Nonzero if the handle was accepted.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_window_set_transient_for_exported", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int SetTransientForExported(nint window, string parentHandle);
}
