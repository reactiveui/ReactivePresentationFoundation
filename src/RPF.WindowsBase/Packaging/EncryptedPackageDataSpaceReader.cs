// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>Reads the data-space metadata initialized by WPF before probing the encrypted-package marker.</summary>
internal static class EncryptedPackageDataSpaceReader
{
    /// <summary>The known map and definition header size.</summary>
    private const int HeaderSize = 2 * sizeof(int);

    /// <summary>The largest preserved header extension.</summary>
    private const int MaximumExtensionSize = 8192;

    /// <summary>The fixed buffer used when consuming transform instance content.</summary>
    private const int ReadBufferSize = 4096;

    /// <summary>Provides lazy access to only the storage elements requested by metadata initialization.</summary>
    internal interface IDataSpaceStorage
    {
        /// <summary>Opens an existing stream, or returns null. The caller disposes the returned stream.</summary>
        /// <param name="name">The direct child name.</param>
        /// <returns>The stream, or null when no stream has this name.</returns>
        Stream? OpenStream(string name);

        /// <summary>Opens an existing direct child storage.</summary>
        /// <param name="name">The direct child name.</param>
        /// <returns>The storage, or null when absent.</returns>
        IDataSpaceStorage? OpenStorage(string name);

        /// <summary>Enumerates direct child stream names in storage enumeration order.</summary>
        /// <returns>The stream names.</returns>
        IEnumerable<string> GetStreamNames();

        /// <summary>Enumerates direct child storage names in storage enumeration order.</summary>
        /// <returns>The storage names.</returns>
        IEnumerable<string> GetStorageNames();
    }

    /// <summary>Validates the existing DataSpaces storage in WPF initialization order.</summary>
    /// <param name="dataSpaces">The existing DataSpaces storage.</param>
    internal static void Validate(IDataSpaceStorage dataSpaces) => _ = Initialize(dataSpaces);

    /// <summary>Initializes the existing DataSpaces metadata and retains its reference map.</summary>
    /// <param name="dataSpaces">The existing DataSpaces storage.</param>
    /// <returns>The initialized reference map used by subsequent stream lookups.</returns>
    internal static ReferenceMap Initialize(IDataSpaceStorage dataSpaces)
    {
        var references = new ReferenceMap();
        using (var map = dataSpaces.OpenStream("DataSpaceMap"))
        {
            if (map is not null)
            {
                ReadVersion(dataSpaces);
                ReadMap(map, references);
            }
        }

        if (dataSpaces.OpenStorage("DataSpaceInfo") is { } definitions)
        {
            foreach (var name in definitions.GetStreamNames())
            {
                using var stream = definitions.OpenStream(name)!;
                using var reader = new BinaryReader(stream, Encoding.Unicode);
                var count = ReadHeader(reader);
                var stack = new List<string>();
                for (var i = 0; i < count; i++)
                {
                    stack.Add(ReadString(reader));
                }

                references.SetDefinition(name, stack);
            }
        }

        if (dataSpaces.OpenStorage("TransformInfo") is { } transforms)
        {
            foreach (var name in transforms.GetStorageNames())
            {
                var storage = transforms.OpenStorage(name)!;
                using var stream = storage.OpenStream("\u0006Primary") ?? throw MissingPrimary();
                references.SetTransform(name, ReadTransform(stream) with { Label = name });
            }
        }

        return references;
    }

    /// <summary>Checks the class information WPF uses to instantiate the mapped transform.</summary>
    /// <param name="transform">The transform to validate.</param>
    internal static void ValidateTransform(TransformDefinition transform)
    {
        if (transform.Type != 1)
        {
            throw new NotSupportedException(SR.TransformTypeUnsupported);
        }

        if (string.Equals(transform.Identifier, CompoundFileDataSpaces.RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase)
            || string.Equals(transform.Identifier, CompoundFileDataSpaces.CompressionTransformIdentifier, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new ArgumentException(SR.TransformLabelUndefined);
    }

    /// <summary>Reads the signed version fields checked by WPF's VersionPair constructor.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <returns>The major and minor version.</returns>
    [SuppressMessage("Usage", "PSH1409", Justification = "WPF requires the localized VersionPair negative-component message and parameter name.")]
    internal static (short Major, short Minor) ReadVersionPair(BinaryReader reader)
    {
        var major = reader.ReadInt16();
        var minor = reader.ReadInt16();
        if (major < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(major), SR.VersionNumberComponentNegative);
        }

        if (minor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minor), SR.VersionNumberComponentNegative);
        }

