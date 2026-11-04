// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace System.Windows.Documents.Serialization;

/// <summary>Implements WPF's registry metadata storage; it does not load plug-in assemblies.</summary>
/// <param name="rootKey">The registry hive, normally LocalMachine; tests use isolated CurrentUser keys.</param>
/// <param name="registryPath">The path containing plug-in registrations.</param>
[SupportedOSPlatform("windows")]
internal sealed class RegistrySerializerCatalog(RegistryKey rootKey, string registryPath) : ISerializerCatalog
{
    /// <summary>The machine-wide WPF serializer registry path.</summary>
    internal const string DefaultRegistryPath = @"SOFTWARE\Microsoft\WinFX Serializers";

    /// <inheritdoc/>
    public IReadOnlyList<SerializerCatalogEntry> ReadEntries()
    {
        using var plugIns = rootKey.CreateSubKey(registryPath);
        List<SerializerCatalogEntry> entries = [];
        foreach (var keyName in plugIns.GetSubKeyNames())
        {
            using var key = plugIns.OpenSubKey(keyName);
            if (key is null)
            {
                continue;
            }

            Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                if (key.GetValue(name) is string value)
                {
                    values.Add(name, value);
                }
            }

            if (values.Count == SerializerCatalogEntry.ValueNames.Count)
            {
                entries.Add(new(values, keyName));
            }
        }

        return entries.AsReadOnly();
    }

    /// <inheritdoc/>
    public void Register(SerializerCatalogEntry entry, bool overwrite)
    {
        using var plugIns = rootKey.CreateSubKey(registryPath);
        using var existing = plugIns.OpenSubKey(entry.Key);
        if (!overwrite && existing is not null)
        {
            throw entry.AlreadyRegistered();
        }

        using var key = plugIns.CreateSubKey(entry.Key);
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            key.SetValue(name, entry[name]);
        }
    }

    /// <inheritdoc/>
    public void Unregister(SerializerCatalogEntry entry)
    {
        using var plugIns = rootKey.CreateSubKey(registryPath);
        using var existing = plugIns.OpenSubKey(entry.Key) ?? throw entry.NotRegistered();

        plugIns.DeleteSubKeyTree(entry.Key);
    }
}
