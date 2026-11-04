// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents.Serialization;

/// <summary>Persists serializer metadata independently of descriptor hydration and activation.</summary>
internal interface ISerializerCatalog
{
    /// <summary>Reads a snapshot of complete registrations.</summary>
    /// <returns>Registrations whose required values are all strings.</returns>
    IReadOnlyList<SerializerCatalogEntry> ReadEntries();

    /// <summary>Registers or replaces a serializer.</summary>
    /// <param name="entry">The metadata to persist.</param>
    /// <param name="overwrite">Whether an existing registration may be replaced.</param>
    void Register(SerializerCatalogEntry entry, bool overwrite);

    /// <summary>Removes a serializer registration.</summary>
    /// <param name="entry">The metadata identifying the registration.</param>
    void Unregister(SerializerCatalogEntry entry);
}
