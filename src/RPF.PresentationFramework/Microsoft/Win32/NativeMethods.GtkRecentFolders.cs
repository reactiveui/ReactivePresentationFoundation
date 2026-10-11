// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK recent-manager and GLib URI ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets GTK's borrowed default recent manager.</summary>
    /// <returns>The manager, or zero if unavailable.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_recent_manager_get_default")]
    internal static partial nint GetDefaultRecentManager();

    /// <summary>Converts an absolute Unix filename to an owned escaped URI.</summary>
    /// <param name="filename">The UTF-8 Unix filename.</param>
    /// <param name="hostname">The optional host name.</param>
    /// <param name="error">The optional error location.</param>
    /// <returns>The owned URI, or zero on failure.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_filename_to_uri", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint FilenameToUri(string filename, nint hostname, nint error);

    /// <summary>Registers a recent item synchronously with explicit metadata.</summary>
    /// <param name="manager">The borrowed manager.</param>
    /// <param name="uri">The borrowed URI.</param>
    /// <param name="data">The item metadata.</param>
    /// <returns>The GTK result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_recent_manager_add_full")]
    internal static partial int AddRecentItemFull(nint manager, nint uri, nint data);

    /// <summary>Emits the recent manager's parameterless changed signal.</summary>
    /// <param name="manager">The borrowed GTK manager.</param>
    /// <param name="signal">The native signal name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void EmitRecentChanged(nint manager, string signal);

    /// <summary>Gets the borrowed default GTK settings.</summary>
    /// <returns>The settings, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_settings_get_default")]
    internal static partial nint GetDefaultGtkSettings();

    /// <summary>Reads a boolean GObject property using the fixed arguments of g_object_get.</summary>
    /// <param name="instance">The settings object.</param>
    /// <param name="property">The property name.</param>
    /// <param name="value">The property value.</param>
    /// <param name="terminator">The required null varargs terminator.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void GetBooleanProperty(nint instance, string property, out int value, nint terminator);

    /// <summary>Gets GLib's borrowed application name.</summary>
    /// <returns>The application name.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_get_application_name")]
    internal static partial nint GetApplicationName();

    /// <summary>Gets GLib's borrowed program name.</summary>
    /// <returns>The program name.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_get_prgname")]
    internal static partial nint GetProgramName();

    /// <summary>Dispatches one ready default-context source without blocking.</summary>
    /// <param name="context">Zero selects the default context.</param>
    /// <param name="mayBlock">Whether to wait for work.</param>
    /// <returns>Whether a source was dispatched.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_main_context_iteration")]
    internal static partial int IterateMainContext(nint context, int mayBlock);
}
