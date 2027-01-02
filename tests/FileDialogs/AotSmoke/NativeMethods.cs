// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.FileDialogs.AotSmoke;

/// <summary>Direct GTK and GLib calls used by the smoke test.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the GTK dialog type.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_type")]
    internal static partial nint DialogType();

    /// <summary>Gets the dialog content box.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_content_area")]
    internal static partial nint Content(nint dialog);

    /// <summary>Lists the direct children.</summary>
    /// <param name="container">The native container argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
    internal static partial nint Children(nint container);

    /// <summary>Finds the select button.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="response">The native response argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_widget_for_response")]
    internal static partial nint ResponseButton(nint dialog, int response);

    /// <summary>Checks whether the widget accepts input.</summary>
    /// <param name="widget">The native widget argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_is_sensitive")]
    internal static partial int Sensitive(nint widget);

    /// <summary>Clicks the native button.</summary>
    /// <param name="button">The native button argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_button_clicked")]
    internal static partial void Click(nint button);

    /// <summary>Lists GTK top-level windows.</summary>
    /// <returns>The owned list.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
    internal static partial nint Windows();

    /// <summary>Checks widget visibility.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>Nonzero if visible.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
    internal static partial int Visible(nint widget);

    /// <summary>Gets the file chooser interface type.</summary>
    /// <returns>The type identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_type")]
    internal static partial nint ChooserType();

    /// <summary>Checks the type of a GObject instance.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="type">The desired type.</param>
    /// <returns>Nonzero if compatible.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
    internal static partial int IsInstance(nint instance, nint type);

    /// <summary>Selects a filename in the chooser.</summary>
    /// <param name="chooser">The chooser.</param>
    /// <param name="name">The path.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int SetFileName(nint chooser, string name);

    /// <summary>Gets selected filenames.</summary>
    /// <param name="chooser">The chooser.</param>
    /// <returns>The owned list and strings.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filenames")]
    internal static partial nint GetFileNames(nint chooser);

    /// <summary>Submits a dialog response.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="response">The response identifier.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
    internal static partial void Respond(nint dialog, int response);

    /// <summary>Gets GLib's cached user-data directory.</summary>
    /// <returns>The borrowed path.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_data_dir")]
    internal static partial nint UserDataDirectory();

    /// <summary>Frees a GLib allocation.</summary>
    /// <param name="value">The allocation.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
    internal static partial void Free(nint value);

    /// <summary>Frees a singly linked list.</summary>
    /// <param name="list">The list.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_slist_free")]
    internal static partial void FreeList(nint list);

    /// <summary>Frees a doubly linked list.</summary>
    /// <param name="list">The list.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
    internal static partial void FreeWindows(nint list);
}
