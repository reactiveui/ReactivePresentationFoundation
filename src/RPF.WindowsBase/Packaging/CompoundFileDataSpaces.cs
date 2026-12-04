// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.IO.Packaging;

/// <summary>
/// Reads the data space parts of a container to find the streams whose stored bytes are transformed, by compression or rights management.
/// RPF does not apply the transforms, so opening one of those streams fails rather than returning the stored bytes.
/// </summary>
internal static partial class CompoundFileDataSpaces
{
    /// <summary>The identifier of the compression transform.</summary>
    internal const string CompressionTransformIdentifier = "{86DE7F2B-DDCE-486d-B016-405BBE82B8BC}";

    /// <summary>The identifier of the rights management encryption transform.</summary>
    internal const string RightsManagementTransformIdentifier = "{C73DFACD-061F-43B0-8B64-0C620D2A8B50}";

    /// <summary>The name of the storage that holds the data space parts.</summary>
    private const string DataSpaceStorageName = "\u0006DataSpaces";

    /// <summary>The reserved storage path in the reference map's invariant casing.</summary>
    private const string DataSpaceStoragePath = "\u0006DATASPACES";

    /// <summary>The name of the stream that maps elements to data spaces.</summary>
    private const string DataSpaceMapName = "DataSpaceMap";

    /// <summary>The name of the storage that holds one definition stream per data space.</summary>
    private const string DataSpaceInfoName = "DataSpaceInfo";

    /// <summary>The name of the storage that holds one storage per transform.</summary>
    private const string TransformInfoName = "TransformInfo";

    /// <summary>The name of the stream inside a transform storage that holds the transform identifier.</summary>
    private const string TransformPrimaryName = "\u0006Primary";

    /// <summary>The size of the two-value header that starts the map, and the definition and transform parts.</summary>
    private const int HeaderLength = 2 * sizeof(int);

    /// <summary>The smallest possible map entry: its length, the component count of its reference and the length of its label.</summary>
    private const int MinimumEntryLength = 3 * sizeof(int);

    /// <summary>The component type of a stream in a container reference.</summary>
    private const int StreamComponent = 0;

    /// <summary>The component type of a storage in a container reference.</summary>
    private const int StorageComponent = 1;

    /// <summary>Determines why a stream cannot be read as stored, and whether a data space covers it.</summary>
    /// <param name="root">The root node of the container.</param>
    /// <param name="targetPath">The logical stream path.</param>
    /// <param name="validateClasses">Whether to apply WPF envelope transform class validation.</param>
    /// <param name="mapped">Receives whether the data space map names the stream, which includes a data space with no transform.</param>
    /// <param name="rightsManaged">Receives whether the stack contains a rights-management transform.</param>
    /// <returns>The reason, or <see langword="null"/> when no data space transform applies to the stream.</returns>
    /// <exception cref="IOException">The data space parts are malformed, so the transform of the stream cannot be determined.</exception>
    internal static string? UnsupportedReason(CompoundFileNode root, string targetPath, bool validateClasses, out bool mapped, out bool rightsManaged)
    {
        var mapping = FindMapping(root, targetPath);
        mapped = mapping.HasValue;
        rightsManaged = false;
        if (mapping is not { } match)
        {
            return null;
        }

        var transforms = ReadStack(match.Storage, match.Label, validateClasses, stopAtRightsManagement: validateClasses);

        // A data space of the compression transform alone is applied when the stream is opened.
        if (!validateClasses && FindCompressionPrimary(root, targetPath) is not null)
        {
            return null;
        }

        foreach (var transform in transforms)
        {
            rightsManaged |= string.Equals(transform!.Identifier, RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase);
        }

        return transforms.Count == 0 ? null : ReasonForTransform(transforms[0]!.Identifier);
    }

