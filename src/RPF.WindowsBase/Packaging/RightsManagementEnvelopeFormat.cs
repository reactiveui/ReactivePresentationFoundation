// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/IO/Packaging/CompoundFile/RightsManagementEncryptionTransform.cs.

using System.Security.RightsManagement;
using System.Text;

namespace System.IO.Packaging;

/// <summary>Writes the parts of a rights managed envelope: the data spaces that map the encrypted package to the rights management transform, the publish license and the use licenses.</summary>
internal static class RightsManagementEnvelopeFormat
{
    /// <summary>The label of the transform instance of an envelope.</summary>
    internal const string TransformLabel = "EncryptionTransform";

    /// <summary>The label of the data space that holds the encrypted package.</summary>
    internal const string DataSpaceLabel = "RMEncryptionNoCompression";

    /// <summary>The name of the stream that holds the transform class and its instance data.</summary>
    internal const string PrimaryStreamName = "\u0006Primary";

    /// <summary>The name of the storage that holds the data space parts.</summary>
    internal const string DataSpacesStorageName = "\u0006DataSpaces";

    /// <summary>The name of the storage that holds one storage per transform.</summary>
    internal const string TransformInfoStorageName = "TransformInfo";

    /// <summary>The prefix of the names of the use license streams.</summary>
    internal const string UseLicenseStreamPrefix = "EUL-";

    /// <summary>The feature name of the publish license record.</summary>
    internal const string PublishLicenseFeature = "Microsoft.Metadata.DRMTransform";

    /// <summary>The largest header that the publish license record may have, which the reader enforces.</summary>
    internal const int MaximumPublishLicenseHeader = 4096;

    /// <summary>The feature name of the data space parts.</summary>
    private const string DataSpacesFeature = "Microsoft.Container.DataSpaces";

    /// <summary>The name of the stream that records the version of the data space writer.</summary>
    private const string VersionStreamName = "Version";

    /// <summary>The name of the stream that maps elements to data spaces.</summary>
    private const string DataSpaceMapName = "DataSpaceMap";

    /// <summary>The name of the storage that holds the definition of each data space.</summary>
    private const string DataSpaceInfoName = "DataSpaceInfo";

    /// <summary>The size of the header of the map and the definition parts, before any extension.</summary>
    private const int PartHeaderLength = 2 * sizeof(int);

    /// <summary>The component type of a stream in a container reference.</summary>
    private const int StreamComponent = 0;

    /// <summary>The transform type that identifies a transform class.</summary>
    private const int TransformClassType = 1;

    /// <summary>The number of version pairs that follow a feature name: reader, updater and writer.</summary>
    private const int VersionPairCount = 3;

    /// <summary>The capacity of the user name buffer.</summary>
    private const int UserNameCapacity = 128;

    /// <summary>The number of bits that each character of the license stream name stands for.</summary>
    private const int Base32Bits = 5;

    /// <summary>The number of bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The characters of the license stream names; the last one is unused padding.</summary>
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>The capacity of a base 32 text of a 16 byte identifier.</summary>
    private const int Base32Capacity = 26;

    /// <summary>The size of a guid in bytes.</summary>
    private const int GuidSize = 16;

