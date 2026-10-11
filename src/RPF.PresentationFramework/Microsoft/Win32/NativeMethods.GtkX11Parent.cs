// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the GTK X11 foreign-parent ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the display associated with a GDK window.</summary>
    /// <param name="window">The borrowed GDK window.</param>
    /// <returns>The borrowed display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_display")]
    internal static partial nint GetParentDisplay(nint window);

    /// <summary>Gets the GDK X11 display type.</summary>
    /// <returns>The native GType.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_display_get_type")]
    internal static partial nuint GetX11DisplayType();

    /// <summary>Gets the borrowed canonical display name.</summary>
    /// <param name="display">The borrowed display.</param>
    /// <returns>The borrowed UTF-8 name.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_name")]
    internal static partial nint GetParentDisplayName(nint display);

    /// <summary>Begins trapping asynchronous X errors for this display.</summary>
    /// <param name="display">The borrowed X11 display.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_display_error_trap_push")]
    internal static partial void PushX11ErrorTrap(nint display);

    /// <summary>Synchronizes and returns the trapped X error, if any.</summary>
    /// <param name="display">The borrowed X11 display.</param>
    /// <returns>The X error code, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_display_error_trap_pop")]
    internal static partial int PopX11ErrorTrap(nint display);

    /// <summary>Creates a transfer-full GDK wrapper around a foreign X11 window.</summary>
    /// <param name="display">The borrowed X11 display.</param>
    /// <param name="windowId">The foreign XID.</param>
    /// <returns>The owned wrapper, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_window_foreign_new_for_display")]
    internal static partial nint CreateForeignX11Window(nint display, nuint windowId);

    /// <summary>Sets the transient parent of a GDK window.</summary>
    /// <param name="window">The borrowed chooser window.</param>
    /// <param name="parent">The borrowed foreign parent wrapper.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_set_transient_for")]
    internal static partial void SetTransientFor(nint window, nint parent);

    /// <summary>Releases an owned GObject reference.</summary>
    /// <param name="instance">The owned GObject.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
    internal static partial void UnrefParent(nint instance);
}
