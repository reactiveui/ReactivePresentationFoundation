// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Text;
using TUnit.Assertions.Enums;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies compressed streams of compound files: round trips, the data space parts as WPF writes them, and streams written by another producer.</summary>
public sealed class CompoundFileCompressionTests
{
    /// <summary>The length of the header that starts the map, and each definition and transform part.</summary>
    private const int HeaderLength = 2 * sizeof(int);

    /// <summary>The name of the storage that holds the data space parts.</summary>
    private const string DataSpaceStorageName = "\u0006DataSpaces";

    /// <summary>The name of the stream that holds the version record of the data space parts.</summary>
    private const string VersionName = "Version";

    /// <summary>The name of the stream that maps streams to data spaces.</summary>
    private const string MapName = "DataSpaceMap";

    /// <summary>The name of the storage that holds the data space definitions.</summary>
    private const string InfoName = "DataSpaceInfo";

    /// <summary>The name of the storage that holds the transforms.</summary>
    private const string TransformsName = "TransformInfo";

    /// <summary>The name of the primary stream of a transform.</summary>
    private const string PrimaryName = "\u0006Primary";

    /// <summary>The label that WPF gives the compression transform.</summary>
    private const string TransformLabel = "CompressionTransform";

    /// <summary>The label that WPF gives the data space of the compression transform.</summary>
    private const string DataSpaceLabel = "NoEncryptionNormalCompression";

    /// <summary>The identifier of the compression transform.</summary>
    private const string TransformIdentifier = "{86DE7F2B-DDCE-486d-B016-405BBE82B8BC}";

    /// <summary>The feature name of the version record of the data space parts.</summary>
    private const string DataSpacesFeature = "Microsoft.Container.DataSpaces";

    /// <summary>The feature name of the version record of the compression transform.</summary>
    private const string CompressionFeature = "Microsoft.Metadata.CompressionTransform";

    /// <summary>The name of the stream the tests compress.</summary>
    private const string DataName = "data";

    /// <summary>The name of the stream that is not compressed.</summary>
    private const string PlainName = "plain";

    /// <summary>The name of the storage that holds a compressed stream.</summary>
    private const string OuterName = "outer";

    /// <summary>The name of a stream below a storage.</summary>
    private const string InnerName = "inner";

    /// <summary>The text that is repeated to make the content compressible.</summary>
    private const string Phrase = "RPF compound file compression ";

    /// <summary>The number of repetitions of the phrase.</summary>
    private const int Repetitions = 3000;

    /// <summary>The size of the data of the multiple block test.</summary>
    private const int LargeLength = 300_000;

    /// <summary>The size of a block in the stored bytes.</summary>
    private const int BlockSize = 4096;

    /// <summary>The signature of a block header.</summary>
    private const uint BlockToken = 0x0FA0;

    /// <summary>The length of a block header.</summary>
    private const int BlockHeaderLength = 12;

    /// <summary>The size under which a compressed container of the repeated phrase must stay.</summary>
    private const int CompressedLimit = 20_000;

    /// <summary>The length that a stream is cut to.</summary>
    private const int CutLength = 100;

    /// <summary>The version that the parts of the format have.</summary>
    private const short FormatMajor = 1;

    /// <summary>The number of random bytes at the start of the multiple block test data.</summary>
    private const int RandomLength = LargeLength / 2;

    /// <summary>The number of streams of the nested map test.</summary>
    private const int StreamCount = 2;

    /// <summary>The number of full blocks of the layout test.</summary>
    private const int FullBlocks = 2;

    /// <summary>The number of header fields that come before the compressed size.</summary>
    private const int FieldsBeforeCompressedSize = 2;

    /// <summary>The first byte of a ZLib stream written with the default compression level.</summary>
    private const byte ZLibHeaderFirstByte = 0x78;

    /// <summary>The sizes of the blocks of the layout test.</summary>
    private static readonly int[] ExpectedBlockSizes = [BlockSize, BlockSize, CutLength];