    /// <summary>Writes the data space parts of a new envelope: the map of the encrypted package, its definition and the transform with an empty publish license record.</summary>
    /// <param name="container">The new container.</param>
    /// <returns>The definition of the transform instance, as the reader finds it.</returns>
    internal static EncryptedPackageDataSpaceReader.TransformDefinition CreateDataSpaces(CompoundFileContainer container)
    {
        var dataSpaces = container.Root.CreateSubStorage(DataSpacesStorageName);
        using (var version = OpenForWrite(dataSpaces, VersionStreamName))
        using (var writer = new BinaryWriter(version, Encoding.Unicode, leaveOpen: true))
        {
            WriteVersionHeader(writer, DataSpacesFeature);
        }

        using (var map = OpenForWrite(dataSpaces, DataSpaceMapName))
        using (var writer = new BinaryWriter(map, Encoding.Unicode, leaveOpen: true))
        {
            WriteMap(writer);
        }

        var definitions = dataSpaces.CreateSubStorage(DataSpaceInfoName);
        using (var definition = OpenForWrite(definitions, DataSpaceLabel))
        using (var writer = new BinaryWriter(definition, Encoding.Unicode, leaveOpen: true))
        {
            WritePartHeader(writer, PartHeaderLength, 1);
            WriteUnicodeString(writer, TransformLabel);
        }

        var transforms = dataSpaces.CreateSubStorage(TransformInfoStorageName);
        var transform = transforms.CreateSubStorage(TransformLabel);
        long instanceDataOffset;
        using (var primary = OpenForWrite(transform, PrimaryStreamName))
        using (var writer = new BinaryWriter(primary, Encoding.Unicode, leaveOpen: true))
        {
            var header = PartHeaderLength + UnicodeStringSize(CompoundFileDataSpaces.RightsManagementTransformIdentifier);
            writer.Write(header);
            writer.Write(TransformClassType);
            WriteUnicodeString(writer, CompoundFileDataSpaces.RightsManagementTransformIdentifier);
            writer.Flush();
            instanceDataOffset = primary.Position;
            WriteVersionHeader(writer, PublishLicenseFeature);
        }

        return new(TransformClassType, CompoundFileDataSpaces.RightsManagementTransformIdentifier)
        {
            Label = TransformLabel,
            InstanceDataOffset = instanceDataOffset,
        };
    }

    /// <summary>Writes a version header: the feature name and the reader, updater and writer version, each 1.0.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="feature">The feature name.</param>
    internal static void WriteVersionHeader(BinaryWriter writer, string feature)
    {
        WriteUnicodeString(writer, feature);
        for (var i = 0; i < VersionPairCount; i++)
        {
            writer.Write((short)1);
            writer.Write((short)0);
        }
    }

    /// <summary>Writes the publish license record that follows the version header: the header length, the extra header bytes and the license.</summary>
    /// <param name="stream">The stream, positioned after the version header.</param>
    /// <param name="extraHeaderBytes">The header bytes that follow the header length, kept from the record that is replaced; may be <see langword="null"/>.</param>
    /// <param name="license">The serialized license.</param>
    internal static void WritePublishLicenseRecord(Stream stream, byte[]? extraHeaderBytes, string license)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        var extra = extraHeaderBytes?.Length ?? 0;
        writer.Write(checked(sizeof(int) + extra));
        if (extraHeaderBytes is not null)
        {
            writer.Write(extraHeaderBytes);
        }

