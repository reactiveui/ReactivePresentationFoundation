// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native envelope detection when unused or malformed allocation chains contain cycles.</summary>
public sealed class EncryptedPackageEnvelopeCycleTests
{
    /// <summary>An unused cyclic mini FAT does not prevent native envelope detection.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task UnusedCyclicMiniFatDoesNotPreventDetection()
    {
        const int firstMiniFatOffset = 60;
        const int miniFatCountOffset = 64;
        const int fatEntryOffset = 520;
        const int selfSector = 2;
        const long nativePosition = 1536;
        var bytes = Fixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstMiniFatOffset), selfSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCountOffset), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(fatEntryOffset), selfSector);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>An impossible initial mini FAT sector fails before subsequent reads.</summary>
    /// <param name="sector">The out-of-range initial sector.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(4_194_302)]
    [Arguments(int.MaxValue)]
    public async Task ImpossibleFirstMiniFatSectorFailsDuringInitialHeaderCheck(int sector)
    {
        const int firstMiniFatOffset = 60;
        const int miniFatCountOffset = 64;
        const long nativePosition = 512;
        var bytes = Fixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstMiniFatOffset), sector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCountOffset), 1);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.Message).IsEqualTo("Cannot create package on stream.");
        await Assert.That(exception.InnerException).IsTypeOf<System.Runtime.InteropServices.COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(unchecked((int)0x80030109));
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Native metadata reads do not traverse unused mini FAT tail sectors.</summary>
    /// <param name="count">The declared mini FAT sector count.</param>
    /// <param name="nextSector">The unused cyclic or missing next mini FAT sector.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(1, 3)]
    [Arguments(2, 3)]
    [Arguments(2, 100)]
    public async Task ActiveMiniMetadataIgnoresUnusedTail(int count, int nextSector)
    {
        const int miniFatCountOffset = 64;
        const int firstMiniFatLinkOffset = 524;
        const long nativePosition = 2696;
        const string encoded = "H4sIAAAAAAAACu2WQUoDMRSGv2m11F3dSOlKPEBPULpRdxZEwX2oowyFydDJxuN4BE+iR9CD2MgLSSltoRlBijQfZIbJ4v3zkuGbfLyffr6+Db5YY0ybhT2hszKX+eHoQds/L6y1Ydom/hXf1tqW38MwEofDHRqN4ZxrSgxzXmjCGcdZqLV0ww6O5CIfHdDhCoVBcU+FYkpO3SC/T+bypZz4KIZVX0nXU9d1hSHnkVv3FjMUz+Q7a13QWvYvNM1/IGdOTYGmpDk9ny9rGpsv3Pj75upPUFTR+YNf9C971Y1OSPwl4f+dvH+YjIAJhXOgpkbzhGHIpfORmKGgdI4abjV1OBPGun+d5AH2yg+Rr2GPAAwAAA==";
        var bytes = Decode(encoded);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCountOffset), count);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstMiniFatLinkOffset), nextSector);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Malformed data-space map contents fail before a later cycle must be traversed.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MalformedMapPrecedesLaterCyclicSectorTraversal()
    {
        const int fatEntryOffset = 520;
        const int selfSector = 2;
        const int markerLeftOffset = 1220;
        const int dataSpacesOffset = 1280;
        const int mapOffset = 1408;
        const int entrySize = 128;
        const int mapIdentifier = 3;
        const byte streamType = 2;
        const int mapStartOffset = 1524;
        const int mapLengthOffset = 1528;
        const int declaredLength = 8192;
        const long nativePosition = 2048;
        var bytes = Fixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(fatEntryOffset), selfSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerLeftOffset), selfSector);
        WriteEntry(bytes.AsSpan(dataSpacesOffset, entrySize), "\u0006DataSpaces", 1, mapIdentifier);
        WriteEntry(bytes.AsSpan(mapOffset, entrySize), "DataSpaceMap", streamType, -1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapStartOffset), selfSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapLengthOffset), declaredLength);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<FileFormatException>();
        await Assert.That(exception!.HResult).IsEqualTo(unchecked((int)0x80131537));
        await Assert.That(exception.Message).IsEqualTo("File contains corrupted data.");
        await Assert.That(exception.InnerException).IsNull();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Decodes the independent compound-file fixture used by the native comparison.</summary>
    /// <returns>The initialized 2048-byte fixture.</returns>
    private static byte[] Fixture()
    {
        const string encoded = "H4sIAAAAAAAACrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDP/+//8PYsJoEPg/CoYU+Pv//39Q/I2CkQmCGPIZ8hlKGBQYXBnyGEoYihgqGUgBYgysjDCz4GUDAYBcXoBsTQbbWsBQwpDKkMIQwJDIkMyQzZDIkM6QStAsJQYmuP0gQKr9o2AUMIxgAAAanOykAAgAAA==";
        return Decode(encoded);
    }

    /// <summary>Decodes a compressed independent compound fixture.</summary>
    /// <param name="encoded">The base64-encoded gzip payload.</param>
    /// <returns>The compound-file bytes.</returns>
    private static byte[] Decode(string encoded)
    {
        using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }

    /// <summary>Writes a compound-file directory entry.</summary>
    /// <param name="entry">The destination entry.</param>
    /// <param name="name">The entry name.</param>
    /// <param name="type">The object type.</param>
    /// <param name="child">The child identifier.</param>
    private static void WriteEntry(Span<byte> entry, string name, byte type, int child)
    {
        const int nameLengthOffset = 64;
        const int typeOffset = 66;
        const int colorOffset = 67;
        const int leftOffset = 68;
        const int rightOffset = 72;
        const int childOffset = 76;
        const int startOffset = 116;
        const int endOfChain = -2;
        var length = Encoding.Unicode.GetBytes(name + '\0', entry);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[nameLengthOffset..], checked((ushort)length));
        entry[typeOffset] = type;
        entry[colorOffset] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(entry[leftOffset..], -1);
        BinaryPrimitives.WriteInt32LittleEndian(entry[rightOffset..], -1);
        BinaryPrimitives.WriteInt32LittleEndian(entry[childOffset..], child);
        BinaryPrimitives.WriteInt32LittleEndian(entry[startOffset..], endOfChain);
    }
}
