// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK folder-dialog composition calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Creates a dialog whose responses are owned by RPF.</summary>
    /// <returns>The new GTK dialog.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_new")]
    internal static partial nint CreateFolderDialog();

    /// <summary>Creates a chooser without the file-chooser dialog's response handler.</summary>
    /// <param name="action">The chooser action.</param>
    /// <returns>The new chooser widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_widget_new")]
    internal static partial nint CreateFolderChooser(int action);

    /// <summary>Gets the dialog's content box.</summary>
    /// <param name="dialog">The GTK dialog.</param>
    /// <returns>The borrowed content box.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_get_content_area")]
    internal static partial nint GetDialogContent(nint dialog);

    /// <summary>Sets the top-level title.</summary>
    /// <param name="dialog">The GTK window.</param>
    /// <param name="title">The title.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_window_set_title", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetWindowTitle(nint dialog, string title);

    /// <summary>Emits a response on the dialog owned by RPF.</summary>
    /// <param name="dialog">The GTK dialog.</param>
    /// <param name="response">The response identifier.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_response")]
    internal static partial void Respond(nint dialog, int response);
}
