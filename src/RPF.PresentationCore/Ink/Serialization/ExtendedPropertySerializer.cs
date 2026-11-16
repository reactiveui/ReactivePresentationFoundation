// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/CustomAttributeSerializer.cs.

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes and reads the extended properties of ink objects.</summary>
internal static partial class ExtendedPropertySerializer
{
    /// <summary>Writes a typed property value to a stream.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="value">The value of the property.</param>
    /// <param name="stream">The stream to write to.</param>
    internal static void EncodeToStream(Guid id, object value, Stream stream)
    {
        EncodeAttribute(id, value, StoredTypeOf(id, value), stream);
    }

    /// <summary>Writes a value with a given type, preceded by the type code when the property carries type information.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="value">The value of the property.</param>
    /// <param name="type">The type code to write the value as.</param>
    /// <param name="stream">The stream to write to.</param>
    internal static void EncodeAttribute(Guid guid, object value, IsfType type, Stream stream)
    {
        var writer = new BinaryWriter(stream, StrictUtf8, leaveOpen: true);
        if (UsesEmbeddedTypeInformation(guid))
        {
            writer.Write((ushort)type);
        }

        if (!Writers.TryGetValue(type, out var write))
        {
            throw new InvalidOperationException(IsfMessages.InvalidExtendedProperty);
        }

        write(writer, value);
        writer.Flush();
    }

    /// <summary>Writes the extended properties of a collection.</summary>
    /// <param name="attributes">The properties to write.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <param name="compressionAlgorithm">The algorithm byte for the compression of the data.</param>
    /// <param name="writeTag">Whether each property is preceded by its tag.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint EncodeAsISF(ExtendedPropertyCollection attributes, Stream stream, GuidList guidList, byte compressionAlgorithm, bool writeTag)
    {
        uint written = 0;
        for (var index = 0; index < attributes.Count; index++)
        {
            using var localStream = new MemoryStream();
            EncodeToStream(attributes.IdAt(index), attributes.ValueAt(index), localStream);
            written += EncodeAsISF(attributes.IdAt(index), localStream.ToArray(), stream, guidList, compressionAlgorithm, writeTag);
        }

        return written;
    }

    /// <summary>Writes the data of one property, with its tag and size.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="data">The bytes of the value of the property.</param>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tag.</param>
    /// <param name="compressionAlgorithm">The algorithm byte for the compression of the data.</param>
    /// <param name="writeTag">Whether the property is preceded by its tag.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint EncodeAsISF(Guid id, byte[] data, Stream strm, GuidList guidList, byte compressionAlgorithm, bool writeTag)
    {
        uint written = 0;
        if (writeTag)
        {
            written += SerializationHelper.Encode(strm, guidList.FindTag(id, true));
        }

        if (GuidList.GetDataSizeIfKnownGuid(id) != 0)
        {
            strm.Write(data, 0, data.Length);
            return written + (uint)data.Length;
        }

        var compressed = Compressor.CompressPropertyData(data, compressionAlgorithm);
        written += SerializationHelper.Encode(strm, (uint)(compressed.Length - 1));
        strm.Write(compressed, 0, compressed.Length);
        return written + (uint)compressed.Length;
    }

    /// <summary>Lists the identifiers of the properties that are not reserved by the format.</summary>
    /// <param name="attributes">The properties to look at.</param>
    /// <param name="count">Receives the number of identifiers that were found.</param>
    /// <returns>An array whose first items are the identifiers.</returns>
    internal static Guid[] GetUnknownGuids(ExtendedPropertyCollection attributes, out int count)
    {
        var guids = new Guid[attributes.Count];
        count = 0;
        for (var index = 0; index < attributes.Count; index++)
        {
            if (GuidList.FindKnownTag(attributes.IdAt(index)) == IsfTag.Unknown)
            {
                guids[count] = attributes.IdAt(index);
                count++;
            }
        }

        return guids;
    }

    /// <summary>Gets the type code that a value is stored with.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="value">The value of the property.</param>
    /// <returns>The type code.</returns>
    private static IsfType StoredTypeOf(Guid id, object value)
    {
        if (id == KnownIds.DrawingFlags || id == KnownIds.StylusTip)
        {
            return IsfType.Int32;
        }

        return UsesEmbeddedTypeInformation(id) ? SerializationHelper.ConvertToIsfType(value.GetType(), true) : IsfType.ByteArray;
    }

    /// <summary>Tells whether the data of a property carries its own type information.</summary>
    /// <param name="propGuid">The identifier of the property.</param>
    /// <returns>Whether the data starts with a type code.</returns>
    private static bool UsesEmbeddedTypeInformation(Guid propGuid)
    {
        return KnownIdCache.OriginalISFIdTable.IndexOf(propGuid) < 0
            && KnownIdCache.TabletInternalIdTable.IndexOf(propGuid) < 0;
    }
}

#nullable restore annotations