    /// <summary>Gets the recognized compression and encryption options of a mapped stream.</summary>
    /// <param name="root">The container root.</param>
    /// <param name="targetPath">The logical stream path.</param>
    /// <returns>The compression and encryption options.</returns>
    internal static (CompressionOption Compression, EncryptionOption Encryption) GetOptions(CompoundFileNode root, string targetPath)
    {
        var compression = CompressionOption.NotCompressed;
        var encryption = EncryptionOption.None;
        if (FindMapping(root, targetPath) is { } match)
        {
            foreach (var transform in ReadStack(match.Storage, match.Label, validateClasses: true))
            {
                var identifier = transform!.Identifier;
                if (string.Equals(identifier, CompressionTransformIdentifier, StringComparison.OrdinalIgnoreCase))
                {
                    compression = CompressionOption.Maximum;
                }
                else if (string.Equals(identifier, RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase))
                {
                    encryption = EncryptionOption.RightsManagement;
                }
            }
        }

        return (compression, encryption);
    }

    /// <summary>
    /// Removes the map entries that name a node, or a node below it, before that node is destroyed. Without this, a stream created later under
    /// the same name would be read through the data space of the element that was destroyed. When no entry is left, the map stream is removed,
    /// as WPF does, and the caller marks the container as changed.
    /// </summary>
    /// <param name="root">The root node of the container.</param>
    /// <param name="elementPath">The logical path of the element that is about to be destroyed.</param>
    /// <param name="isStorage">Whether to remove mapped descendants.</param>
    /// <exception cref="IOException">The data space map is malformed.</exception>
    internal static void RemoveMappingsFor(CompoundFileNode root, string elementPath, bool isStorage)
    {
        elementPath = elementPath.ToUpperInvariant();
        var dataSpaces = TryChild(root, DataSpaceStorageName);

        // The map is not edited when it is itself being destroyed, and the parts of the data space storage are never mapped.
        if (dataSpaces is not { IsStorage: true } || IsWithin(elementPath, DataSpaceStoragePath))
        {
            return;
        }

        var mapNode = TryChild(dataSpaces, DataSpaceMapName);
        if (mapNode is not { IsStorage: false })
        {
            return;
        }

        var bytes = ReadPart(mapNode);
        var map = new PartReader(bytes);
        var headerLength = map.ReadInt32();
        var entryCount = map.ReadInt32();
        if (headerLength < HeaderLength || entryCount < 0)
        {
            throw Corrupt();
        }

        map.Skip(headerLength - HeaderLength);
        var kept = KeptEntries(elementPath, isStorage, ref map, entryCount);
        if (kept.Count == entryCount)
        {
            return;
        }

        if (kept.Count == 0)
        {
            _ = dataSpaces.Children?.Remove(DataSpaceMapName);
            mapNode.ReleaseContents();
            return;
        }

        WriteMap(mapNode, bytes, headerLength, kept, map.Position);
    }

    /// <summary>Finds the last case-insensitive map entry for a logical stream path.</summary>
    /// <param name="root">The container root.</param>
    /// <param name="targetPath">The logical stream path.</param>
    /// <returns>The effective mapping, if present.</returns>
    private static (CompoundFileNode Storage, string Label)? FindMapping(CompoundFileNode root, string targetPath)
    {
        targetPath = targetPath.ToUpperInvariant();
        var dataSpaces = TryChild(root, DataSpaceStorageName);
        if (dataSpaces is not { IsStorage: true } || IsWithin(targetPath, DataSpaceStoragePath)
            || TryChild(dataSpaces, DataSpaceMapName) is not { IsStorage: false } mapNode)
        {
            return null;
        }

        var map = new PartReader(ReadPart(mapNode));
        var headerLength = map.ReadInt32();
        var entryCount = map.ReadInt32();
        if (headerLength < HeaderLength || entryCount < 0)
        {
            throw Corrupt();
        }

        map.Skip(headerLength - HeaderLength);
        string? matchedLabel = null;
        for (var i = 0; i < entryCount; i++)
        {
            var entryLength = map.ReadInt32();
            var entryStart = map.Position - sizeof(int);
            var element = ReadReference(ref map);
            var label = map.ReadString();
            if (entryLength != map.Position - entryStart)
            {
                throw Corrupt();
            }

            if (string.Equals(element, targetPath, StringComparison.Ordinal))
            {
                matchedLabel = label;
            }
        }

        return matchedLabel is null ? null : (dataSpaces, matchedLabel);
    }

