// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/CustomAttributeSerializer.cs.

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads the extended properties of ink objects.</summary>
internal static partial class ExtendedPropertySerializer
{
    /// <summary>Reads the data of one property.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="maxSize">The most bytes that the data may take.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="tag">The tag of the property, or zero when the tag is the first thing in the data.</param>
    /// <param name="guid">The identifier of the property, which receives the identifier that the tag stands for when the tag is read here.</param>
    /// <param name="data">Receives the value of the property.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint DecodeAsISF(Stream stream, uint maxSize, GuidList guidList, uint tag, ref Guid guid, out object data)
    {
        if (maxSize == 0)
        {
            throw new InvalidOperationException(IsfMessages.EmptyData);
        }

        uint bytesRead = 0;
        var remaining = maxSize;
        if (tag == IsfTag.Unknown)
        {
            var count = SerializationHelper.Decode(stream, out var embeddedTag);
            if (count > remaining)
            {
                throw new ArgumentException(IsfMessages.InvalidSize, nameof(maxSize));
            }

            remaining -= count;
            bytesRead += count;
            guid = guidList.FindGuid(embeddedTag);
        }

        if (guid == Guid.Empty)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(tag));
        }

        var size = GuidList.GetDataSizeIfKnownGuid(guid);
        if (size > remaining)
        {
            throw new ArgumentException(IsfMessages.InvalidSize, nameof(maxSize));
        }

        if (size != 0)
        {
            data = DecodeFixedSize(stream, guid, size, maxSize);
            return bytesRead + size;
        }

        return bytesRead + DecodeSizedProperty(stream, guid, remaining, maxSize, out data);
    }

    /// <summary>Reads the value of a property from a stream.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="stream">The stream that holds the type code and the value.</param>
    /// <returns>The value.</returns>
    internal static object DecodeAttribute(Guid guid, Stream stream) => DecodeAttribute(guid, stream, out _);

    /// <summary>Reads the value of a property from a stream.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="memStream">The stream that holds the type code and the value.</param>
    /// <param name="type">Receives the type code of the value.</param>
    /// <returns>The value.</returns>
    internal static object DecodeAttribute(Guid guid, Stream memStream, out IsfType type)
    {
        using var reader = new BinaryReader(memStream);
        var usesEmbeddedTypeInfo = UsesEmbeddedTypeInformation(guid);
        type = usesEmbeddedTypeInfo ? (IsfType)reader.ReadUInt16() : IsfType.ByteArray;
        if (type == (IsfType.ByteArray))
        {
            return reader.ReadBytes((int)(memStream.Length - (usesEmbeddedTypeInfo ? TypeCodeSize : 0)));
        }

        if (!Readers.TryGetValue(type, out var read))
        {
            throw new InvalidOperationException(IsfMessages.InvalidExtendedProperty);
        }

        return read(reader, memStream.Length);
    }

    /// <summary>Reads the data of a property whose data has a fixed size.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="size">The size of the data.</param>
    /// <param name="maxSize">The most bytes that the data may take.</param>
    /// <returns>The value.</returns>
    private static object DecodeFixedSize(Stream stream, Guid guid, uint size, uint maxSize)
    {
        var bytes = new byte[size];
        if (stream.Read(bytes, 0, (int)size) != size)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(maxSize));
        }

        using var subStream = new MemoryStream(bytes);
        return DecodeAttribute(guid, subStream);
    }

    /// <summary>Reads the data of a property that stores its own size and may be compressed.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="remaining">The most bytes that are left for the size and the data.</param>
    /// <param name="maxSize">The most bytes that the data may take.</param>
    /// <param name="data">Receives the value.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeSizedProperty(Stream stream, Guid guid, uint remaining, uint maxSize, out object data)
    {
        var count = SerializationHelper.Decode(stream, out var size);
        if (count > remaining || (ulong)size + 1 > remaining - count)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var inputSize = size + 1;
        var bytes = new byte[inputSize];
        if (stream.Read(bytes, 0, (int)inputSize) != inputSize)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(maxSize));
        }

        using var decompressed = new MemoryStream(Compressor.DecompressPropertyData(bytes));
        data = DecodeAttribute(guid, decompressed);
        return count + inputSize;
    }
}

#nullable restore annotations
