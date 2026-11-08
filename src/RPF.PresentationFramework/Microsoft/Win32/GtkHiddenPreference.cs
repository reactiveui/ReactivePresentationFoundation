// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Reads GTK's shared file chooser preference without changing it.</summary>
internal static partial class GtkHiddenPreference
{
    /// <summary>Checks whether the shared preference should replace the chooser's forced visibility.</summary>
    /// <param name="chooserChanged">Whether the mapped chooser changed visibility.</param>
    /// <param name="preferenceAtChange">The shared preference sampled at the last chooser change, if available.</param>
    /// <param name="currentPreference">The current shared preference.</param>
    /// <returns>Whether the preference should be restored before unmapping.</returns>
    internal static bool ShouldRestore(bool chooserChanged, bool? preferenceAtChange, bool currentPreference) =>
        !chooserChanged || (preferenceAtChange.HasValue && preferenceAtChange.Value != currentPreference);

    /// <summary>Reads the most recent hidden-files preference when its schema is available.</summary>
    /// <param name="showHidden">The current preference.</param>
    /// <returns>Whether the preference was read.</returns>
    internal static bool TryRead(out bool showHidden)
    {
        showHidden = false;
        var source = NativeMethods.SchemaSourceDefault();
        if (source == 0)
        {
            return false;
        }

        var schema = NativeMethods.SchemaLookup(source, "org.gtk.Settings.FileChooser", 1);
        if (schema == 0)
        {
            return false;
        }

        try
        {
            if (NativeMethods.SchemaHasKey(schema, "show-hidden") == 0)
            {
                return false;
            }

            var settings = NativeMethods.SettingsNew(schema, 0, 0);
            if (settings == 0)
            {
                return false;
            }

            try
            {
                showHidden = NativeMethods.SettingsGetBoolean(settings, "show-hidden") != 0;
                return true;
            }
            finally
            {
                NativeMethods.ObjectUnref(settings);
            }
        }
        finally
        {
            NativeMethods.SchemaUnref(schema);
        }
    }

    /// <summary>Native settings and schema operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the default schema source.</summary>
        /// <returns>The borrowed schema source.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_source_get_default")]
        internal static partial nint SchemaSourceDefault();

        /// <summary>Looks up a settings schema.</summary>
        /// <param name="source">The schema source.</param>
        /// <param name="id">The schema identifier.</param>
        /// <param name="recursive">Whether to search parent sources.</param>
        /// <returns>The owned schema, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_source_lookup", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint SchemaLookup(nint source, string id, int recursive);

        /// <summary>Checks whether a schema contains a key.</summary>
        /// <param name="schema">The schema.</param>
        /// <param name="key">The key name.</param>
        /// <returns>Nonzero if the key exists.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_has_key", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SchemaHasKey(nint schema, string key);

        /// <summary>Creates settings for a fixed-path schema.</summary>
        /// <param name="schema">The settings schema.</param>
        /// <param name="backend">The optional backend.</param>
        /// <param name="path">The optional path.</param>
        /// <returns>The owned settings object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_new_full")]
        internal static partial nint SettingsNew(nint schema, nint backend, nint path);

        /// <summary>Reads a boolean setting.</summary>
        /// <param name="settings">The settings object.</param>
        /// <param name="key">The key name.</param>
        /// <returns>The native boolean value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_get_boolean", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SettingsGetBoolean(nint settings, string key);

        /// <summary>Releases a schema reference.</summary>
        /// <param name="schema">The owned schema.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_settings_schema_unref")]
        internal static partial void SchemaUnref(nint schema);

        /// <summary>Releases a GObject reference.</summary>
        /// <param name="instance">The owned object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void ObjectUnref(nint instance);
    }
}
