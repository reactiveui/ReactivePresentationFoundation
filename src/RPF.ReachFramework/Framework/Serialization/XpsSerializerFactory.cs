// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/SerializerFactory/XpsSerializerFactory.cs.
using System.IO;
using System.Windows.Documents.Serialization;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Creates the serializer that writes documents as XPS packages, for the serializer catalog of the document framework.</summary>
public sealed class XpsSerializerFactory : ISerializerFactory
{
    /// <summary>The address of the project that makes this serializer.</summary>
    private static readonly Uri Website = new("https://github.com/ChrisPulman/ReactivePresentationFoundation");

    /// <summary>Gets the extension of the files the serializer writes.</summary>
    public string DefaultFileExtension => ".xps";

    /// <summary>Gets the name of the serializer that is shown to the user.</summary>
    public string DisplayName => "XPS Serializer";

    /// <summary>Gets the name of the maker of the serializer. WPF names Microsoft; this serializer is made by this project.</summary>
    public string ManufacturerName => "Chris Pulman and contributors";

    /// <summary>Gets the address of the maker of the serializer.</summary>
    public Uri ManufacturerWebsite => Website;

    /// <summary>Creates a writer that writes one document as an XPS package into a stream.</summary>
    /// <param name="stream">The stream, which must be readable, writable and seekable. It stays open when the package is closed.</param>
    /// <returns>The writer.</returns>
    public SerializerWriter CreateSerializerWriter(Stream stream) => new XpsSerializerWriter(stream);
}
