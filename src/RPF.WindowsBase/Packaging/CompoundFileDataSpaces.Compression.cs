// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/IO/Packaging/CompoundFile/DataSpaceManager.cs.
using System.Buffers.Binary;
using System.Text;

namespace System.IO.Packaging;

/// <content>Defines the compression transform and data space in the data space parts of a container, and finds them for a stream.</content>
internal static partial class CompoundFileDataSpaces
{
    /// <summary>The label of the compression transform, as WPF names it.</summary>
    internal const string CompressionTransformLabel = "CompressionTransform";

    /// <summary>The label of the data space that holds the compression transform alone, as WPF names it.</summary>
    internal const string CompressionDataSpaceLabel = "NoEncryptionNormalCompression";

    /// <summary>The feature name in the version record of the instance data of the compression transform.</summary>
    internal const string CompressionFeatureName = "Microsoft.Metadata.CompressionTransform";

    /// <summary>The feature name in the version record of the data space parts.</summary>
    internal const string DataSpacesFeatureName = "Microsoft.Container.DataSpaces";

    /// <summary>The name of the stream that holds the version record of the data space parts.</summary>
    private const string DataSpaceVersionName = "Version";

    /// <summary>The transform identifier type that says the identifier is the name of a predefined transform.</summary>
    private const int PredefinedTransformName = 1;

    /// <summary>The padding of a string to a 32-bit boundary.</summary>
    private const int StringAlignment = 4;

    /// <summary>The version of the format that this code reads, updates and writes.</summary>
    private static readonly CompoundFileVersionPair CurrentVersion = new(1, 0);

    /// <summary>Gets the version record that the compression transform stores in its instance data.</summary>
    internal static CompoundFileFormatVersion CompressionVersion { get; } = new(CompressionFeatureName, CurrentVersion, CurrentVersion, CurrentVersion);

    /// <summary>Finds the primary stream of the transform of a stream that a data space of the compression transform alone covers.</summary>
    /// <param name="root">The container root.</param>
    /// <param name="targetPath">The logical path of the stream.</param>
    /// <returns>The primary stream of the transform, or <see langword="null"/> when the stream is not stored compressed.</returns>
    /// <exception cref="IOException">The data space parts are malformed.</exception>
    internal static CompoundFileNode? FindCompressionPrimary(CompoundFileNode root, string targetPath)
    {
        if (TryChild(root, DataSpaceStorageName) is not { IsStorage: true } || FindMapping(root, targetPath) is not { } match)
        {
            return null;
        }

        var definition = TryLabel(TryChild(match.Storage, DataSpaceInfoName), match.Label, isStorage: false);
        if (definition is null)
        {
            return null;
        }

        var reader = new PartReader(ReadPart(definition));
        var headerLength = reader.ReadInt32();
        var transformCount = reader.ReadInt32();
        if (headerLength < HeaderLength || transformCount != 1)
        {
            return null;
        }

        reader.Skip(headerLength - HeaderLength);
        var storage = TryLabel(TryChild(match.Storage, TransformInfoName), reader.ReadString(), isStorage: true);
        var primary = storage is null ? null : TryChild(storage, TransformPrimaryName);
        if (primary is not { IsStorage: false })
        {
            return null;
        }

        return string.Equals(ReadTransformIdentifier(primary, out _), CompressionTransformIdentifier, StringComparison.OrdinalIgnoreCase) ? primary : null;
    }

    /// <summary>Gets the instance data that follows the header of a transform primary stream.</summary>
    /// <param name="primary">The primary stream of the transform.</param>
    /// <param name="headerLength">Receives the length of the header.</param>
    /// <returns>The instance data, which is empty until the transform stores a version record.</returns>
    internal static byte[] ReadInstanceData(CompoundFileNode primary, out int headerLength)
    {
        var bytes = ReadPart(primary);
        _ = ReadTransformIdentifier(primary, out headerLength);
        return bytes.AsSpan(Math.Min(headerLength, bytes.Length)).ToArray();
    }

    /// <summary>Stores the instance data of a transform behind its header.</summary>
    /// <param name="primary">The primary stream of the transform.</param>
    /// <param name="headerLength">The length of the header, which stays as it is.</param>
    /// <param name="data">The instance data.</param>
    internal static void WriteInstanceData(CompoundFileNode primary, int headerLength, byte[] data)
    {
        var content = primary.Content!;
        content.Write(headerLength, data);
        content.SetLength(headerLength + data.Length);
    }

