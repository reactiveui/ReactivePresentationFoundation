// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents.Serialization;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the xps serializer factory.</summary>
public sealed class XpsSerializerFactory : ISerializerFactory
{
    /// <summary>Gets the default file extension.</summary>
    public string DefaultFileExtension { get; }

    /// <summary>Gets the display name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the manufacturer name.</summary>
    public string ManufacturerName { get; }

    /// <summary>Gets the manufacturer website.</summary>
    public Uri ManufacturerWebsite { get; }

    /// <summary>Performs the create serializer writer operation.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The serializer writer.</returns>
    public SerializerWriter CreateSerializerWriter(Stream stream) => throw new NotSupportedException("XpsSerializerFactory.CreateSerializerWriter is not implemented by RPF yet.");
}