    /// <summary>Reads the entries of a map and lists the ones that do not name the destroyed node or a node below it.</summary>
    /// <param name="elementPath">The logical path of the element that is about to be destroyed.</param>
    /// <param name="isStorage">Whether to remove mapped descendants.</param>
    /// <param name="map">The reader, positioned at the first entry.</param>
    /// <param name="entryCount">The number of entries.</param>
    /// <returns>The byte range of each entry that is kept.</returns>
    private static List<(int Start, int Length)> KeptEntries(string elementPath, bool isStorage, ref PartReader map, int entryCount)
    {
        // The count is checked against the bytes that remain before the list is sized, so a corrupt count cannot force a large allocation.
        if (entryCount > map.Remaining / MinimumEntryLength)
        {
            throw Corrupt();
        }

        var kept = new List<(int Start, int Length)>(entryCount);
        for (var i = 0; i < entryCount; i++)
        {
            var entryStart = map.Position;
            var entryLength = map.ReadInt32();
            var element = ReadReference(ref map);
            _ = map.ReadString();
            if (entryLength != map.Position - entryStart)
            {
                throw Corrupt();
            }

            if (!string.Equals(element, elementPath, StringComparison.Ordinal)
                && (!isStorage || element is null || !IsWithin(element, elementPath)))
            {
                kept.Add((entryStart, entryLength));
            }
        }

        return kept;
    }

    /// <summary>Stores a map without its removed entries. The header keeps its extra bytes, the entry count is updated, and the bytes after the entries are kept.</summary>
    /// <param name="mapNode">The map stream.</param>
    /// <param name="bytes">The bytes of the map as it was read.</param>
    /// <param name="headerLength">The length of the header.</param>
    /// <param name="kept">The byte range of each entry that is kept.</param>
    /// <param name="trailingStart">The offset of the first byte after the last entry.</param>
    private static void WriteMap(CompoundFileNode mapNode, byte[] bytes, int headerLength, List<(int Start, int Length)> kept, int trailingStart)
    {
        var size = headerLength + (bytes.Length - trailingStart);
        foreach (var (_, length) in kept)
        {
            size += length;
        }

        var result = new byte[size];
        bytes.AsSpan(0, headerLength).CopyTo(result);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(sizeof(int)), kept.Count);
        var position = headerLength;
        foreach (var (start, length) in kept)
        {
            bytes.AsSpan(start, length).CopyTo(result.AsSpan(position));
            position += length;
        }

