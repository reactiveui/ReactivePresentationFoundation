// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using System.Text;
using TUnit.Assertions.Enums;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that a stream in a compressed or encrypted data space is refused, rather than returned as its stored bytes.</summary>
public sealed class CompoundStorageParityDataSpaceTests
{
    /// <summary>The name of the storage that holds the data space parts.</summary>
    private const string DataSpaceStorageName = "\u0006DataSpaces";

    /// <summary>The name of the stream that maps elements to data spaces.</summary>
    private const string MapName = "DataSpaceMap";

    /// <summary>The name of the storage that holds one definition stream per data space.</summary>
    private const string InfoName = "DataSpaceInfo";

    /// <summary>The name of the storage that holds one storage per transform.</summary>
    private const string TransformsName = "TransformInfo";

    /// <summary>The name of the stream inside a transform storage that holds the transform identifier.</summary>
    private const string PrimaryName = "\u0006Primary";

    /// <summary>The identifier of the compression transform.</summary>
    private const string CompressionTransformId = "{86DE7F2B-DDCE-486d-B016-405BBE82B8BC}";

    /// <summary>The identifier of the rights management encryption transform.</summary>
    private const string RightsManagementTransformId = "{C73DFACD-061F-43B0-8B64-0C620D2A8B50}";

    /// <summary>An identifier that RPF does not know.</summary>
    private const string UnknownTransformId = "{5E6F7A8B-9C0D-4E1F-A2B3-C4D5E6F70812}";

    /// <summary>The label of the transform that compresses a data space.</summary>
    private const string CompressionTransformLabel = "CompressionTransform";

    /// <summary>The label of the transform that encrypts a data space.</summary>
    private const string RightsManagementTransformLabel = "RightsManagementTransform";

    /// <summary>The label of a transform whose identifier RPF does not know.</summary>
    private const string UnknownTransformLabel = "UnknownTransform";

    /// <summary>The label of a compressed data space.</summary>
    private const string CompressedLabel = "CompressedDataSpace";

    /// <summary>The label of an encrypted data space.</summary>
    private const string EncryptedLabel = "EncryptedDataSpace";

    /// <summary>The label of a data space with an unknown transform.</summary>
    private const string UnknownLabel = "UnknownDataSpace";

    /// <summary>The label of a data space with no transform.</summary>
    private const string EmptyLabel = "EmptyDataSpace";

    /// <summary>The name of the stream that the compressed test maps.</summary>
    private const string PackedName = "packed";

    /// <summary>The name of the stream that the encrypted test maps.</summary>
    private const string SecretName = "secret";

    /// <summary>The name of the stream that the unknown transform test maps.</summary>
    private const string OpaqueName = "opaque";

    /// <summary>The name of the stream that has a data space with no transform.</summary>
    private const string EmptyName = "empty";

    /// <summary>The name of the storage that holds a mapped stream below the root.</summary>
    private const string NestedStorageName = "outer";

    /// <summary>The name of the mapped stream below the nested storage.</summary>
    private const string NestedName = "inner";

    /// <summary>The name of the stream that no data space maps.</summary>
    private const string PlainName = "plain";

    /// <summary>The stored bytes of the mapped streams.</summary>
    private const string StoredText = "stored bytes";

    /// <summary>The content of the stream that no data space maps.</summary>
    private const string PlainText = "plain bytes";

    /// <summary>The length of the header that starts the map, and each definition and transform part.</summary>
    private const int HeaderLength = 2 * sizeof(int);

    /// <summary>The alignment of the strings in a data space part, in bytes.</summary>
    private const int DwordSize = 4;

    /// <summary>The component type of a stream in a container reference.</summary>
    private const int StreamComponent = 0;

    /// <summary>The component type of a storage in a container reference.</summary>
    private const int StorageComponent = 1;

    /// <summary>A component type that is neither a stream nor a storage.</summary>
    private const int UnknownComponent = 2;

    /// <summary>The amount by which a map entry's stated length differs from the length of its contents.</summary>
    private const int LengthMismatch = 4;

    /// <summary>One mebibyte, the size that a data space map must exceed for the test of a large map to mean something.</summary>
    private const int OneMebibyte = 1 << 20;

