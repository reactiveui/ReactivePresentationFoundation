// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Documents.Serialization;

/// <summary>Provides serializer metadata and creates writers for output streams.</summary>
public interface ISerializerFactory
{
    /// <summary>Gets the serializer display name.</summary>
    string DisplayName { get; }

    /// <summary>Gets the serializer manufacturer name.</summary>
    string ManufacturerName { get; }

    /// <summary>Gets the serializer manufacturer website.</summary>
    Uri ManufacturerWebsite { get; }

    /// <summary>Gets the default serialized file extension.</summary>
    string DefaultFileExtension { get; }

    /// <summary>Creates a serializer writer for the output stream.</summary>
    /// <param name="stream">The output stream.</param>
    /// <returns>The serializer writer.</returns>
    SerializerWriter CreateSerializerWriter(Stream stream);
}