        return (major, minor);
    }

    /// <summary>Reads WPF's byte-length-prefixed padded UTF-16 string, including odd byte lengths.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <returns>The string.</returns>
    internal static string ReadString(BinaryReader reader) => ReadString(reader, out _);

    /// <summary>Creates the WPF IStorage.OpenStream failure for a missing transform primary stream.</summary>
    /// <returns>The I/O exception containing the native structured-storage error.</returns>
    [SuppressMessage(
        "Usage",
        "CA2201:Do not raise reserved exception types",
        Justification = "WPF exposes the IStorage.OpenStream COMException as the inner exception for a missing transform primary stream.")]
    private static IOException MissingPrimary()
    {
        const int storageFileNotFound = unchecked((int)0x80030002);
        return new(SR.UnableToOpenStream, new COMException(SR.Format(SR.NamedAPIFailure, "IStorage.OpenStream"), storageFileNotFound));
    }

    /// <summary>Reads the map header and all mappings without resolving their references.</summary>
    /// <param name="stream">The map stream.</param>
    /// <param name="references">The map initialized in record order.</param>
    private static void ReadMap(Stream stream, ReferenceMap references)
    {
        using var reader = new BinaryReader(stream, Encoding.Unicode);
        var count = ReadHeader(reader);
        for (var i = 0; i < count; i++)
        {
            var length = reader.ReadInt32();
            if (length < 0)
            {
                throw new FileFormatException(SR.CorruptedData);
            }

            var referenceSize = ReadReference(reader, out var reference);
            var label = ReadString(reader, out var labelSize);
            references.Set(reference, label);
            if (checked(sizeof(int) + referenceSize + labelSize) != length)
            {
                throw new IOException(SR.DataSpaceMapEntryInvalid);
            }
        }
    }

    /// <summary>Reads a map or definition header, including preserved extension bytes.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <returns>The number of following records.</returns>
    private static int ReadHeader(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        var count = reader.ReadInt32();
        if (length < HeaderSize || count < 0)
        {
            throw new FileFormatException(SR.CorruptedData);
        }

        ReadExtension(reader, length - HeaderSize);
        return count;
    }

    /// <summary>Reads preserved extension bytes, subject to WPF's 8 KiB limit.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="length">The extension length.</param>
    private static void ReadExtension(BinaryReader reader, int length)
    {
        if (length is >= 0 and <= MaximumExtensionSize && reader.ReadBytes(length).Length == length)
        {
            return;
        }

        throw new FileFormatException(SR.CorruptedData);
    }

    /// <summary>Reads the transform primary header and all remaining instance bytes.</summary>
    /// <param name="stream">The transform primary stream.</param>
    /// <returns>The transform type and identifier.</returns>
    private static TransformDefinition ReadTransform(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.Unicode);
        var header = reader.ReadInt32();
        var type = reader.ReadInt32();
        if (header < 0)
        {
            throw new FileFormatException(SR.CorruptedData);
        }

        var identifier = ReadString(reader);
        ReadExtension(reader, checked((int)(header - stream.Position)));
        var instanceDataOffset = stream.Position;
        var remaining = checked((int)(stream.Length - stream.Position));

        // Opening leaves the version and license records inside the instance data uninterpreted.
        Span<byte> buffer = stackalloc byte[ReadBufferSize];
        while (remaining > 0)
        {
            var count = Math.Min(remaining, buffer.Length);
            stream.ReadExactly(buffer[..count]);
            remaining -= count;
        }

        return new(type, identifier) { InstanceDataOffset = instanceDataOffset };
    }

    /// <summary>Reads the optional version stream before the map.</summary>
    /// <param name="dataSpaces">The data-space storage.</param>
    private static void ReadVersion(IDataSpaceStorage dataSpaces)
    {
        using var stream = dataSpaces.OpenStream(nameof(Version));
        if (stream is null)
        {
            return;
        }

        using var reader = new BinaryReader(stream, Encoding.Unicode);
        var feature = ReadString(reader);
        var minimum = ReadVersionPair(reader);
        _ = ReadVersionPair(reader);
        _ = ReadVersionPair(reader);
        if (!string.Equals(feature, "Microsoft.Container.DataSpaces", StringComparison.OrdinalIgnoreCase))
        {
            throw new FileFormatException(SR.Format(SR.InvalidTransformFeatureName, feature, "Microsoft.Container.DataSpaces"));
        }

        if (minimum.Major < 1 || (minimum.Major == 1 && minimum.Minor == 0))
        {
            return;
        }

        throw new FileFormatException(SR.Format(SR.ReaderVersionError, $"({minimum.Major},{minimum.Minor})", "(1,0)"));
    }

    /// <summary>Reads a padded string and reports its declared serialized size.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="size">The serialized size used by WPF map-entry validation.</param>
    /// <returns>The string.</returns>
    private static string ReadString(BinaryReader reader, out int size)
    {
        var length = reader.ReadInt32();
        if (length < 0 || reader.BaseStream.Length < length / sizeof(char))
        {
            throw new FileFormatException(SR.InvalidStringFormat);
        }

        var value = ReadCharacters(reader, length / sizeof(char));
        var padding = (sizeof(int) - (length % sizeof(int))) % sizeof(int);
        if (value.Length != length / sizeof(char) || reader.ReadBytes(padding).Length != padding)
        {
            throw new FileFormatException(SR.InvalidStringFormat);
        }

        size = checked(length + padding + sizeof(int));
        return value;
    }

    /// <summary>Reads UTF-16 characters without allocating from an untrusted declared length.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="count">The declared number of characters.</param>
    /// <returns>The characters actually present in the stream.</returns>
    private static string ReadCharacters(BinaryReader reader, int count)
    {
        var builder = new StringBuilder();
        Span<char> buffer = stackalloc char[ReadBufferSize / sizeof(char)];
        while (count > 0)
        {
            var read = reader.Read(buffer[..Math.Min(count, buffer.Length)]);
            if (read == 0)
            {
                break;
            }

            _ = builder.Append(buffer[..read]);
            count -= read;
        }

        return builder.ToString();
    }

    /// <summary>Reads a logical container reference without requiring its target to exist.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="reference">The parsed logical reference.</param>
    /// <returns>The declared serialized size of the reference.</returns>
    private static int ReadReference(BinaryReader reader, out MapReference reference)
    {
        var count = reader.ReadInt32();
        if (count < 0)
        {
            throw new FileFormatException(SR.CFRCorrupt);
        }

        var size = sizeof(int);
        var storages = new List<string>();
        string? stream = null;
        for (var i = 0; i < count; i++)
        {
            var kind = reader.ReadInt32();
            size = checked(size + sizeof(int));
            if (kind == 1)
            {
                if (stream is not null)
                {
                    throw new FileFormatException(SR.CFRCorruptStgFollowStm);
                }

                storages.Add(ReadString(reader, out var storageSize));
                size = checked(size + storageSize);
                continue;
            }

            if (kind != 0)
            {
                throw new FileFormatException(SR.UnknownReferenceComponentType);
            }

            if (stream is not null)
            {
                throw new FileFormatException(SR.CFRCorruptMultiStream);
            }

            stream = ReadString(reader, out var streamSize);
            size = checked(size + streamSize);
        }

        ValidateReferencePath(storages, stream);
        var path = string.Join('\\', storages);
        if (stream is not null)
        {
            path = path.Length == 0 ? stream : path + '\\' + stream;
        }

        reference = new(stream is not null, path.ToUpperInvariant());
        return size;
    }

    /// <summary>Applies the reference constructors' path validation after reading all components.</summary>
    /// <param name="storages">The storage path components.</param>
    /// <param name="stream">The stream name, or null for a storage reference.</param>
    private static void ValidateReferencePath(List<string> storages, string? stream)
    {
        ValidateStorageComponents(storages);

        var path = string.Join('\\', storages);
        if (stream is not null)
        {
            path = path.Length == 0 ? stream : path + '\\' + stream;
            if (path.Length == 0)
            {
                throw new ArgumentException(SR.StringEmpty, "fullName");
            }
        }

        if (path.Length == 0)
        {
            return;
        }

        if (path[0] == '\\')
        {
            throw new ArgumentException(SR.DelimiterLeading, "fullName");
        }

        if (char.IsWhiteSpace(path[0]) || char.IsWhiteSpace(path[^1]))
        {
            throw new ArgumentException(SR.MalformedCompoundFilePath);
        }

        foreach (var part in path.Split('\\'))
        {
            if (part.Length == 0)
            {
                throw new ArgumentException(SR.PathHasEmptyElement, "backSlashPath");
            }
        }
    }

    /// <summary>Validates storage components before concatenating the reference path.</summary>
    /// <param name="storages">The storage components.</param>
    private static void ValidateStorageComponents(List<string> storages)
    {
        if (storages.Count <= 1)
        {
            return;
        }

        foreach (var component in storages)
        {
            if (component.Length == 0)
            {
                throw new ArgumentException(SR.StringEmpty, "Path array element");
            }

            if (component.Contains('\\'))
            {
                throw new ArgumentException(SR.Format(SR.NameCanNotHaveDelimiter, "Path array element", '\\'), "testString");
            }
        }
    }

    /// <summary>Identifies the distinct stream and storage reference contracts.</summary>
    /// <param name="IsStream">Whether the reference identifies a stream.</param>
    /// <param name="NormalizedPath">The invariant-uppercase logical path.</param>
    internal readonly record struct MapReference(bool IsStream, string NormalizedPath);

    /// <summary>Retains the stream mappings and the definitions they reference.</summary>
    internal sealed class ReferenceMap
    {
        /// <summary>The mappings in WPF's case-insensitive reference order.</summary>
        private readonly SortedList<MapReference, string> _entries = new(new ReferenceComparer());

        /// <summary>The transform labels in each data space.</summary>
        private readonly Dictionary<string, List<string>> _definitions = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>The registered transform classes.</summary>
        private readonly Dictionary<string, TransformDefinition> _transforms = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>Checks the map using the same stream-reference comparison as WPF.</summary>
        /// <param name="name">The root stream name.</param>
        internal void ValidateStreamLookup(string name) => _ = _entries.ContainsKey(new(true, name.ToUpperInvariant()));

        /// <summary>Sets a mapping, replacing a previous case-insensitive reference.</summary>
        /// <param name="reference">The parsed reference.</param>
        /// <param name="label">The data-space label.</param>
        internal void Set(MapReference reference, string label) => _entries[reference] = label;

        /// <summary>Stores the transform labels for a data space.</summary>
        /// <param name="label">The data space label.</param>
        /// <param name="stack">The transform labels in application order.</param>
        internal void SetDefinition(string label, List<string> stack) => _definitions[label] = stack;

        /// <summary>Stores the class registered for a transform label.</summary>
        /// <param name="label">The transform label.</param>
        /// <param name="definition">The serialized class information.</param>
        internal void SetTransform(string label, TransformDefinition definition) => _transforms[label] = definition;

        /// <summary>Resolves the stream's complete stack before the caller inspects its transforms.</summary>
        /// <param name="name">The root stream name.</param>
        /// <returns>The transform class information in stack order.</returns>
        internal TransformDefinition?[] GetTransforms(string name)
        {
            if (!_entries.TryGetValue(new(true, name.ToUpperInvariant()), out var label))
            {
                return [];
            }

            // WPF dereferences the definition returned by a lookup even when the label is undefined.
            var stack = _definitions.GetValueOrDefault(label)!;
            var transforms = new TransformDefinition?[stack.Count];
            for (var i = 0; i < stack.Count; i++)
            {
                var transform = _transforms.GetValueOrDefault(stack[i]);
                if (transform is not null)
                {
                    ValidateTransform(transform);
                }

                transforms[i] = transform;
            }

            return transforms;
        }
    }

    /// <summary>Compares references without permitting WPF's distinct reference types to mix.</summary>
    private sealed class ReferenceComparer : IComparer<MapReference>
    {
        /// <inheritdoc />
        public int Compare(MapReference x, MapReference y)
        {
            if (x.IsStream != y.IsStream)
            {
                throw new ArgumentException(SR.CanNotCompareDiffTypes);
            }

            return string.CompareOrdinal(x.NormalizedPath, y.NormalizedPath);
        }
    }

    /// <summary>Identifies one serialized data transform.</summary>
    /// <param name="Type">The serialized transform class type.</param>
    /// <param name="Identifier">The class identifier.</param>
    internal sealed record TransformDefinition(int Type, string Identifier)
    {
        /// <summary>Gets the storage label of this transform instance.</summary>
        internal string Label { get; init; } = string.Empty;

        /// <summary>Gets the offset immediately after the transform class header.</summary>
        internal long InstanceDataOffset { get; init; }
    }
}