        WriteLengthPrefixedUtf8(writer, license);
    }

    /// <summary>Writes a use license stream: the header length, the user, and the license.</summary>
    /// <param name="stream">The new stream.</param>
    /// <param name="user">The Windows or Passport user that the license belongs to.</param>
    /// <param name="license">The serialized use license.</param>
    internal static void WriteUseLicense(Stream stream, ContentUser user, string license)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        var typePrefixedName = string.Create(null, stackalloc char[UserNameCapacity], $"{user.AuthenticationType}:{user.Name}");
        var base64Name = Convert.ToBase64String(Encoding.Unicode.GetBytes(typePrefixedName));
        var nameBytes = Encoding.UTF8.GetBytes(base64Name);
        writer.Write(checked(sizeof(int) + sizeof(int) + nameBytes.Length + PaddingLength(nameBytes.Length)));
        writer.Write(nameBytes.Length);
        writer.Write(nameBytes);
        WritePadding(writer, nameBytes.Length);
        WriteLengthPrefixedUtf8(writer, license);
    }

    /// <summary>Creates the name of a new use license stream from a new identifier.</summary>
    /// <returns>The stream name.</returns>
    internal static string CreateUseLicenseStreamName()
    {
        Span<byte> bytes = stackalloc byte[GuidSize];
        _ = Guid.NewGuid().TryWriteBytes(bytes);
        Span<char> characters = stackalloc char[Base32Capacity];
        var count = Base32Encode(bytes, characters);
        return string.Concat(UseLicenseStreamPrefix, characters[..count]);
    }

    /// <summary>Opens a new stream for writing, replacing any stream of the name.</summary>
    /// <param name="storage">The parent storage.</param>
    /// <param name="name">The stream name.</param>
    /// <returns>The writable stream.</returns>
    private static Stream OpenForWrite(StorageInfo storage, string name) =>
        new StreamInfo(storage, name).GetStream(FileMode.Create, FileAccess.ReadWrite);

    /// <summary>Writes the data space map, which names the encrypted package stream and its data space.</summary>
    /// <param name="writer">The writer.</param>
    private static void WriteMap(BinaryWriter writer)
    {
        WritePartHeader(writer, PartHeaderLength, 1);
        var referenceSize = sizeof(int) + sizeof(int) + UnicodeStringSize(EncryptedPackageEnvelope.EncryptedPackageName);
        writer.Write(sizeof(int) + referenceSize + UnicodeStringSize(DataSpaceLabel));
        writer.Write(1);
        writer.Write(StreamComponent);
        WriteUnicodeString(writer, EncryptedPackageEnvelope.EncryptedPackageName);
        WriteUnicodeString(writer, DataSpaceLabel);
    }

    /// <summary>Writes the header of a data space part.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="length">The length of the header.</param>
    /// <param name="count">The number of entries that follow.</param>
    private static void WritePartHeader(BinaryWriter writer, int length, int count)
    {
        writer.Write(length);
        writer.Write(count);
    }

    /// <summary>Returns the number of bytes that a UTF-16 string takes with its length and its padding.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The size.</returns>
    private static int UnicodeStringSize(string value)
    {
        var length = value.Length * sizeof(char);
        return sizeof(int) + length + PaddingLength(length);
    }

    /// <summary>Writes a UTF-16 string with its byte length in front and padding to a multiple of four bytes behind it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string.</param>
    private static void WriteUnicodeString(BinaryWriter writer, string value)
    {
        var length = value.Length * sizeof(char);
        writer.Write(length);
        writer.Write(Encoding.Unicode.GetBytes(value));
        WritePadding(writer, length);
    }

    /// <summary>Writes a UTF-8 string with its byte length in front and padding to a multiple of four bytes behind it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string.</param>
    private static void WriteLengthPrefixedUtf8(BinaryWriter writer, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        writer.Write(bytes.Length);
        writer.Write(bytes);
        WritePadding(writer, bytes.Length);
    }

    /// <summary>Returns the number of bytes that pad a length to a multiple of four.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The padding length.</returns>
    private static int PaddingLength(int length) => (sizeof(int) - (length % sizeof(int))) % sizeof(int);

    /// <summary>Writes the padding of a length.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="length">The length that is padded.</param>
    private static void WritePadding(BinaryWriter writer, int length)
    {
        Span<byte> zeros = stackalloc byte[sizeof(int)];
        zeros.Clear();
        writer.Write(zeros[..PaddingLength(length)]);
    }

    /// <summary>Encodes bytes as base 32 text without padding, the low bits of each byte first.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="characters">The destination, which must hold the encoded text.</param>
    /// <returns>The number of characters written.</returns>
    private static int Base32Encode(ReadOnlySpan<byte> bytes, Span<char> characters)
    {
        var bits = checked(bytes.Length * ByteBits);
        var count = (bits + Base32Bits - 1) / Base32Bits;
        for (var index = 0; index < count; index++)
        {
            var start = index * Base32Bits;
            var value = 0;
            for (var bit = start; bit - start < Base32Bits && bit < bits; bit++)
            {
                if ((bytes[bit / ByteBits] & (1 << (bit % ByteBits))) != 0)
                {
                    value += 1 << (bit - start);
                }
            }

            characters[index] = Base32Alphabet[value];
        }

        return count;
    }
}
