// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK APIs used while a folder chooser prepares its startup state.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the parent of a GTK widget.</summary>
    /// <param name="widget">The GTK widget.</param>
    /// <returns>The borrowed parent widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_parent")]
    internal static partial nint GetStartupParent(nint widget);

    /// <summary>Gets the native type of GTK's file chooser widget.</summary>
    /// <returns>The GTK type identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_widget_get_type")]
    internal static partial nuint GetFileChooserWidgetType();

    /// <summary>Gets the borrowed widget for a dialog response.</summary>
    /// <param name="dialog">The GTK dialog.</param>
    /// <param name="response">The response identifier.</param>
    /// <returns>The associated widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_get_widget_for_response")]
    internal static partial nint GetResponseWidget(nint dialog, int response);

    /// <summary>Gets the widget's own sensitivity setting.</summary>
    /// <param name="widget">The GTK widget.</param>
    /// <returns>Nonzero when the widget is sensitive.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_sensitive")]
    internal static partial int GetWidgetSensitive(nint widget);

    /// <summary>Sets the widget's sensitivity.</summary>
    /// <param name="widget">The GTK widget.</param>
    /// <param name="sensitive">Nonzero to enable input.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_set_sensitive")]
    internal static partial void SetWidgetSensitive(nint widget, int sensitive);

    /// <summary>Sets the sensitivity of widgets associated with a response.</summary>
    /// <param name="dialog">The GTK dialog.</param>
    /// <param name="response">The response identifier.</param>
    /// <param name="sensitive">Nonzero to enable input.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_set_response_sensitive")]
    internal static partial void SetResponseSensitive(nint dialog, int response, int sensitive);
}