        bytes.AsSpan(trailingStart).CopyTo(result.AsSpan(position));
        var content = mapNode.Content!;
        content.Write(0, result);
        content.SetLength(result.Length);
    }

    /// <summary>Checks whether a logical path identifies a storage or one of its descendants.</summary>
    /// <param name="path">The logical element path.</param>
    /// <param name="storage">The logical storage path.</param>
    /// <returns>Whether the path is the storage or a descendant.</returns>
    private static bool IsWithin(string path, string storage)
        => path.StartsWith(storage, StringComparison.Ordinal) && (path.Length == storage.Length || path[storage.Length] == '\\');

    /// <summary>Reads a container reference and reconstructs its logical stream path.</summary>
    /// <param name="reader">The reader positioned at the reference.</param>
    /// <returns>The logical stream path, or <see langword="null"/> for a storage reference.</returns>
    private static string? ReadReference(ref PartReader reader)
    {
        var componentCount = reader.ReadInt32();
        if (componentCount < 0)
        {
            throw Corrupt();
        }

        var storages = new List<string>();
        string? streamName = null;
        for (var i = 0; i < componentCount; i++)
        {
            var type = reader.ReadInt32();
            var name = reader.ReadString();

            // A stream names the element itself, so no component may follow it.
            if (streamName is not null)
            {
                throw Corrupt();
            }

            if (type == StorageComponent)
            {
                storages.Add(name);
            }
            else if (type == StreamComponent)
            {
                streamName = name;
            }
            else
            {
                throw Corrupt();
            }
        }

        if (streamName is null)
        {
            return null;
        }

        var storagePath = string.Join('\\', storages);
        return (storagePath.Length == 0 ? streamName : $"{storagePath}\\{streamName}").ToUpperInvariant();
    }

    /// <summary>Reads the transform identifiers of a data space.</summary>
    /// <param name="dataSpaces">The data space storage.</param>
    /// <param name="label">The label of the data space.</param>
    /// <param name="validateClasses">Whether to apply WPF envelope transform class validation.</param>
    /// <param name="stopAtRightsManagement">Whether opening the stream stops at an uninitialized rights-management transform.</param>
    /// <returns>The serialized transform classes in stack order.</returns>
    private static List<EncryptedPackageDataSpaceReader.TransformDefinition?> ReadStack(CompoundFileNode dataSpaces, string label, bool validateClasses, bool stopAtRightsManagement = false)
    {
        var definitions = TryChild(dataSpaces, DataSpaceInfoName);
        var definition = validateClasses
            ? TryLabel(definitions, label, isStorage: false)
            : Child(Child(dataSpaces, DataSpaceInfoName, isStorage: true), label, isStorage: false);

        // WPF dereferences a missing data-space definition when resolving an envelope stream.
        var reader = new PartReader(ReadPart(definition!));
        var headerLength = reader.ReadInt32();
        var transformCount = reader.ReadInt32();
        if (headerLength < HeaderLength || transformCount < 0)
        {
            throw Corrupt();
        }

        reader.Skip(headerLength - HeaderLength);
        var transforms = new List<EncryptedPackageDataSpaceReader.TransformDefinition?>();
        var count = validateClasses ? transformCount : Math.Min(transformCount, 1);
        for (var i = 0; i < count; i++)
        {
            var transformLabel = reader.ReadString();
            var transform = ReadTransformDefinition(dataSpaces, transformLabel, validateClasses);
            transforms.Add(transform);
            if (stopAtRightsManagement && (transform is null || string.Equals(transform.Identifier, RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase)))
            {
                break;
            }
        }

        return transforms;
    }

    /// <summary>Gets the reason the selected transform cannot be applied.</summary>
    /// <param name="identifier">The transform class identifier.</param>
    /// <returns>The diagnostic for the unavailable transform.</returns>
    private static string ReasonForTransform(string identifier) =>
        identifier switch
        {
            _ when string.Equals(identifier, CompressionTransformIdentifier, StringComparison.OrdinalIgnoreCase) => CompoundFileMessages.CompressionNotSupported,
            _ when string.Equals(identifier, RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase) => CompoundFileMessages.RightsManagementNotSupported,
            _ => string.Format(CultureInfo.CurrentCulture, CompoundFileMessages.DataSpaceTransformNotSupportedFormat, identifier),
        };

    /// <summary>Reads a transform class from its primary stream.</summary>
    /// <param name="dataSpaces">The data space storage.</param>
    /// <param name="transformLabel">The label of the transform.</param>
    /// <param name="validateClass">Whether to apply WPF envelope transform class validation.</param>
    /// <returns>The class information, or null for a missing envelope transform label.</returns>
    private static EncryptedPackageDataSpaceReader.TransformDefinition? ReadTransformDefinition(CompoundFileNode dataSpaces, string transformLabel, bool validateClass)
    {
        var transformInfo = TryChild(dataSpaces, TransformInfoName);
        var storage = validateClass
            ? TryLabel(transformInfo, transformLabel, isStorage: true)
            : Child(Child(dataSpaces, TransformInfoName, isStorage: true), transformLabel, isStorage: true);
        if (storage is not { IsStorage: true })
        {
            return null;
        }

        var primary = Child(storage, TransformPrimaryName, isStorage: false);
        var reader = new PartReader(ReadPart(primary));
        var headerLength = reader.ReadInt32();
        var classType = reader.ReadInt32();
        if (headerLength < 0)
        {
            throw Corrupt();
        }

        var definition = new EncryptedPackageDataSpaceReader.TransformDefinition(classType, reader.ReadString());
        if (validateClass)
        {
            EncryptedPackageDataSpaceReader.ValidateTransform(definition);
        }

        return definition;
    }

    /// <summary>Reads the whole content of a stream part. The stream length bounds the read, and WPF sets no other limit on a part.</summary>
    /// <param name="node">The stream node.</param>
    /// <returns>The content.</returns>
    /// <exception cref="IOException">The part is longer than an array can hold, or it cannot be read in full.</exception>
    private static byte[] ReadPart(CompoundFileNode node)
    {
        var content = node.Content!;
        var length = content.Length;
        if (length > Array.MaxLength)
        {
            throw Corrupt();
        }

        var bytes = new byte[length];
        if (content.Read(0, bytes) != length)
        {
            throw Corrupt();
        }

        return bytes;
    }

    /// <summary>Finds a child element, returning <see langword="null"/> when it does not exist.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="name">The child name.</param>
    /// <returns>The child, or <see langword="null"/>.</returns>
    private static CompoundFileNode? TryChild(CompoundFileNode parent, string name)
        => parent.Children is { } children && children.TryGetValue(name, out var child) ? child : null;

    /// <summary>Finds a WPF label using the metadata comparer, which differs from the directory name comparer.</summary>
    /// <param name="parent">The label's containing storage.</param>
    /// <param name="label">The requested metadata label.</param>
    /// <param name="isStorage">Whether the label must identify a storage.</param>
    /// <returns>The labeled element, if present.</returns>
    private static CompoundFileNode? TryLabel(CompoundFileNode? parent, string label, bool isStorage)
    {
        var child = parent is null ? null : TryChild(parent, label);
        return child is not null && child.IsStorage == isStorage && string.Equals(child.Name, label, StringComparison.OrdinalIgnoreCase) ? child : null;
    }

    /// <summary>Finds a child element that a data space part requires, failing when it is missing or of the wrong kind.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="name">The child name.</param>
    /// <param name="isStorage">Whether the child must be a storage rather than a stream.</param>
    /// <returns>The child.</returns>
    private static CompoundFileNode Child(CompoundFileNode parent, string name, bool isStorage)
    {
        var child = TryChild(parent, name);
        return child is not null && child.IsStorage == isStorage ? child : throw Corrupt();
    }

    /// <summary>Creates the exception for a data space part that cannot be read.</summary>
    /// <returns>The exception.</returns>
    private static IOException Corrupt() => new(CompoundFileMessages.CorruptContainer);

    /// <summary>Reads the little-endian values and length-prefixed, padded strings of a data space part.</summary>
    private ref struct PartReader
    {
        /// <summary>The alignment of the strings in a data space part, in bytes.</summary>
        private const int DwordSize = 4;

        /// <summary>The part bytes.</summary>
        private readonly ReadOnlySpan<byte> _bytes;

        /// <summary>The offset of the next byte to read.</summary>
        private int _position;

        /// <summary>Initializes a new instance of the <see cref="PartReader"/> struct.</summary>
        /// <param name="bytes">The part bytes.</param>
        internal PartReader(ReadOnlySpan<byte> bytes)
        {
            _bytes = bytes;
        }

        /// <summary>Gets the offset of the next byte to read.</summary>
        internal readonly int Position => _position;

        /// <summary>Gets the number of bytes that remain to be read.</summary>
        internal readonly int Remaining => _bytes.Length - _position;

        /// <summary>Reads a little-endian 32-bit value.</summary>
        /// <returns>The value.</returns>
        internal int ReadInt32()
        {
            Require(sizeof(int));
            var value = BinaryPrimitives.ReadInt32LittleEndian(_bytes.Slice(_position, sizeof(int)));
            _position += sizeof(int);
            return value;
        }

        /// <summary>Skips bytes.</summary>
        /// <param name="count">The number of bytes to skip.</param>
        internal void Skip(int count)
        {
            if (count < 0)
            {
                throw Corrupt();
            }

            Require(count);
            _position += count;
        }

        /// <summary>Reads a string whose byte length is prefixed, and whose end is padded to a 32-bit boundary.</summary>
        /// <returns>The string.</returns>
        internal string ReadString()
        {
            var byteLength = ReadInt32();
            if (byteLength < 0 || byteLength % sizeof(char) != 0)
            {
                throw Corrupt();
            }

            Require(byteLength);
            var text = Encoding.Unicode.GetString(_bytes.Slice(_position, byteLength));
            _position += byteLength;
            Skip((DwordSize - (byteLength % DwordSize)) % DwordSize);
            return text;
        }

        /// <summary>Fails when fewer bytes than requested remain.</summary>
        /// <param name="count">The number of bytes that are needed.</param>
        private readonly void Require(int count)
        {
            if (count <= _bytes.Length - _position)
            {
                return;
            }

            throw Corrupt();
        }
    }
}