    /// <summary>The number of placeholder entries in a map that is larger than one mebibyte, which the test deletes an element from.</summary>
    private const int LargeMapEntryCount = 20_000;

    /// <summary>The number of extra header bytes that the header preservation test writes.</summary>
    private static readonly byte[] ExtraHeaderBytes = [0xA1, 0xB2, 0xC3, 0xD4, 0xE5, 0xF6, 0x07, 0x18];

    /// <summary>The map that starts with a header and an entry whose length runs past the end of the part.</summary>
    private static readonly byte[] TruncatedMap = [8, 0, 0, 0, 1, 0, 0, 0, 100, 0, 0, 0];

    /// <summary>A stream in a compressed data space, including one below a nested storage, is refused on open, and so is replacing it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompressedDataSpaceStreamIsRefusedOnOpenAndReplace()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PackedName, StoredText);
        CreateStored(root.CreateSubStorage(NestedStorageName), NestedName, StoredText);
        CreateStored(root, PlainName, PlainText);
        WriteDataSpaces(
            root,
            [
                new DataSpaceMapping([], PackedName, CompressedLabel, [CompressionTransformLabel]),
                new DataSpaceMapping([NestedStorageName], NestedName, CompressedLabel, [CompressionTransformLabel]),
            ],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId });

        await Assert.That(() => root.GetStreamInfo(PackedName).GetStream(FileMode.Open, FileAccess.Read))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.CompressionNotSupported);
        await Assert.That(() => root.GetSubStorageInfo(NestedStorageName).GetStreamInfo(NestedName).GetStream())
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.CompressionNotSupported);
        await Assert.That(() => root.GetStreamInfo(PackedName).GetStream(FileMode.Create))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.CompressionNotSupported);
        await Assert.That(CompoundStorageParityHelpers.ReadStream(root.GetStreamInfo(PlainName))).IsEquivalentTo(Utf8(PlainText), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>The mapping is kept on disk, so the refusal holds when the container is reopened.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataSpaceRefusalPersistsAcrossReopen()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        CreateStored(container.Root, PackedName, StoredText);
        WriteDataSpaces(
            container.Root,
            [new DataSpaceMapping([], PackedName, CompressedLabel, [CompressionTransformLabel])],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId });
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        try
        {
            await Assert.That(() => reopened.Root.GetStreamInfo(PackedName).GetStream(FileMode.Open, FileAccess.Read))
                .ThrowsExactly<NotSupportedException>()
                .WithMessageContaining(CompoundFileMessages.CompressionNotSupported);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>A stream in a rights management data space is refused with the rights management message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightsManagementDataSpaceStreamIsRefused()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, SecretName, StoredText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([], SecretName, EncryptedLabel, [RightsManagementTransformLabel])],
            new Dictionary<string, string> { [RightsManagementTransformLabel] = RightsManagementTransformId });

        await Assert.That(() => root.GetStreamInfo(SecretName).GetStream(FileMode.Open, FileAccess.Read))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(CompoundFileMessages.RightsManagementNotSupported);
        container.Close();
    }

    /// <summary>A stream in a data space with a transform that RPF does not know is refused, and the message names the identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownTransformStreamIsRefusedWithItsIdentifier()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, OpaqueName, StoredText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([], OpaqueName, UnknownLabel, [UnknownTransformLabel])],
            new Dictionary<string, string> { [UnknownTransformLabel] = UnknownTransformId });

        await Assert.That(() => root.GetStreamInfo(OpaqueName).GetStream(FileMode.Open, FileAccess.Read))
            .ThrowsExactly<NotSupportedException>()
            .WithMessageContaining(UnknownTransformId);
        container.Close();
    }

    /// <summary>A data space with no transform does not change the stored bytes, which are returned as they are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataSpaceWithoutTransformReadsStoredBytes()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, EmptyName, StoredText);
        WriteDataSpaces(root, [new DataSpaceMapping([], EmptyName, EmptyLabel, [])], new());

        await Assert.That(CompoundStorageParityHelpers.ReadStream(root.GetStreamInfo(EmptyName))).IsEquivalentTo(Utf8(StoredText), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>A data space map whose entries run past the end of the part is a corrupt container, so no stream is returned as stored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedDataSpaceMapIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        CompoundStorageParityHelpers.WriteStream(root.CreateSubStorage(DataSpaceStorageName).CreateStream(MapName), TruncatedMap);

        await Assert.That(() => root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<IOException>();
        container.Close();
    }

    /// <summary>A stream that is deleted while its data space is mapped, and then created again under the same name, opens as a plain stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedMappedStreamOpensPlainWhenRecreated()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PackedName, StoredText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([], PackedName, CompressedLabel, [CompressionTransformLabel])],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId });

        root.DeleteStream(PackedName);
        CreateStored(root, PackedName, PlainText);

        // Both opens of the recreated stream agree, and both return its plain bytes.
        var first = CompoundStorageParityHelpers.ReadStream(root.GetStreamInfo(PackedName));
        var second = CompoundStorageParityHelpers.ReadStream(root.GetStreamInfo(PackedName));
        await Assert.That(first).IsEquivalentTo(Utf8(PlainText), CollectionOrdering.Matching);
        await Assert.That(second).IsEquivalentTo(first, CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>A stream below a storage that is deleted while the stream is mapped opens as a plain stream when it is created again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedMappedStorageDoesNotCoverRecreatedStream()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root.CreateSubStorage(NestedStorageName), NestedName, StoredText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([NestedStorageName], NestedName, CompressedLabel, [CompressionTransformLabel])],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId });

        root.DeleteSubStorage(NestedStorageName);
        CreateStored(root.CreateSubStorage(NestedStorageName), NestedName, PlainText);

        await Assert.That(CompoundStorageParityHelpers.ReadStream(root.GetSubStorageInfo(NestedStorageName).GetStreamInfo(NestedName))).IsEquivalentTo(Utf8(PlainText), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>Deleting a mapped stream removes its entry from the stored map, and the entries of the other elements are kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingAMappedElementRemovesItsMapEntry()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PackedName, StoredText);
        CreateStored(root, PlainName, PlainText);
        WriteDataSpaces(
            root,
            [
                new DataSpaceMapping([], PackedName, CompressedLabel, [CompressionTransformLabel]),
                new DataSpaceMapping([], PlainName, EmptyLabel, []),
            ],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId });

        root.DeleteStream(PackedName);

        var map = CompoundStorageParityHelpers.ReadStream(root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(map.AsSpan(sizeof(int)))).IsEqualTo(1);
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        try
        {
            await Assert.That(CompoundStorageParityHelpers.ReadStream(reopened.Root.GetStreamInfo(PlainName))).IsEquivalentTo(Utf8(PlainText), CollectionOrdering.Matching);
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>A map entry whose reference has a component that is neither a storage nor a stream is a corrupt container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownComponentTypeIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        var entry = BuildRawEntry(UnknownComponent, PlainName, EmptyLabel);
        CompoundStorageParityHelpers.WriteStream(root.CreateSubStorage(DataSpaceStorageName).CreateStream(MapName), BuildRawMap(entry, sizeof(int) + entry.Length));

        await Assert.That(() => root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<IOException>();
        container.Close();
    }

    /// <summary>A map entry whose stated length does not match its contents is a corrupt container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryLengthMismatchIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        var entry = BuildRawEntry(StreamComponent, PlainName, EmptyLabel);
        CompoundStorageParityHelpers.WriteStream(root.CreateSubStorage(DataSpaceStorageName).CreateStream(MapName), BuildRawMap(entry, sizeof(int) + entry.Length + LengthMismatch));

        await Assert.That(() => root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<IOException>();
        container.Close();
    }

    /// <summary>
    /// A valid map larger than one mebibyte is read in full, so deleting a mapped element from it succeeds, and the other entries are kept.
    /// WPF sets no size limit on the map.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingAnElementFromAMapLargerThanOneMebibyteSucceeds()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        var mappings = new DataSpaceMapping[LargeMapEntryCount + 1];
        for (var i = 0; i < LargeMapEntryCount; i++)
        {
            mappings[i] = new([], $"e{i.ToString(CultureInfo.InvariantCulture)}", EmptyLabel, []);
        }

        mappings[LargeMapEntryCount] = new([], PlainName, EmptyLabel, []);
        WriteDataSpaces(root, mappings, new());
        var written = CompoundStorageParityHelpers.ReadStream(root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
        await Assert.That(written.Length).IsGreaterThan(OneMebibyte);

        root.DeleteStream(PlainName);

        var map = CompoundStorageParityHelpers.ReadStream(root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(map.AsSpan(sizeof(int)))).IsEqualTo(LargeMapEntryCount);
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        try
        {
            await Assert.That(reopened.Root.StreamExists(PlainName)).IsFalse();
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>An entry count that the map part cannot hold is refused before any entry is read, and the element that was to be deleted is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryCountBeyondThePartIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);

        // The header states the largest entry count, and the part ends with the header.
        var map = new byte[HeaderLength];
        BinaryPrimitives.WriteInt32LittleEndian(map, HeaderLength);
        BinaryPrimitives.WriteInt32LittleEndian(map.AsSpan(sizeof(int)), int.MaxValue);
        CompoundStorageParityHelpers.WriteStream(root.CreateSubStorage(DataSpaceStorageName).CreateStream(MapName), map);

        await Assert.That(() => root.DeleteStream(PlainName)).ThrowsExactly<IOException>();
        await Assert.That(root.StreamExists(PlainName)).IsTrue();
        container.Close();
    }

    /// <summary>Deleting the last mapped element removes the map stream, as WPF does, instead of writing a map with no entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingTheLastMappedElementRemovesTheMapStream()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PackedName, StoredText);
        WriteDataSpaces(root, [new DataSpaceMapping([], PackedName, EmptyLabel, [])], new());

        root.DeleteStream(PackedName);

        await Assert.That(root.GetSubStorageInfo(DataSpaceStorageName).StreamExists(MapName)).IsFalse();
        container.Close();

        var reopened = CompoundStorageParityHelpers.OpenContainer(stream);
        try
        {
            await Assert.That(reopened.Root.GetSubStorageInfo(DataSpaceStorageName).StreamExists(MapName)).IsFalse();
        }
        finally
        {
            reopened.Close();
        }
    }

    /// <summary>Removing an entry keeps the extra header bytes and rewrites only the entry count, and the entries that remain are kept byte for byte.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeaderExtraBytesSurviveEntryRemoval()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PackedName, StoredText);
        CreateStored(root, PlainName, PlainText);
        var plain = new DataSpaceMapping([], PlainName, EmptyLabel, []);
        var packed = new DataSpaceMapping([], PackedName, EmptyLabel, []);
        CompoundStorageParityHelpers.WriteStream(root.CreateSubStorage(DataSpaceStorageName).CreateStream(MapName), BuildMapWithHeader(ExtraHeaderBytes, [packed, plain]));

        root.DeleteStream(PackedName);

        var map = CompoundStorageParityHelpers.ReadStream(root.GetSubStorageInfo(DataSpaceStorageName).GetStreamInfo(MapName));
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(map)).IsEqualTo(HeaderLength + ExtraHeaderBytes.Length);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(map.AsSpan(sizeof(int)))).IsEqualTo(1);
        await Assert.That(map.AsSpan(HeaderLength, ExtraHeaderBytes.Length).ToArray()).IsEquivalentTo(ExtraHeaderBytes, CollectionOrdering.Matching);
        await Assert.That(map).IsEquivalentTo(BuildMapWithHeader(ExtraHeaderBytes, [plain]), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>A stream outside every data space is returned buffered, and a stream in a data space is returned unbuffered, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmappedStreamIsBufferedAndDataSpaceStreamIsNot()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        CreateStored(root, EmptyName, PlainText);
        WriteDataSpaces(root, [new DataSpaceMapping([], EmptyName, EmptyLabel, [])], new());

        await using var plain = root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read);
        await using var mapped = root.GetStreamInfo(EmptyName).GetStream(FileMode.Open, FileAccess.Read);
        await Assert.That(plain is BufferedStream).IsTrue();
        await Assert.That(mapped is BufferedStream).IsFalse();
        await Assert.That(CompoundStorageParityHelpers.ReadStream(root.GetStreamInfo(EmptyName))).IsEquivalentTo(Utf8(PlainText), CollectionOrdering.Matching);
        container.Close();
    }

    /// <summary>A mapped stream whose data space has no DataSpaceInfo definition is a corrupt container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingDataSpaceInfoIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([], PlainName, CompressedLabel, [CompressionTransformLabel])],
            new Dictionary<string, string> { [CompressionTransformLabel] = CompressionTransformId },
            withDefinitions: false);

        await Assert.That(() => root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<IOException>();
        container.Close();
    }

    /// <summary>A mapped stream whose transform has no TransformInfo storage is a corrupt container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingTransformInfoIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        CreateStored(root, PlainName, PlainText);
        WriteDataSpaces(
            root,
            [new DataSpaceMapping([], PlainName, CompressedLabel, [CompressionTransformLabel])],
            new(),
            withTransforms: false);

        await Assert.That(() => root.GetStreamInfo(PlainName).GetStream(FileMode.Open, FileAccess.Read)).ThrowsExactly<IOException>();
        container.Close();
    }

    /// <summary>Builds a data space map whose header carries extra bytes after the two known values, followed by one entry per mapping.</summary>
    /// <param name="extra">The extra header bytes.</param>
    /// <param name="mappings">The map entries.</param>
    /// <returns>The bytes of the map.</returns>
    private static byte[] BuildMapWithHeader(byte[] extra, DataSpaceMapping[] mappings)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderLength + extra.Length);
            writer.Write(mappings.Length);
            writer.Write(extra);
            foreach (var mapping in mappings)
            {
                var entry = BuildEntry(mapping);
                writer.Write(sizeof(int) + entry.Length);
                writer.Write(entry);
            }
        }

        return buffer.ToArray();
    }

    /// <summary>Writes a stream with the given text.</summary>
    /// <param name="storage">The storage to create the stream in.</param>
    /// <param name="name">The stream name.</param>
    /// <param name="text">The text to store.</param>
    private static void CreateStored(StorageInfo storage, string name, string text)
        => CompoundStorageParityHelpers.WriteStream(storage.CreateStream(name), Utf8(text));

    /// <summary>Writes the data space parts that the mappings describe, through the public storage API.</summary>
    /// <param name="root">The root storage of the container.</param>
    /// <param name="mappings">The map entries.</param>
    /// <param name="identifiers">The identifiers of the transform labels that the definitions name.</param>
    /// <param name="withDefinitions">Whether the DataSpaceInfo storage is written.</param>
    /// <param name="withTransforms">Whether the TransformInfo storage is written.</param>
    private static void WriteDataSpaces(StorageInfo root, DataSpaceMapping[] mappings, Dictionary<string, string> identifiers, bool withDefinitions = true, bool withTransforms = true)
    {
        var dataSpaces = root.CreateSubStorage(DataSpaceStorageName);
        CompoundStorageParityHelpers.WriteStream(dataSpaces.CreateStream(MapName), BuildMap(mappings));
        if (withDefinitions)
        {
            WriteDefinitions(dataSpaces.CreateSubStorage(InfoName), mappings);
        }

        if (!withTransforms)
        {
            return;
        }

        WriteTransforms(dataSpaces.CreateSubStorage(TransformsName), identifiers);
    }

    /// <summary>Writes one definition per distinct data space label of the mappings.</summary>
    /// <param name="definitions">The DataSpaceInfo storage.</param>
    /// <param name="mappings">The map entries.</param>
    private static void WriteDefinitions(StorageInfo definitions, DataSpaceMapping[] mappings)
    {
        foreach (var mapping in mappings)
        {
            if (definitions.StreamExists(mapping.Label))
            {
                continue;
            }

            CompoundStorageParityHelpers.WriteStream(definitions.CreateStream(mapping.Label), BuildDefinition(mapping.TransformLabels));
        }
    }

    /// <summary>Writes one transform storage per identifier label.</summary>
    /// <param name="transforms">The TransformInfo storage.</param>
    /// <param name="identifiers">The identifiers, keyed by transform label.</param>
    private static void WriteTransforms(StorageInfo transforms, Dictionary<string, string> identifiers)
    {
        foreach (var (label, identifier) in identifiers)
        {
            CompoundStorageParityHelpers.WriteStream(transforms.CreateSubStorage(label).CreateStream(PrimaryName), BuildTransform(identifier));
        }
    }

    /// <summary>Builds a data space map with one entry whose length field is given, so that a malformed entry can be written.</summary>
    /// <param name="entry">The entry bytes, without the entry length.</param>
    /// <param name="declaredLength">The entry length that the map states.</param>
    /// <returns>The bytes of the map.</returns>
    private static byte[] BuildRawMap(byte[] entry, int declaredLength)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderLength);
            writer.Write(1);
            writer.Write(declaredLength);
            writer.Write(entry);
        }

        return buffer.ToArray();
    }

    /// <summary>Builds one map entry for a reference with a single component of the given type.</summary>
    /// <param name="componentType">The component type of the reference.</param>
    /// <param name="element">The name of the element.</param>
    /// <param name="label">The label of the data space.</param>
    /// <returns>The entry bytes, without the entry length.</returns>
    private static byte[] BuildRawEntry(int componentType, string element, string label)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(1);
            writer.Write(componentType);
            writer.Write(PaddedString(element));
            writer.Write(PaddedString(label));
        }

        return buffer.ToArray();
    }

    /// <summary>Builds the data space map: a header, then one entry per mapped element.</summary>
    /// <param name="mappings">The map entries.</param>
    /// <returns>The bytes of the map.</returns>
    private static byte[] BuildMap(DataSpaceMapping[] mappings)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderLength);
            writer.Write(mappings.Length);
            foreach (var mapping in mappings)
            {
                var entry = BuildEntry(mapping);
                writer.Write(sizeof(int) + entry.Length);
                writer.Write(entry);
            }
        }

        return buffer.ToArray();
    }

    /// <summary>Builds one map entry: the reference to the element, then the label of its data space.</summary>
    /// <param name="mapping">The map entry.</param>
    /// <returns>The entry bytes, without the entry length.</returns>
    private static byte[] BuildEntry(DataSpaceMapping mapping)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(mapping.StoragePath.Length + 1);
            foreach (var storage in mapping.StoragePath)
            {
                writer.Write(StorageComponent);
                writer.Write(PaddedString(storage));
            }

            writer.Write(StreamComponent);
            writer.Write(PaddedString(mapping.Element));
            writer.Write(PaddedString(mapping.Label));
        }

        return buffer.ToArray();
    }

    /// <summary>Builds a data space definition: the header, then the labels of its transforms.</summary>
    /// <param name="transformLabels">The labels of the transforms.</param>
    /// <returns>The bytes of the definition.</returns>
    private static byte[] BuildDefinition(string[] transformLabels)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderLength);
            writer.Write(transformLabels.Length);
            foreach (var label in transformLabels)
            {
                writer.Write(PaddedString(label));
            }
        }

        return buffer.ToArray();
    }

    /// <summary>Builds the primary stream of a transform, which holds its identifier.</summary>
    /// <param name="identifier">The transform identifier.</param>
    /// <returns>The bytes of the primary stream.</returns>
    private static byte[] BuildTransform(string identifier)
    {
        var primary = PaddedString(identifier);
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderLength + primary.Length);
            writer.Write(StreamComponent);
            writer.Write(primary);
        }

        return buffer.ToArray();
    }

    /// <summary>Encodes a string as a byte length followed by its UTF-16 code units, padded to a 32-bit boundary.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] PaddedString(string text)
    {
        var bytes = Encoding.Unicode.GetBytes(text);
        var encoded = new byte[sizeof(int) + bytes.Length + ((DwordSize - (bytes.Length % DwordSize)) % DwordSize)];
        BinaryPrimitives.WriteInt32LittleEndian(encoded, bytes.Length);
        bytes.CopyTo(encoded, sizeof(int));
        return encoded;
    }

    /// <summary>Encodes text as UTF-8 bytes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>One entry of the data space map: the element it names, and the data space of that element.</summary>
    /// <param name="StoragePath">The storages that hold the element, from the root.</param>
    /// <param name="Element">The name of the element, which is a stream.</param>
    /// <param name="Label">The label of the data space.</param>
    /// <param name="TransformLabels">The labels of the transforms in the data space, in order.</param>
    private sealed record DataSpaceMapping(string[] StoragePath, string Element, string Label, string[] TransformLabels);
}