    /// <summary>
    /// Maps a stream to the data space of the compression transform, and defines the transform, the data space and the version record of the
    /// data space parts where the container does not have them yet.
    /// </summary>
    /// <param name="container">The container.</param>
    /// <param name="elementPath">The logical path of the stream, with the casing the stream was created with.</param>
    /// <exception cref="IOException">The data space parts are malformed.</exception>
    internal static void MapCompressed(CompoundFileContainer container, string elementPath)
    {
        var dataSpaces = GetOrCreateStorage(TryRootStorage(container), DataSpaceStorageName);
        if (TryChild(dataSpaces, DataSpaceVersionName) is null)
        {
            AddStream(dataSpaces, DataSpaceVersionName, new CompoundFileFormatVersion(DataSpacesFeatureName, CurrentVersion, CurrentVersion, CurrentVersion).ToBytes());
        }

        var transforms = GetOrCreateStorage(dataSpaces, TransformInfoName);
        if (TryChild(transforms, CompressionTransformLabel) is null)
        {
            var transform = AddStorage(transforms, CompressionTransformLabel);
            AddStream(transform, TransformPrimaryName, BuildTransformHeader(CompressionTransformIdentifier));
        }

        var definitions = GetOrCreateStorage(dataSpaces, DataSpaceInfoName);
        if (TryChild(definitions, CompressionDataSpaceLabel) is null)
        {
            AddStream(definitions, CompressionDataSpaceLabel, BuildDefinition(CompressionTransformLabel));
        }

        AddMapEntry(dataSpaces, elementPath, CompressionDataSpaceLabel);
        container.MarkStructureChanged();
    }

    /// <summary>Reads the identifier of a transform from its primary stream.</summary>
    /// <param name="primary">The primary stream.</param>
    /// <param name="headerLength">Receives the length of the header, which is where the instance data starts.</param>
    /// <returns>The identifier.</returns>
    private static string ReadTransformIdentifier(CompoundFileNode primary, out int headerLength)
    {
        var reader = new PartReader(ReadPart(primary));
        headerLength = reader.ReadInt32();
        _ = reader.ReadInt32();
        var identifier = reader.ReadString();
        if (headerLength < reader.Position)
        {
            throw Corrupt();
        }

        return identifier;
    }

    /// <summary>Gets a storage, creating it when it does not exist.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="name">The name of the storage.</param>
    /// <returns>The storage.</returns>
    private static CompoundFileNode GetOrCreateStorage(CompoundFileNode parent, string name) =>
        TryChild(parent, name) is { IsStorage: true } existing ? existing : AddStorage(parent, name);

    /// <summary>Gets the root node of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The root node.</returns>
    private static CompoundFileNode TryRootStorage(CompoundFileContainer container) => container.RootNode;

    /// <summary>Creates a storage below a storage.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="name">The name of the storage.</param>
    /// <returns>The storage.</returns>
    private static CompoundFileNode AddStorage(CompoundFileNode parent, string name)
    {
        var node = CompoundFileNode.CreateStorage(name);
        Stamp(node);
        parent.Children![name] = node;
        return node;
    }

    /// <summary>Creates a stream below a storage.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="name">The name of the stream.</param>
    /// <param name="bytes">The content of the stream.</param>
    private static void AddStream(CompoundFileNode parent, string name, byte[] bytes)
    {
        var content = new CompoundFileStreamContent();
        content.Write(0, bytes);
        var node = CompoundFileNode.CreateStream(name, content);
        Stamp(node);
        parent.Children![name] = node;
    }

    /// <summary>Sets the creation and modification time of a new element to now.</summary>
    /// <param name="node">The element.</param>
    private static void Stamp(CompoundFileNode node)
    {
        var now = CompoundFileContainer.NowFileTime;
        node.CreationTime = now;
        node.ModificationTime = now;
    }

