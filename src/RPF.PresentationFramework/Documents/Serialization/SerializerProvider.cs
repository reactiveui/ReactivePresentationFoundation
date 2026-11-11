// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.IO;

namespace System.Windows.Documents.Serialization;

/// <summary>Discovers, registers and creates plug-in document serializers.</summary>
/// <remarks>
/// Registrations are stored in the WPF machine-wide registry location on Windows and in a per-user catalog file elsewhere.
/// RPF has no built-in XPS serializer factory, so <see cref="InstalledSerializers"/> contains only registered plug-ins.
/// Without registry write access the installed list is empty rather than failing construction.
/// </remarks>
public sealed class SerializerProvider
{
    /// <summary>Initializes a new instance of the <see cref="SerializerProvider"/> class and reads the installed serializers.</summary>
    public SerializerProvider()
        : this(DefaultCatalog)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SerializerProvider"/> class over the supplied catalog.</summary>
    /// <param name="catalog">The metadata store to read.</param>
    internal SerializerProvider(ISerializerCatalog catalog)
    {
        List<SerializerDescriptor> installed = [];
        foreach (var entry in ReadEntries(catalog))
        {
            if (SerializerDescriptor.FromCatalogEntry(entry, catalog) is { } descriptor)
            {
                installed.Add(descriptor);
            }
        }

        InstalledSerializers = installed.AsReadOnly();
    }

    /// <summary>Gets the serializers that were installed when this provider was created.</summary>
    public ReadOnlyCollection<SerializerDescriptor> InstalledSerializers { get; }

    /// <summary>Gets the default catalog for the current operating system.</summary>
    private static ISerializerCatalog DefaultCatalog => field ??= SerializerCatalog.CreateDefault();

    /// <summary>Registers a serializer so later providers can discover it.</summary>
    /// <param name="serializerDescriptor">The serializer to register.</param>
    /// <param name="overwrite">Whether an existing registration with the same identity is replaced.</param>
    /// <exception cref="ArgumentNullException"><paramref name="serializerDescriptor"/> is null.</exception>
    /// <exception cref="ArgumentException">The serializer is registered and <paramref name="overwrite"/> is false.</exception>
    public static void RegisterSerializer(SerializerDescriptor serializerDescriptor, bool overwrite) =>
        SerializerCatalogRegistration.Register(DefaultCatalog, serializerDescriptor, overwrite);

    /// <summary>Removes a serializer registration.</summary>
    /// <param name="serializerDescriptor">The serializer to unregister.</param>
    /// <exception cref="ArgumentNullException"><paramref name="serializerDescriptor"/> is null.</exception>
    /// <exception cref="ArgumentException">The serializer is not registered.</exception>
    public static void UnregisterSerializer(SerializerDescriptor serializerDescriptor) =>
        SerializerCatalogRegistration.Unregister(DefaultCatalog, serializerDescriptor);

    /// <summary>Creates a writer for an installed serializer.</summary>
    /// <param name="serializerDescriptor">The installed serializer.</param>
    /// <param name="stream">The output stream.</param>
    /// <returns>The serializer writer.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The serializer is not loadable, not installed, or cannot be loaded.</exception>
    public SerializerWriter CreateSerializerWriter(SerializerDescriptor serializerDescriptor, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
        var key = $"{serializerDescriptor.DisplayName}/{serializerDescriptor.AssemblyName}/{serializerDescriptor.AssemblyVersion}/{serializerDescriptor.WinFXVersion}";
        if (!serializerDescriptor.IsLoadable)
        {
            throw new ArgumentException($"'{key}' SerializerDescriptor cannot be loaded because the version is incorrect.");
        }

        ArgumentNullException.ThrowIfNull(stream);
        if (!InstalledSerializers.Contains(serializerDescriptor))
        {
            throw new ArgumentException($"Unrecognized SerializerDescriptor '{key}'.");
        }

        try
        {
            return serializerDescriptor.CreateSerializerFactory()!.CreateSerializerWriter(stream);
        }
        catch (Exception ex) when (ex is FileNotFoundException or FileLoadException or BadImageFormatException or MissingMethodException)
        {
            throw new ArgumentException($"Cannot load serializer '{serializerDescriptor.DisplayName}'.", ex);
        }
    }

    /// <summary>Reads the catalog, treating a store the user cannot access as empty.</summary>
    /// <param name="catalog">The catalog to read.</param>
    /// <returns>The complete registrations.</returns>
    private static IReadOnlyList<SerializerCatalogEntry> ReadEntries(ISerializerCatalog catalog)
    {
        try
        {
            return catalog.ReadEntries();
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }
}
