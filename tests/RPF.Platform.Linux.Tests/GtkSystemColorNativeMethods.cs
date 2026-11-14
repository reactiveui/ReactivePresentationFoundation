// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Tests;

/// <summary>Independent GTK reference calls for the desktop integration test.</summary>
internal static partial class NativeMethods
{
    /// <summary>The GLib idle callback.</summary>
    /// <param name="data">The callback state.</param>
    /// <returns>Zero to remove the callback.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int IdleCallback(nint data);

    /// <summary>Gets GTK settings for the current display.</summary>
    /// <returns>The borrowed settings object.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_settings_get_default")]
    internal static partial nint GetSettings();

    /// <summary>Sets a process-local GTK string preference.</summary>
    /// <param name="settings">The settings object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="value">The property value.</param>
    /// <param name="origin">The source description.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_settings_set_string_property", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetStringProperty(nint settings, string name, string value, string origin);

    /// <summary>Creates a GTK reference widget.</summary>
    /// <param name="kind">The window kind.</param>
    /// <returns>The reference widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_new")]
    internal static partial nint CreateWindow(int kind);

    /// <summary>Gets the reference style context.</summary>
    /// <param name="widget">The reference widget.</param>
    /// <returns>The borrowed style context.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_style_context")]
    internal static partial nint GetStyleContext(nint widget);

    /// <summary>Looks up a native symbolic color.</summary>
    /// <param name="context">The reference context.</param>
    /// <param name="symbol">The theme symbol.</param>
    /// <param name="color">The native color.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_style_context_lookup_color", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int LookupColor(nint context, string symbol, out Rgba color);

    /// <summary>Destroys the reference widget.</summary>
    /// <param name="widget">The reference widget.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_destroy")]
    internal static partial void Destroy(nint widget);

    /// <summary>Queues work that only the GTK owner pump may deliver.</summary>
    /// <param name="callback">The idle callback.</param>
    /// <param name="data">The callback state.</param>
    /// <returns>The source identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_idle_add")]
    internal static partial uint AddIdle(nint callback, nint data);

    /// <summary>The independent GdkRGBA ABI layout.</summary>
    /// <param name="Red">The red channel.</param>
    /// <param name="Green">The green channel.</param>
    /// <param name="Blue">The blue channel.</param>
    /// <param name="Alpha">The alpha channel.</param>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Rgba(double Red, double Green, double Blue, double Alpha);
}
