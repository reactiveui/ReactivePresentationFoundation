// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
namespace RPF.FolderApplicationRunAcceptance;

/// <summary>Direct GTK automation on its owning worker.</summary>
internal static partial class NativeMethods
{
    /// <param name="data">The data input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>The native periodic callback.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Tick(nint data);

    /// <param name="dialog">The dialog input for this native observation.</param>
    /// <param name="response">The response input for this native observation.</param>
    /// <param name="data">The data input for this native observation.</param>
    /// <summary>The native response observer.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate void Response(nint dialog, int response, nint data);

    /// <summary>Observes native signal emission without altering the product implementation.</summary>
    /// <param name="hint">The native signal hint.</param>
    /// <param name="count">The native argument count.</param>
    /// <param name="values">The native argument array.</param>
    /// <param name="data">The unused hook state.</param>
    /// <returns>Whether the hook remains registered.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int EmissionHook(nint hint, uint count, nint values, nint data);

    /// <summary>Observes destruction of the borrowed chooser.</summary>
    /// <param name="widget">The destroyed native widget.</param>
    /// <param name="data">The unused native state.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate void Destroy(nint widget, nint data);

    /// <param name="interval">The interval input for this native observation.</param>
    /// <param name="callback">The callback input for this native observation.</param>
    /// <param name="data">The data input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Registers the native timer.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_timeout_add")]
    internal static partial uint AddTimer(uint interval, nint callback, nint data);

    /// <param name="source">The source input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Removes a timer through GLib's thread-safe source registry.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
    internal static partial int RemoveTimer(uint source);

    /// <returns>The native operation result.</returns>
    /// <summary>Lists top-level GTK windows.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
    internal static partial nint Windows();

    /// <param name="list">The list input for this native observation.</param>
    /// <summary>Frees a native list.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
    internal static partial void FreeList(nint list);

    /// <param name="text">The text input for this native observation.</param>
    /// <summary>Frees a native string.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
    internal static partial void Free(nint text);

    /// <param name="window">The window input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Reads the native title.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
    internal static partial nint Title(nint window);

    /// <param name="widget">The widget input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Reads visibility.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
    internal static partial int Visible(nint widget);

    /// <param name="widget">The widget input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Reads sensitivity.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_is_sensitive")]
    internal static partial int Sensitive(nint widget);

    /// <returns>The native operation result.</returns>
    /// <summary>Returns the chooser interface type.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_type")]
    internal static partial nuint ChooserType();

    /// <returns>The native operation result.</returns>
    /// <summary>Returns the container type.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_type")]
    internal static partial nuint ContainerType();

    /// <param name="instance">The instance input for this native observation.</param>
    /// <param name="type">The type input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Checks a native type.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
    internal static partial int IsA(nint instance, nuint type);

    /// <param name="container">The container input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Lists child widgets.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
    internal static partial nint Children(nint container);

    /// <param name="dialog">The dialog input for this native observation.</param>
    /// <param name="response">The response input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Gets the accept button.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_widget_for_response")]
    internal static partial nint ResponseWidget(nint dialog, int response);

    /// <param name="chooser">The chooser input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Gets the selected path.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filename")]
    internal static partial nint FileName(nint chooser);

    /// <param name="chooser">The chooser input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Gets the current directory.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_current_folder")]
    internal static partial nint Folder(nint chooser);

    /// <param name="chooser">The chooser input for this native observation.</param>
    /// <param name="path">The path input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Requests one selection.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int Select(nint chooser, string path);

    /// <param name="dialog">The dialog input for this native observation.</param>
    /// <param name="response">The response input for this native observation.</param>
    /// <summary>Submits one native response.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
    internal static partial void Respond(nint dialog, int response);

    /// <param name="instance">The instance input for this native observation.</param>
    /// <param name="signal">The signal input for this native observation.</param>
    /// <param name="callback">The callback input for this native observation.</param>
    /// <param name="data">The data input for this native observation.</param>
    /// <param name="destroy">The destroy input for this native observation.</param>
    /// <param name="flags">The flags input for this native observation.</param>
    /// <returns>The native operation result.</returns>
    /// <summary>Connects a response observer.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial ulong Connect(nint instance, string signal, nint callback, nint data, nint destroy, uint flags);

    /// <summary>Queues an abort on the GTK context without executing it on the watchdog thread.</summary>
    /// <param name="priority">The native source priority.</param>
    /// <param name="callback">The retained callback address.</param>
    /// <param name="data">The unused callback state.</param>
    /// <param name="destroy">The optional native state destructor.</param>
    /// <returns>The queued native source identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_idle_add_full")]
    internal static partial uint AddIdle(int priority, nint callback, nint data, nint destroy);

    /// <summary>Gets the native window type.</summary>
    /// <returns>The GTK window type.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_type")]
    internal static partial nuint WindowType();

    /// <summary>Looks up a supported native show signal.</summary>
    /// <param name="name">The signal name.</param>
    /// <param name="type">The declaring or derived type.</param>
    /// <returns>The registered signal identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_lookup", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial uint LookupSignal(string name, nuint type);

    /// <summary>Installs the isolated native visibility control.</summary>
    /// <param name="signal">The native signal identifier.</param>
    /// <param name="detail">The native signal detail.</param>
    /// <param name="hook">The retained hook address.</param>
    /// <param name="data">The unused hook state.</param>
    /// <param name="destroy">The optional native state destructor.</param>
    /// <returns>The emission hook identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_add_emission_hook")]
    internal static partial ulong AddHook(uint signal, uint detail, nint hook, nint data, nint destroy);

    /// <summary>Removes the isolated native show hook.</summary>
    /// <param name="signal">The native signal identifier.</param>
    /// <param name="hook">The native hook identifier.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_remove_emission_hook")]
    internal static partial void RemoveHook(uint signal, ulong hook);

    /// <summary>Reads the emitting widget from its first native argument.</summary>
    /// <param name="value">The first native signal argument.</param>
    /// <returns>The borrowed native object.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_value_get_object")]
    internal static partial nint ValueObject(nint value);

    /// <summary>Holds native visibility for the controlled delayed-presentation case.</summary>
    /// <param name="widget">The borrowed native chooser.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_hide")]
    internal static partial void HideWidget(nint widget);

    /// <summary>Releases native visibility after the controlled delay.</summary>
    /// <param name="widget">The borrowed native chooser.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_show")]
    internal static partial void ShowWidget(nint widget);
}
