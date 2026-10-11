// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace System.Windows;

/// <summary>Reads the values of the keys of one GSettings schema as text, whatever type the key has.</summary>
internal sealed class GSettingsValues
{
    /// <summary>Guards the native calls on the schema.</summary>
    private readonly Lock _gate = new();

    /// <summary>The schema, which stays referenced for the life of the process: the set of schemas a desktop reads is small and fixed.</summary>
    private readonly nint _schema;

    /// <summary>The settings object of the schema.</summary>
    private readonly nint _settings;

    /// <summary>Initializes a new instance of the <see cref="GSettingsValues"/> class.</summary>
    /// <param name="schema">The schema.</param>
    /// <param name="settings">The settings object.</param>
    private GSettingsValues(nint schema, nint settings)
    {
        _schema = schema;
        _settings = settings;
    }

    /// <summary>Opens a schema when it is installed.</summary>
    /// <param name="schemaId">The identifier of the schema.</param>
    /// <returns>The values; null when the schema is not installed or GLib is not available.</returns>
    internal static GSettingsValues? Open(string schemaId)
    {
        try
        {
            var source = NativeMethods.GetDefaultSettingsSchemaSource();
            var schema = source == 0 ? 0 : NativeMethods.LookupSettingsSchema(source, schemaId, 1);
            return schema == 0 ? null : new(schema, NativeMethods.OpenSettings(schemaId));
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            // A desktop without GLib has no such settings.
            return null;
        }
    }

    /// <summary>Reads a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="userOnly">True to read only a value somebody set, and not the default of the schema.</param>
    /// <returns>The value as text: a number in invariant format, true or false, or the string; null when the schema has no such key or the key has no such value.</returns>
    internal string? Read(string key, bool userOnly)
    {
        lock (_gate)
        {
            if (NativeMethods.SettingsSchemaHasKey(_schema, key) == 0)
            {
                return null;
            }

            var variant = userOnly ? NativeMethods.GetUserSettingValue(_settings, key) : NativeMethods.GetSettingValue(_settings, key);
            if (variant == 0)
            {
                return null;
            }

            try
            {
                return ToText(variant);
            }
            finally
            {
                NativeMethods.ReleaseVariant(variant);
            }
        }
    }

    /// <summary>Converts a variant of a type the settings use to text.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The text; null for a type the settings readers do not need.</returns>
    private static string? ToText(nint variant) => Marshal.PtrToStringUTF8(NativeMethods.GetVariantType(variant)) switch
    {
        "b" => NativeMethods.GetVariantBoolean(variant) != 0 ? "true" : "false",
        "i" => NativeMethods.GetVariantInt32(variant).ToString(CultureInfo.InvariantCulture),
        "u" => NativeMethods.GetVariantUInt32(variant).ToString(CultureInfo.InvariantCulture),
        "d" => NativeMethods.GetVariantDouble(variant).ToString("R", CultureInfo.InvariantCulture),
        "s" => ReadString(variant),
        _ => null,
    };

    /// <summary>Copies a string variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The string.</returns>
    private static string? ReadString(nint variant)
    {
        var text = NativeMethods.GetVariantString(variant, out var length);
        return text == 0 ? null : Marshal.PtrToStringUTF8(text, (int)length);
    }
}
