// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK APIs used while a folder chooser prepares its startup state.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the focus widget of a GTK window.</summary>
    /// <param name="window">The GTK window.</param>
    /// <returns>The borrowed focus widget, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_window_get_focus")]
    internal static partial nint GetStartupFocus(nint window);

    /// <summary>Reads the symbol from a GDK key event.</summary>
    /// <param name="keyEvent">The borrowed event.</param>
    /// <param name="keyval">The key symbol.</param>
    /// <returns>Nonzero when the event has a key symbol.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_keyval")]
    internal static partial int GetStartupKeyValue(nint keyEvent, out uint keyval);

    /// <summary>Gets the timestamp of a GDK event.</summary>
    /// <param name="keyEvent">The borrowed event.</param>
    /// <returns>The event timestamp, or zero when unavailable.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_time")]
    internal static partial uint GetStartupEventTime(nint keyEvent);

    /// <summary>Reads the hardware key code from a GDK event.</summary>
    /// <param name="keyEvent">The borrowed event.</param>
    /// <param name="keycode">The hardware key code.</param>
    /// <returns>Nonzero when the code is available.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_keycode")]
    internal static partial int GetStartupKeyCode(nint keyEvent, out ushort keycode);

    /// <summary>Gets the Xlib display behind a GDK X11 display.</summary>
    /// <param name="display">The borrowed GDK display.</param>
    /// <returns>The borrowed Xlib display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_display_get_xdisplay")]
    internal static partial nint GetStartupXDisplay(nint display);

    /// <summary>Reads the 256-key state bitmap from an X11 display.</summary>
    /// <param name="display">The borrowed Xlib display.</param>
    /// <param name="keys">A 32-byte destination.</param>
    /// <returns>The Xlib status.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libX11.so.6", EntryPoint = "XQueryKeymap")]
    internal static unsafe partial int QueryStartupXKeys(nint display, byte* keys);

    /// <summary>Counts X events already read from the server.</summary>
    /// <param name="display">The borrowed Xlib display.</param>
    /// <param name="mode">The Xlib queue mode.</param>
    /// <returns>The number of queued events.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libX11.so.6", EntryPoint = "XEventsQueued")]
    internal static partial int CountStartupXEvents(nint display, int mode);

    /// <summary>Gets the GTK container type.</summary>
    /// <returns>The container type identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_container_get_type")]
    internal static partial nuint GetStartupContainerType();

    /// <summary>Gets the children of a GTK container.</summary>
    /// <param name="container">The GTK container.</param>
    /// <returns>An owned list of borrowed widgets.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_container_get_children")]
    internal static partial nint GetStartupChildren(nint container);

    /// <summary>Frees a GTK child list.</summary>
    /// <param name="list">The owned list.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_list_free")]
    internal static partial void FreeStartupChildren(nint list);

    /// <summary>Prevents or permits show-all to show a widget.</summary>
    /// <param name="widget">The widget.</param>
    /// <param name="prevent">Nonzero to exclude it from show-all.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_set_no_show_all")]
    internal static partial void SetStartupNoShowAll(nint widget, int prevent);

    /// <summary>Reads whether show-all excludes a widget.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>Nonzero if show-all excludes the widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_no_show_all")]
    internal static partial int GetStartupNoShowAll(nint widget);

    /// <summary>Shows one widget without changing its children.</summary>
    /// <param name="widget">The widget.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_show")]
    internal static partial void ShowStartupWidget(nint widget);

    /// <summary>Stops a response signal before its default handler.</summary>
    /// <param name="instance">The signal instance.</param>
    /// <param name="name">The signal name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_stop_emission_by_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void StopStartupEmission(nint instance, string name);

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
