// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares the APIs that read the high contrast setting of each desktop.</summary>
internal static partial class NativeMethods
{
    /// <summary>The library with the settings API of GLib.</summary>
    private const string Gio = "libgio-2.0.so.0";

    /// <summary>The Objective-C runtime of macOS.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>Reads the high contrast information of Windows.</summary>
    /// <param name="action">The system parameter to read.</param>
    /// <param name="size">The size of the structure.</param>
    /// <param name="info">The first byte of the HIGHCONTRASTW structure that receives the information.</param>
    /// <param name="update">Not used when reading.</param>
    /// <returns>True when the information was read.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetHighContrastInfo(uint action, uint size, ref byte info, uint update);

    /// <summary>Gets the default source of settings schemas.</summary>
    /// <returns>The borrowed source, or zero when there is none.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_schema_source_get_default")]
    internal static partial nint GetDefaultSettingsSchemaSource();

    /// <summary>Looks a settings schema up.</summary>
    /// <param name="source">The schema source.</param>
    /// <param name="schemaId">The identifier of the schema.</param>
    /// <param name="recursive">Nonzero to search the parent sources as well.</param>
    /// <returns>A reference to the schema, or zero when it is not installed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_schema_source_lookup", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint LookupSettingsSchema(nint source, string schemaId, int recursive);

    /// <summary>Checks whether a settings schema has a key.</summary>
    /// <param name="schema">The schema.</param>
    /// <param name="key">The key.</param>
    /// <returns>Nonzero when the schema has the key.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_schema_has_key", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int SettingsSchemaHasKey(nint schema, string key);

    /// <summary>Releases a reference to a settings schema.</summary>
    /// <param name="schema">The schema.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_schema_unref")]
    internal static partial void ReleaseSettingsSchema(nint schema);

    /// <summary>Opens the settings of an installed schema. An unknown schema aborts the process, so the schema is looked up first.</summary>
    /// <param name="schemaId">The identifier of the schema.</param>
    /// <returns>The settings object.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_new", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint OpenSettings(string schemaId);

    /// <summary>Reads a boolean setting.</summary>
    /// <param name="settings">The settings object.</param>
    /// <param name="key">The key.</param>
    /// <returns>Nonzero when the setting is on.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gio, EntryPoint = "g_settings_get_boolean", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int GetBooleanSetting(nint settings, string key);

    /// <summary>Releases a reference to a GObject.</summary>
    /// <param name="instance">The object.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_unref")]
    internal static partial void ReleaseSettings(nint instance);

    /// <summary>Finds an Objective-C class.</summary>
    /// <param name="name">The name of the class.</param>
    /// <returns>The class, or zero when it is not loaded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_getClass", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint GetObjectiveCClass(string name);

    /// <summary>Registers an Objective-C selector.</summary>
    /// <param name="name">The name of the selector.</param>
    /// <returns>The selector.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint RegisterObjectiveCSelector(string name);

    /// <summary>Sends a message that returns an object.</summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The object the receiver answered with.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendObjectiveCMessage(nint receiver, nint selector);

    /// <summary>Sends a message that returns a boolean.</summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The boolean the receiver answered with.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool SendObjectiveCBooleanMessage(nint receiver, nint selector);
}
