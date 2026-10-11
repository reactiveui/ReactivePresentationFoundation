// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Documents.Serialization;

/// <summary>Bridges descriptor metadata to a catalog without loading or activating serializers.</summary>
internal static class SerializerCatalogRegistration
{
    /// <summary>Snapshots descriptor values in WPF registry-write order using the current UI culture.</summary>
    /// <param name="serializerDescriptor">The descriptor whose captured metadata is exported.</param>
    /// <returns>The ten metadata strings and the identity derived from the current descriptor.</returns>
    internal static SerializerCatalogEntry Export(SerializerDescriptor serializerDescriptor)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
        Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
        WriteMetadata(serializerDescriptor, (name, value) =>
        {
            ArgumentNullException.ThrowIfNull(value);
            values.Add(name, value.ToString()!);
        });
        return new(values);
    }

    /// <summary>Persists the descriptor's captured metadata through the selected catalog.</summary>
    /// <param name="catalog">The catalog to update.</param>
    /// <param name="serializerDescriptor">The descriptor to register.</param>
    /// <param name="overwrite">Whether an existing registration can be replaced.</param>
    internal static void Register(ISerializerCatalog catalog, SerializerDescriptor serializerDescriptor, bool overwrite)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
        ArgumentNullException.ThrowIfNull(catalog);
        catalog.Register(Identity(serializerDescriptor), overwrite, setValue => WriteMetadata(serializerDescriptor, setValue));
    }

    /// <summary>Rewrites a persisted registration in place, keeping its original identity.</summary>
    /// <param name="catalog">The catalog to update.</param>
    /// <param name="registrationKey">The original registration identity.</param>
    /// <param name="serializerDescriptor">The descriptor supplying refreshed metadata.</param>
    internal static void Overwrite(ISerializerCatalog catalog, string registrationKey, SerializerDescriptor serializerDescriptor) =>
        catalog.Register(registrationKey, true, setValue => WriteMetadata(serializerDescriptor, setValue));

    /// <summary>Removes a descriptor using its current identity without exporting unrelated metadata.</summary>
    /// <param name="catalog">The catalog to update.</param>
    /// <param name="serializerDescriptor">The descriptor identifying the registration.</param>
    internal static void Unregister(ISerializerCatalog catalog, SerializerDescriptor serializerDescriptor)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
        ArgumentNullException.ThrowIfNull(catalog);
        catalog.Unregister(Identity(serializerDescriptor));
    }

    /// <summary>Computes WPF's registration identity without reading unrelated metadata.</summary>
    /// <param name="descriptor">The descriptor identifying a serializer.</param>
    /// <returns>The registration key.</returns>
    private static string Identity(SerializerDescriptor descriptor) => $"{descriptor.DisplayName}/{descriptor.AssemblyName}/{descriptor.AssemblyVersion}/{descriptor.WinFXVersion}";

    /// <summary>Evaluates and writes each value in the exact order used by WPF.</summary>
    /// <param name="descriptor">The descriptor whose captured metadata is written.</param>
    /// <param name="setValue">The store's value setter, including its null and object conversion behavior.</param>
    private static void WriteMetadata(SerializerDescriptor descriptor, SerializerMetadataSetter setValue)
    {
        setValue("uiLanguage", CultureInfo.CurrentUICulture.Name);
        setValue("displayName", descriptor.DisplayName);
        setValue("manufacturerName", descriptor.ManufacturerName);
        setValue("manufacturerWebsite", descriptor.ManufacturerWebsite);
        setValue("defaultFileExtension", descriptor.DefaultFileExtension);
        setValue("assemblyName", descriptor.AssemblyName);
        setValue("assemblyPath", descriptor.AssemblyPath);
        setValue("factoryInterfaceName", descriptor.FactoryInterfaceName);
        setValue("assemblyVersion", descriptor.AssemblyVersion.ToString());
        setValue("winFXVersion", descriptor.WinFXVersion.ToString());
    }
}