    /// <summary>Builds the primary stream of a transform: its header and the identifier of the predefined transform.</summary>
    /// <param name="identifier">The identifier of the transform.</param>
    /// <returns>The bytes.</returns>
    private static byte[] BuildTransformHeader(string identifier)
    {
        var name = PaddedString(identifier);
        var bytes = new byte[HeaderLength + name.Length];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sizeof(int)), PredefinedTransformName);
        name.CopyTo(bytes, HeaderLength);
        return bytes;
    }

    /// <summary>Builds the definition of a data space that holds one transform.</summary>
    /// <param name="transformLabel">The label of the transform.</param>
    /// <returns>The bytes.</returns>
    private static byte[] BuildDefinition(string transformLabel)
    {
        var name = PaddedString(transformLabel);
        var bytes = new byte[HeaderLength + name.Length];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, HeaderLength);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sizeof(int)), 1);
        name.CopyTo(bytes, HeaderLength);
        return bytes;
    }

    /// <summary>Builds one entry of the data space map for a stream.</summary>
    /// <param name="elementPath">The logical path of the stream, with its storages separated by backslashes.</param>
    /// <param name="label">The label of the data space.</param>
    /// <returns>The bytes, which start with the length of the entry.</returns>
    private static byte[] BuildMapEntry(string elementPath, string label)
    {
        var segments = elementPath.Split('\\');
        using var buffer = new MemoryStream();
        WriteInt32(buffer, 0);
        WriteInt32(buffer, segments.Length);
        for (var i = 0; i < segments.Length; i++)
        {
            WriteInt32(buffer, i == segments.Length - 1 ? StreamComponent : StorageComponent);
            buffer.Write(PaddedString(segments[i]));
        }

        buffer.Write(PaddedString(label));
        var bytes = buffer.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(bytes, bytes.Length);
        return bytes;
    }

    /// <summary>Adds an entry to the data space map, replacing the entry of the same stream, and keeps the entries in the order of their paths.</summary>
    /// <param name="dataSpaces">The data space storage.</param>
    /// <param name="elementPath">The logical path of the stream.</param>
    /// <param name="label">The label of the data space.</param>
    private static void AddMapEntry(CompoundFileNode dataSpaces, string elementPath, string label)
    {
        var entries = new List<(string Key, byte[] Bytes)>();
        var extra = Array.Empty<byte>();
        var trailing = Array.Empty<byte>();
        if (TryChild(dataSpaces, DataSpaceMapName) is { IsStorage: false } existing)
        {
            var bytes = ReadPart(existing);
            var map = new PartReader(bytes);
            var headerLength = map.ReadInt32();
            var entryCount = map.ReadInt32();
            if (headerLength < HeaderLength || entryCount < 0)
            {
                throw Corrupt();
            }

            map.Skip(headerLength - HeaderLength);
            extra = bytes.AsSpan(HeaderLength, headerLength - HeaderLength).ToArray();
            ReadMapEntries(bytes, ref map, entryCount, entries);
            trailing = bytes.AsSpan(map.Position).ToArray();
        }

        var key = elementPath.ToUpperInvariant();
        _ = entries.RemoveAll(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        entries.Add((key, BuildMapEntry(elementPath, label)));
        entries.Sort(static (left, right) => string.CompareOrdinal(left.Key, right.Key));
        WriteMapEntries(dataSpaces, extra, entries, trailing);
    }

    /// <summary>Reads the entries of a map and keeps their bytes.</summary>
    /// <param name="bytes">The bytes of the map.</param>
    /// <param name="map">The reader, positioned at the first entry.</param>
    /// <param name="entryCount">The number of entries.</param>
    /// <param name="entries">Receives the path and the bytes of each entry.</param>
    private static void ReadMapEntries(byte[] bytes, ref PartReader map, int entryCount, List<(string Key, byte[] Bytes)> entries)
    {
        if (entryCount > map.Remaining / MinimumEntryLength)
        {
            throw Corrupt();
        }

        for (var i = 0; i < entryCount; i++)
        {
            var start = map.Position;
            var length = map.ReadInt32();
            var element = ReadReference(ref map);
            _ = map.ReadString();
            if (length != map.Position - start)
            {
                throw Corrupt();
            }

            entries.Add((element ?? string.Empty, bytes.AsSpan(start, length).ToArray()));
        }
    }

    /// <summary>Stores the data space map.</summary>
    /// <param name="dataSpaces">The data space storage.</param>
    /// <param name="extra">The header bytes beyond the two values that are known.</param>
    /// <param name="entries">The entries in order.</param>
    /// <param name="trailing">The bytes after the entries.</param>
    private static void WriteMapEntries(CompoundFileNode dataSpaces, byte[] extra, List<(string Key, byte[] Bytes)> entries, byte[] trailing)
    {
        var size = HeaderLength + extra.Length + trailing.Length;
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index].Bytes;
            size += entry.Length;
        }

        var result = new byte[size];
        BinaryPrimitives.WriteInt32LittleEndian(result, HeaderLength + extra.Length);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(sizeof(int)), entries.Count);
        extra.CopyTo(result, HeaderLength);
        var position = HeaderLength + extra.Length;
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index].Bytes;
            entry.CopyTo(result, position);
            position += entry.Length;
        }

        trailing.CopyTo(result, position);
        if (TryChild(dataSpaces, DataSpaceMapName) is { IsStorage: false } mapNode)
        {
            var content = mapNode.Content!;
            content.Write(0, result);
            content.SetLength(result.Length);
            return;
        }

        AddStream(dataSpaces, DataSpaceMapName, result);
    }

    /// <summary>Encodes a string as a byte length followed by its UTF-16 code units, padded to a 32-bit boundary.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] PaddedString(string text)
    {
        var characters = Encoding.Unicode.GetBytes(text);
        var padding = characters.Length == 0 ? 0 : (StringAlignment - (characters.Length % StringAlignment)) % StringAlignment;
        var encoded = new byte[sizeof(int) + characters.Length + padding];
        BinaryPrimitives.WriteInt32LittleEndian(encoded, characters.Length);
        characters.CopyTo(encoded, sizeof(int));
        return encoded;
    }

    /// <summary>Writes a little-endian 32-bit value.</summary>
    /// <param name="stream">The destination.</param>
    /// <param name="value">The value.</param>
    private static void WriteInt32(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        stream.Write(bytes);
    }
}