    /// <summary>Verifies compressed streams keep their content across a close and a reopen, and report their compression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompressedStreamRoundTripsAcrossReopen()
    {
        var expected = Utf8(Repeated());
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        var info = container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None);
        CompoundStorageParityHelpers.WriteStream(info, expected);
        var created = info.CompressionOption;
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            var read = reopened.Root.GetStreamInfo(DataName);
            await Assert.That(created).IsEqualTo(CompressionOption.Maximum);
            await Assert.That(read.CompressionOption).IsEqualTo(CompressionOption.Maximum);
            await Assert.That(read.EncryptionOption).IsEqualTo(EncryptionOption.None);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(read)).IsEquivalentTo(expected, CollectionOrdering.Matching);
            await Assert.That(file.Length).IsLessThan(CompressedLimit);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies a stream that spans many blocks round trips.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamOfManyBlocksRoundTrips()
    {
        var expected = new byte[LargeLength];
        RandomNumberGenerator.Fill(expected.AsSpan(0, RandomLength));
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), expected);
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(DataName))).IsEquivalentTo(expected, CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies the data space parts hold the transform, the data space and the map entry in the layout WPF writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateStreamWritesTheDataSpaceParts()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), Utf8(Phrase));
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            var parts = reopened.Root.GetSubStorageInfo(DataSpaceStorageName);
            var version = Version(DataSpacesFeature);
            var map = Concat(Int32(HeaderLength), Int32(1), MapEntry([DataName], DataSpaceLabel));
            var definition = Concat(Int32(HeaderLength), Int32(1), PaddedString(TransformLabel));
            var primary = Concat(Int32(HeaderLength + PaddedString(TransformIdentifier).Length), Int32(1), PaddedString(TransformIdentifier), Version(CompressionFeature));
            await Assert.That(CompoundStorageParityHelpers.ReadStream(parts.GetStreamInfo(VersionName))).IsEquivalentTo(version, CollectionOrdering.Matching);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(parts.GetStreamInfo(MapName))).IsEquivalentTo(map, CollectionOrdering.Matching);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(parts.GetSubStorageInfo(InfoName).GetStreamInfo(DataSpaceLabel))).IsEquivalentTo(definition, CollectionOrdering.Matching);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(parts.GetSubStorageInfo(TransformsName).GetSubStorageInfo(TransformLabel).GetStreamInfo(PrimaryName)))
                .IsEquivalentTo(primary, CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies the map lists the streams in the order of their paths, and that a nested stream is named by its storages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedCompressedStreamIsMappedByItsPath()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        var inner = container.Root.CreateSubStorage(OuterName).CreateStream(InnerName, CompressionOption.Maximum, EncryptionOption.None);
        CompoundStorageParityHelpers.WriteStream(inner, Utf8(Phrase));
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), Utf8(Phrase));
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            var map = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
            var expected = Concat(Int32(HeaderLength), Int32(StreamCount), MapEntry([DataName], DataSpaceLabel), MapEntry([OuterName, InnerName], DataSpaceLabel));
            await Assert.That(map).IsEquivalentTo(expected, CollectionOrdering.Matching);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetSubStorageInfo(OuterName).GetStreamInfo(InnerName))).IsEquivalentTo(Utf8(Phrase), CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies a stream that is not created compressed stays as stored, beside compressed streams.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainStreamBesideCompressedStreamIsNotCompressed()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), Utf8(Phrase));
        var plain = container.Root.CreateStream(PlainName);
        CompoundStorageParityHelpers.WriteStream(plain, Utf8(Phrase));

        await Assert.That(plain.CompressionOption).IsEqualTo(CompressionOption.NotCompressed);
        await Assert.That(container.Root.GetStreamInfo(PlainName).CompressionOption).IsEqualTo(CompressionOption.NotCompressed);
        await Assert.That(CompoundStorageParityHelpers.ReadStream(plain)).IsEquivalentTo(Utf8(Phrase), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>Verifies changes to an existing compressed stream are stored when the stream is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangesToACompressedStreamAreStoredOnDispose()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        var info = container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None);
        CompoundStorageParityHelpers.WriteStream(info, Utf8(Repeated()));
        await using (var stream = info.GetStream(FileMode.Open, FileAccess.ReadWrite))
        {
            stream.SetLength(CutLength);
            stream.Position = 0;
            stream.Write(Utf8("changed"));
        }

        container.Close();
        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            var expected = Utf8(Repeated()).AsSpan(0, CutLength).ToArray();
            Utf8("changed").CopyTo(expected, 0);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(DataName))).IsEquivalentTo(expected, CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies a compressed stream that nothing was written to reads as empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyCompressedStreamReadsAsEmpty()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        _ = container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None);
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(DataName))).IsEmpty();
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies deleting a compressed stream removes its entry from the map, and a stream of the same name is stored plain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingACompressedStreamRemovesItsMapEntry()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), Utf8(Phrase));
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(PlainName, CompressionOption.Maximum, EncryptionOption.None), Utf8(Phrase));
        container.Root.DeleteStream(DataName);
        var again = container.Root.CreateStream(DataName);
        CompoundStorageParityHelpers.WriteStream(again, Utf8(Phrase));

        var map = CompoundStorageParityHelpers.ReadStream(container.Root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
        await Assert.That(map).IsEquivalentTo(Concat(Int32(HeaderLength), Int32(1), MapEntry([PlainName], DataSpaceLabel)), CollectionOrdering.Matching);
        await Assert.That(again.CompressionOption).IsEqualTo(CompressionOption.NotCompressed);
        container.Close();
    }

    /// <summary>Verifies a stream written by another producer, with a hand made block layout and the data space parts WPF defines, is read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsAStreamThatAnotherProducerStored()
    {
        var expected = Utf8(Repeated());
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        WriteForeignContainer(container.Root, BuildStoredBlocks(expected), withVersion: true);
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        try
        {
            var read = reopened.Root.GetStreamInfo(DataName);
            await Assert.That(read.CompressionOption).IsEqualTo(CompressionOption.Maximum);
            await Assert.That(CompoundStorageParityHelpers.ReadStream(read)).IsEquivalentTo(expected, CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Verifies the stored bytes follow the block layout: signature, sizes before and after compression, one ZLib stream, 4096 bytes per block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoredBytesFollowTheBlockLayout()
    {
        var plain = new byte[(BlockSize * FullBlocks) + CutLength];
        RandomNumberGenerator.Fill(plain);
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        CompoundStorageParityHelpers.WriteStream(container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.None), plain);
        container.Close();

        // The stored bytes cannot be read through the public surface, so the container is reopened with the data space parts removed.
        var reopened = CompoundStorageParityHelpers.OpenContainer(file);
        byte[] stored;
        try
        {
            reopened.Root.DeleteSubStorage(DataSpaceStorageName);
            stored = CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(DataName));
        }
        finally
        {
            reopened.Close();
        }

        var position = 0;
        var sizes = new List<int>();
        var payload = new MemoryStream();
        while (position < stored.Length)
        {
            var token = BinaryPrimitives.ReadUInt32LittleEndian(stored.AsSpan(position));
            var uncompressed = (int)BinaryPrimitives.ReadUInt32LittleEndian(stored.AsSpan(position + sizeof(int)));
            var compressed = (int)BinaryPrimitives.ReadUInt32LittleEndian(stored.AsSpan(position + (FieldsBeforeCompressedSize * sizeof(int))));
            await Assert.That(token).IsEqualTo(BlockToken);
            sizes.Add(uncompressed);
            payload.Write(stored, position + BlockHeaderLength, compressed);
            position += BlockHeaderLength + compressed;
        }

        await Assert.That(sizes).IsEquivalentTo(ExpectedBlockSizes, CollectionOrdering.Matching);
        await Assert.That(payload.GetBuffer()[0]).IsEqualTo(ZLibHeaderFirstByte);
        payload.Position = 0;
        await using var zlib = new ZLibStream(payload, CompressionMode.Decompress);
        var restored = new byte[plain.Length];
        await Assert.That(zlib.ReadAtLeast(restored, restored.Length, throwOnEndOfStream: false)).IsEqualTo(plain.Length);
        await Assert.That(restored).IsEquivalentTo(plain, CollectionOrdering.Matching);
    }

    /// <summary>Verifies stored bytes that do not start with a block signature are refused when the stream is opened.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorruptStoredBytesAreRefused()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        WriteForeignContainer(container.Root, Utf8("these bytes are not blocks"), withVersion: true);

        await Assert.That(() => container.Root.GetStreamInfo(DataName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<FileFormatException>();
        container.Close();
    }

    /// <summary>Verifies a compressed stream whose transform has no version record is refused on the first read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingVersionRecordIsRefusedOnRead()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        WriteForeignContainer(container.Root, BuildStoredBlocks(Utf8(Phrase)), withVersion: false);

        await using var stream = container.Root.GetStreamInfo(DataName).GetStream(FileMode.Open, FileAccess.Read);
        var buffer = new byte[CutLength];

        await Assert.That(() => stream.Read(buffer, 0, buffer.Length)).ThrowsExactly<FileFormatException>();
        container.Close();
    }

    /// <summary>Verifies the transform of a stream that has no stored bytes yet gets its version record when the stream is first written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VersionRecordIsStoredOnTheFirstWrite()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);
        WriteForeignContainer(container.Root, [], withVersion: false);
        CompoundStorageParityHelpers.WriteStream(container.Root.GetStreamInfo(DataName), Utf8(Phrase));

        var primary = container.Root.GetSubStorageInfo(DataSpaceStorageName).GetSubStorageInfo(TransformsName).GetSubStorageInfo(TransformLabel).GetStreamInfo(PrimaryName);
        var expected = Concat(Int32(HeaderLength + PaddedString(TransformIdentifier).Length), Int32(1), PaddedString(TransformIdentifier), Version(CompressionFeature));

        await Assert.That(CompoundStorageParityHelpers.ReadStream(primary)).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(CompoundStorageParityHelpers.ReadStream(container.Root.GetStreamInfo(DataName))).IsEquivalentTo(Utf8(Phrase), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>Verifies encryption with rights management stays unsupported, with or without compression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightsManagementEncryptionStaysUnsupported()
    {
        await using var file = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(file);

        await Assert.That(() => container.Root.CreateStream(DataName, CompressionOption.Maximum, EncryptionOption.RightsManagement))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.RightsManagementNotSupported);
        await Assert.That(() => container.Root.CreateStream(PlainName, CompressionOption.NotCompressed, EncryptionOption.RightsManagement))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.RightsManagementNotSupported);
        container.Close();
    }

    /// <summary>Repeats the phrase to make compressible content.</summary>
    /// <returns>The text.</returns>
    private static string Repeated() => new StringBuilder().Insert(0, Phrase, Repetitions).ToString();

    /// <summary>Writes the data space parts that WPF defines for a compressed stream, and a stream with the given stored bytes.</summary>
    /// <param name="root">The root storage.</param>
    /// <param name="stored">The stored bytes of the stream.</param>
    /// <param name="withVersion">Whether the transform stores its version record.</param>
    private static void WriteForeignContainer(StorageInfo root, byte[] stored, bool withVersion)
    {
        CompoundStorageParityHelpers.WriteStream(root.CreateStream(DataName), stored);
        var parts = root.CreateSubStorage(DataSpaceStorageName);
        CompoundStorageParityHelpers.WriteStream(parts.CreateStream(VersionName), Version(DataSpacesFeature));
        CompoundStorageParityHelpers.WriteStream(parts.CreateStream(MapName), Concat(Int32(HeaderLength), Int32(1), MapEntry([DataName], DataSpaceLabel)));
        CompoundStorageParityHelpers.WriteStream(parts.CreateSubStorage(InfoName).CreateStream(DataSpaceLabel), Concat(Int32(HeaderLength), Int32(1), PaddedString(TransformLabel)));
        var header = Concat(Int32(HeaderLength + PaddedString(TransformIdentifier).Length), Int32(1), PaddedString(TransformIdentifier));
        var primary = parts.CreateSubStorage(TransformsName).CreateSubStorage(TransformLabel).CreateStream(PrimaryName);
        CompoundStorageParityHelpers.WriteStream(primary, withVersion ? Concat(header, Version(CompressionFeature)) : header);
    }

    /// <summary>Lays data out in blocks the way Office stores it, without the code under test.</summary>
    /// <param name="plain">The data.</param>
    /// <returns>The stored bytes.</returns>
    private static byte[] BuildStoredBlocks(byte[] plain)
    {
        using var compressed = new MemoryStream();
        using var stored = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            var emitted = 0;
            for (var offset = 0; offset < plain.Length; offset += BlockSize)
            {
                var length = Math.Min(BlockSize, plain.Length - offset);
                zlib.Write(plain, offset, length);
                zlib.Flush();
                var size = (int)compressed.Length - emitted;
                stored.Write(Int32((int)BlockToken));
                stored.Write(Int32(length));
                stored.Write(Int32(size));
                stored.Write(compressed.GetBuffer(), emitted, size);
                emitted += size;
            }
        }

        return stored.ToArray();
    }

    /// <summary>Encodes a version record with the format version 1.0 in all three places.</summary>
    /// <param name="feature">The feature name.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Version(string feature)
    {
        var pair = Concat(Int16(FormatMajor), Int16(0));
        return Concat(PaddedString(feature), pair, pair, pair);
    }

    /// <summary>Encodes one entry of the data space map for a stream.</summary>
    /// <param name="path">The storages and the name of the stream.</param>
    /// <param name="label">The label of the data space.</param>
    /// <returns>The bytes, starting with the length of the entry.</returns>
    private static byte[] MapEntry(string[] path, string label)
    {
        var parts = new List<byte[]> { Int32(path.Length) };
        for (var i = 0; i < path.Length; i++)
        {
            parts.Add(Int32(i == path.Length - 1 ? 0 : 1));
            parts.Add(PaddedString(path[i]));
        }

        parts.Add(PaddedString(label));
        var body = Concat([.. parts]);
        return Concat(Int32(sizeof(int) + body.Length), body);
    }

    /// <summary>Encodes a string as a byte length followed by its UTF-16 code units, padded to a 32-bit boundary.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] PaddedString(string text)
    {
        var bytes = Encoding.Unicode.GetBytes(text);
        var padding = (sizeof(int) - (bytes.Length % sizeof(int))) % sizeof(int);
        return Concat(Int32(bytes.Length), bytes, new byte[padding]);
    }

    /// <summary>Encodes a little-endian 32-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Int32(int value)
    {
        var bytes = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }

    /// <summary>Encodes a little-endian 16-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Int16(short value)
    {
        var bytes = new byte[sizeof(short)];
        BinaryPrimitives.WriteInt16LittleEndian(bytes, value);
        return bytes;
    }

    /// <summary>Joins byte arrays.</summary>
    /// <param name="parts">The arrays.</param>
    /// <returns>The joined bytes.</returns>
    private static byte[] Concat(params byte[][] parts)
    {
        var result = new List<byte>();
        foreach (var part in parts)
        {
            result.AddRange(part);
        }

        return [.. result];
    }

    /// <summary>Encodes text as UTF-8 bytes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}
