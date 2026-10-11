// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK 3 and GLib file-dialog ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>The GTK 3 runtime library.</summary>
    private const string Gtk = "libgtk-3.so.0";

    /// <summary>The GObject runtime library.</summary>
    private const string GObject = "libgobject-2.0.so.0";

    /// <summary>The GLib runtime library.</summary>
    private const string GLib = "libglib-2.0.so.0";

    /// <summary>Calls gtk_init_check.</summary>
    /// <param name="argc">The native argc argument.</param>
    /// <param name="argv">The native argv argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_init_check")]
    internal static partial int Initialize(nint argc, nint argv);

    /// <summary>Calls gtk_file_chooser_dialog_new.</summary>
    /// <param name="title">The native title argument.</param>
    /// <param name="parent">The native parent argument.</param>
    /// <param name="action">The native action argument.</param>
    /// <param name="firstButton">The native firstButton argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_dialog_new", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint CreateFileDialog(string title, nint parent, int action, nint firstButton);

    /// <summary>Calls gtk_dialog_add_button.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="text">The native text argument.</param>
    /// <param name="response">The native response argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_add_button", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint AddButton(nint dialog, string text, int response);

    /// <summary>Calls gtk_dialog_set_default_response.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="response">The native response argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_dialog_set_default_response")]
    internal static partial void DefaultResponse(nint dialog, int response);

    /// <summary>Calls gtk_window_set_modal.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="modal">The native modal argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_window_set_modal")]
    internal static partial void Modal(nint dialog, int modal);

    /// <summary>Calls gtk_window_present.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_window_present")]
    internal static partial void Present(nint dialog);

    /// <summary>Calls gtk_widget_show_all.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_show_all")]
    internal static partial void ShowAll(nint dialog);

    /// <summary>Calls gtk_widget_hide.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_hide")]
    internal static partial void Hide(nint dialog);

    /// <summary>Gets whether the native widget is currently mapped.</summary>
    /// <param name="dialog">The native widget.</param>
    /// <returns>Nonzero when the widget is mapped.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_mapped")]
    internal static partial int IsMapped(nint dialog);

    /// <summary>Calls gtk_widget_destroy.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_destroy")]
    internal static partial void Destroy(nint dialog);

    /// <summary>Calls gtk_events_pending.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_events_pending")]
    internal static partial int EventsPending();

    /// <summary>Checks whether GDK has queued native events.</summary>
    /// <returns>Nonzero when GDK reports pending events.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_events_pending")]
    internal static partial int GdkEventsPending();

    /// <summary>Calls gtk_main_iteration_do.</summary>
    /// <param name="blocking">The native blocking argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_main_iteration_do")]
    internal static partial int Iterate(int blocking);

    /// <summary>Adds a default-priority idle source to the default GLib context.</summary>
    /// <param name="callback">The rooted native callback.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>The source identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_idle_add")]
    internal static partial uint AddIdle(nint callback, nint data);

    /// <summary>Adds an idle source with an explicit priority to the default GLib context.</summary>
    /// <param name="priority">The GLib source priority.</param>
    /// <param name="callback">The rooted native callback.</param>
    /// <param name="data">The callback data.</param>
    /// <param name="notify">The optional destroy callback.</param>
    /// <returns>The source identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_idle_add_full")]
    internal static partial uint AddIdleWithPriority(int priority, nint callback, nint data, nint notify);

    /// <summary>Removes a pending source from the default GLib context.</summary>
    /// <param name="source">The pending source identifier.</param>
    /// <returns>Nonzero when the source was removed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_source_remove")]
    internal static partial int RemoveSource(uint source);

    /// <summary>Calls gtk_file_chooser_set_select_multiple.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="multiple">The native multiple argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_select_multiple")]
    internal static partial void Multiple(nint dialog, int multiple);

    /// <summary>Calls gtk_file_chooser_set_show_hidden.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="hidden">The native hidden argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_show_hidden")]
    internal static partial void ShowHidden(nint dialog, int hidden);

    /// <summary>Gets the chooser's current hidden-entry visibility.</summary>
    /// <param name="dialog">The native file chooser.</param>
    /// <returns>Nonzero when hidden entries are shown.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_show_hidden")]
    internal static partial int GetShowHidden(nint dialog);

    /// <summary>Calls gtk_file_chooser_set_local_only.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="local">The native local argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_local_only")]
    internal static partial void LocalOnly(nint dialog, int local);

    /// <summary>Calls gtk_file_chooser_set_current_folder.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="folder">The native folder argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_current_folder", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int CurrentFolder(nint dialog, string folder);

    /// <summary>Gets the chooser's current local folder as an owned GLib filename.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <returns>The allocated filename, or zero when no folder is selected.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_current_folder")]
    internal static partial nint GetCurrentFolder(nint dialog);

    /// <summary>Creates an owned GFile for a local path.</summary>
    /// <param name="path">The local path.</param>
    /// <returns>The owned GFile.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_file_new_for_path", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint CreateFolderFile(string path);

    /// <summary>Requests a folder using an existing GFile.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="folder">The requested GFile.</param>
    /// <param name="error">An optional GError output pointer.</param>
    /// <returns>Nonzero when GTK starts the request.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_current_folder_file")]
    internal static partial int SetCurrentFolderFile(nint dialog, nint folder, nint error);

    /// <summary>Gets an owned reference to the chooser's current GFile.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <returns>The referenced GFile, or zero when there is no current folder.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_current_folder_file")]
    internal static partial nint GetCurrentFolderFile(nint dialog);

    /// <summary>Calls gtk_file_chooser_set_filename.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="filename">The native filename argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int SetFileName(nint dialog, string filename);

    /// <summary>Calls gtk_file_chooser_set_current_name.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="name">The native name argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_current_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void CurrentName(nint dialog, string name);

    /// <summary>Calls gtk_file_chooser_add_shortcut_folder.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="folder">The native folder argument.</param>
    /// <param name="error">The native error argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_add_shortcut_folder", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int AddShortcut(nint dialog, string folder, out nint error);

    /// <summary>Releases a GLib error and its message.</summary>
    /// <param name="error">The owned native error.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_error_free")]
    internal static partial void FreeError(nint error);

    /// <summary>Calls gtk_file_chooser_get_filenames.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_filenames")]
    internal static partial nint GetFileNames(nint dialog);

    /// <summary>Calls gtk_file_chooser_get_filter.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_filter")]
    internal static partial nint GetFilter(nint dialog);

    /// <summary>Calls gtk_file_chooser_set_filter.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="filter">The native filter argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_filter")]
    internal static partial void SetFilter(nint dialog, nint filter);

    /// <summary>Calls gtk_file_filter_new.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_filter_new")]
    internal static partial nint CreateFilter();

    /// <summary>Calls gtk_file_filter_set_name.</summary>
    /// <param name="filter">The native filter argument.</param>
    /// <param name="name">The native name argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_filter_set_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void FilterName(nint filter, string name);

    /// <summary>Calls gtk_file_filter_add_custom.</summary>
    /// <param name="filter">The native filter argument.</param>
    /// <param name="needed">The native needed argument.</param>
    /// <param name="callback">The native callback argument.</param>
    /// <param name="data">The native data argument.</param>
    /// <param name="destroy">The native destroy argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_filter_add_custom")]
    internal static partial void FilterCustom(nint filter, int needed, nint callback, nint data, nint destroy);

    /// <summary>Calls gtk_file_chooser_add_filter.</summary>
    /// <param name="dialog">The native dialog argument.</param>
    /// <param name="filter">The native filter argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_add_filter")]
    internal static partial void AddFilter(nint dialog, nint filter);

    /// <summary>Calls gtk_message_dialog_new.</summary>
    /// <param name="parent">The native parent argument.</param>
    /// <param name="flags">The native flags argument.</param>
    /// <param name="type">The native type argument.</param>
    /// <param name="buttons">The native buttons argument.</param>
    /// <param name="format">The native format argument.</param>
    /// <param name="message">The native message argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_message_dialog_new", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint CreateMessage(nint parent, int flags, int type, int buttons, string format, string message);

    /// <summary>Calls g_signal_connect_data.</summary>
    /// <param name="instance">The native instance argument.</param>
    /// <param name="signal">The native signal argument.</param>
    /// <param name="handler">The native handler argument.</param>
    /// <param name="data">The native data argument.</param>
    /// <param name="destroy">The native destroy argument.</param>
    /// <param name="flags">The native flags argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nuint Connect(nint instance, string signal, nint handler, nint data, nint destroy, int flags);

    /// <summary>Calls g_signal_handler_disconnect.</summary>
    /// <param name="instance">The native instance argument.</param>
    /// <param name="handler">The native handler argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_handler_disconnect")]
    internal static partial void Disconnect(nint instance, nuint handler);

    /// <summary>Calls g_free.</summary>
    /// <param name="pointer">The native pointer argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_free")]
    internal static partial void Free(nint pointer);

    /// <summary>Calls g_slist_free.</summary>
    /// <param name="list">The native list argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_slist_free")]
    internal static partial void FreeList(nint list);
}
