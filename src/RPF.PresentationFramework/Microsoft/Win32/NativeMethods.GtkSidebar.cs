// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>GTK 3 places sidebar operations.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the places sidebar type.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_places_sidebar_get_type")]
    internal static partial nuint SidebarType();

    /// <summary>Gets the list box type.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_get_type")]
    internal static partial nuint SidebarListType();

    /// <summary>Gets a borrowed list row.</summary>
    /// <param name="list">The native list argument.</param>
    /// <param name="index">The native index argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_get_row_at_index")]
    internal static partial nint SidebarRowAt(nint list, int index);

    /// <summary>Inserts a row using GTK sorting.</summary>
    /// <param name="list">The native list argument.</param>
    /// <param name="row">The native row argument.</param>
    /// <param name="position">The native position argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_insert")]
    internal static partial void InsertSidebarRow(nint list, nint row, int position);

    /// <summary>Detaches a row.</summary>
    /// <param name="list">The native list argument.</param>
    /// <param name="row">The native row argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_container_remove")]
    internal static partial void RemoveSidebarRow(nint list, nint row);

    /// <summary>Checks selection before moving a row.</summary>
    /// <param name="row">The native row argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_row_is_selected")]
    internal static partial int SidebarRowSelected(nint row);

    /// <summary>Restores selection after moving a row.</summary>
    /// <param name="list">The native list argument.</param>
    /// <param name="row">The native row argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_select_row")]
    internal static partial void SelectSidebarRow(nint list, nint row);

    /// <summary>Looks up a registered row type.</summary>
    /// <param name="name">The native name argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_type_from_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nuint SidebarTypeByName(string name);

    /// <summary>Reads the GTK 3 sidebar row metadata.</summary>
    /// <param name="row">The native row argument.</param>
    /// <param name="sectionName">The native sectionName argument.</param>
    /// <param name="section">The native section argument.</param>
    /// <param name="typeName">The native typeName argument.</param>
    /// <param name="kind">The native kind argument.</param>
    /// <param name="orderName">The native orderName argument.</param>
    /// <param name="order">The native order argument.</param>
    /// <param name="terminator">The native terminator argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SidebarProperties(nint row, string sectionName, out int section, string typeName, out int kind, string orderName, out int order, nint terminator);

    /// <summary>Gets the current row position.</summary>
    /// <param name="row">The native row argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_list_box_row_get_index")]
    internal static partial int SidebarIndex(nint row);
}
