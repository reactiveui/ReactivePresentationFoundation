// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace System.IO.Packaging;

/// <summary>Reads and conservatively updates an OLE property-set stream.</summary>
/// <remarks>Verified same-size typed values are replaced in their original slots; other updates append a replacement section.
/// Original bytes outside the changed typed value, opaque property values,
/// other sections and stream header fields are retained. Unsupported oversized streams fail before any storage mutation.</remarks>
internal sealed class OlePackagePropertySet
{
    /// <summary>The Unicode property-set code page.</summary>
    private const ushort UnicodeCodePage = 1200;

    /// <summary>The OLE binary layout StreamHeaderSize value.</summary>
    private const int StreamHeaderSize = 28;

    /// <summary>The OLE binary layout SectionDescriptorSize value.</summary>
    private const int SectionDescriptorSize = 20;

    /// <summary>The OLE binary layout WindowsSystemIdentifier value.</summary>
    private const uint WindowsSystemIdentifier = 0x00020006;

    /// <summary>The OLE binary layout GuidSize value.</summary>
    private const int GuidSize = 16;

    /// <summary>The OLE binary layout AlignmentMask value.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The OLE binary layout SectionCountOffset value.</summary>
    private const int SectionCountOffset = 24;

    /// <summary>The OLE binary layout SectionHeaderSize value.</summary>
    private const int SectionHeaderSize = 8;

    /// <summary>The OLE binary layout LittleEndianMarker value.</summary>
    private const ushort LittleEndianMarker = 0xfffe;

    /// <summary>The OLE binary layout IntegerSize value.</summary>
    private const int IntegerSize = 4;

    /// <summary>The OLE binary layout InitialHeaderLength value.</summary>
    private const int InitialHeaderLength = 48;

    /// <summary>The signed short OLE variant type.</summary>
    private const byte ShortVariant = 2;

    /// <summary>The OLE ANSI string variant type.</summary>
    private const uint StringVariant = 30;

    /// <summary>The bounded stream image size supported by this metadata implementation.</summary>
    private const int MaximumImageLength = 16 * 1024 * 1024;

    /// <summary>The original complete stream image.</summary>
    private readonly byte[] _image;

    /// <summary>The descriptor of the section being exposed.</summary>
    private readonly int _descriptor;

    /// <summary>The property payloads, including opaque unknown properties and padding.</summary>
    private readonly SortedDictionary<uint, byte[]> _properties;

    /// <summary>Whether this is the document summary information stream.</summary>
    private readonly bool _document;

    /// <summary>Initializes a new instance of the <see cref="OlePackagePropertySet"/> class.</summary>
    /// <param name="image">The validated stream image.</param>
    /// <param name="descriptor">The selected section descriptor.</param>
    /// <param name="properties">The serialized property values.</param>
    /// <param name="document">Whether to use document summary information.</param>
    private OlePackagePropertySet(byte[] image, int descriptor, SortedDictionary<uint, byte[]> properties, bool document)
    {
        _image = image;
        _descriptor = descriptor;
        _properties = properties;
        _document = document;
    }

    /// <summary>Gets whether LPSTR payloads contain UTF-16LE code units.</summary>
    internal bool HasUnicodeCodePage => Get(1) is { Length: >= sizeof(uint) + sizeof(ushort) } value &&
        BinaryPrimitives.ReadUInt32LittleEndian(value) == ShortVariant &&
        BinaryPrimitives.ReadUInt16LittleEndian(value.AsSpan(IntegerSize)) == UnicodeCodePage;

    /// <summary>Gets the standard format identifier.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <returns>The OLE format identifier.</returns>
    internal static Guid GetFormat(bool document) => document
        ? new("d5cdd502-2e9c-101b-9397-08002b2cf9ae")
        : new("f29f85e0-4ff9-1068-ab91-08002b27b3d9");

    /// <summary>Creates an empty ANSI property set.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <returns>The initialized property set.</returns>
    internal static OlePackagePropertySet Create(bool document)
    {
        var image = new byte[InitialHeaderLength];
        BinaryPrimitives.WriteUInt16LittleEndian(image, LittleEndianMarker);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(IntegerSize), WindowsSystemIdentifier);
        _ = GetFormat(document).TryWriteBytes(image.AsSpan(SectionHeaderSize));
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(SectionCountOffset), 1);
        _ = GetFormat(document).TryWriteBytes(image.AsSpan(StreamHeaderSize));
        return new(image, StreamHeaderSize, new() { [1] = [ShortVariant, 0, 0, 0, 0xe4, IntegerSize, 0, 0] }, document);
    }

    /// <summary>Loads a bounded, validated property stream without modifying storage.</summary>
    /// <param name="container">The envelope storage.</param>
    /// <param name="document">Whether to use document summary information.</param>
    /// <returns>The property set, or null when no stream exists.</returns>
    internal static OlePackagePropertySet? Load(CompoundFileContainer container, bool document)
    {
        if (!container.RootNode.Children!.TryGetValue(GetName(document), out var node))
        {
            return null;
        }

        var content = node.Content ?? throw Invalid();
        if (content.Length > MaximumImageLength)
        {
            throw new NotSupportedException("OLE package property streams larger than 16 MiB are not supported.");
        }

        if (content.Length < StreamHeaderSize)
        {
            throw Invalid();
        }

        Span<byte> header = stackalloc byte[StreamHeaderSize];
        ReadExactly(content, 0, header);
        var count = BinaryPrimitives.ReadUInt32LittleEndian(header[SectionCountOffset..]);
        if (BinaryPrimitives.ReadUInt16LittleEndian(header) != LittleEndianMarker || count == 0 || count > (content.Length - StreamHeaderSize) / SectionDescriptorSize)
        {
            throw Invalid();
        }

        // The stream length and descriptor table bounds have been checked before allocating its bounded image.
        var image = new byte[(int)content.Length];
        ReadExactly(content, 0, image);
        return Parse(image, document, count);
    }

    /// <summary>Gets an opaque serialized property value.</summary>
    /// <param name="id">The property identifier.</param>
    /// <returns>The payload or null.</returns>
    internal byte[]? Get(uint id) => _properties.GetValueOrDefault(id);

    /// <summary>Writes a replacement section while preserving all original bytes.</summary>
    /// <param name="container">The envelope storage.</param>
    /// <param name="id">The property identifier.</param>
    /// <param name="value">The payload, or null to delete.</param>
    internal void Set(CompoundFileContainer container, uint id, byte[]? value)
    {
        if (_descriptor < 0 && value is not null)
        {
            throw new NotSupportedException("Adding the missing standard section to an existing OLE stream is not supported.");
        }

        if (IsUnchanged(id, value))
        {
            return;
        }

        var properties = PrepareReplacement(id, value);
        if (TryReplaceSameSize(container, id, value))
        {
            return;
        }

        long size = SectionHeaderSize + (properties.Count * SectionHeaderSize);
        foreach (var property in properties.Values)
        {
            size += (property.Length + AlignmentMask) & ~AlignmentMask;
        }

        var section = new byte[(int)size];
        BinaryPrimitives.WriteUInt32LittleEndian(section, (uint)size);
        BinaryPrimitives.WriteUInt32LittleEndian(section.AsSpan(IntegerSize), (uint)properties.Count);
        var table = SectionHeaderSize;
        var data = SectionHeaderSize + (properties.Count * SectionHeaderSize);
        foreach (var property in properties)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(section.AsSpan(table), property.Key);
            BinaryPrimitives.WriteUInt32LittleEndian(section.AsSpan(table + IntegerSize), (uint)data);
            property.Value.CopyTo(section, data);
            table += SectionHeaderSize;
            data += (property.Value.Length + AlignmentMask) & ~AlignmentMask;
        }

        var image = BuildImage(section);
        var children = container.RootNode.Children!;
        var name = GetName(_document);
        if (!children.TryGetValue(name, out var node))
        {
            node = CompoundFileNode.CreateStream(name, new());
            children.Add(name, node);
            container.MarkStructureChanged();
        }

        node.Content!.Write(0, image);
        node.Content.SetLength(image.Length);
    }

    /// <summary>Locates the standard section in a validated bounded stream image.</summary>
    /// <param name="image">The bounded stream bytes.</param>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="count">The bounded section count.</param>
    /// <returns>The selected property set.</returns>
    private static OlePackagePropertySet Parse(byte[] image, bool document, uint count)
    {
        var sections = new List<(uint Start, uint End)>();
        var descriptor = -1;
        var properties = new SortedDictionary<uint, byte[]>();
        for (var index = 0; index < count; index++)
        {
            var entry = checked(StreamHeaderSize + (index * SectionDescriptorSize));
            var offset = ReadUInt32(image, entry + GuidSize);
            if (offset < StreamHeaderSize + (count * SectionDescriptorSize) || offset > image.Length - SectionHeaderSize)
            {
                throw Invalid();
            }

            var size = ReadUInt32(image, (int)offset);
            if (size < SectionHeaderSize || size > image.Length - offset)
            {
                throw Invalid();
            }

            sections.Add((offset, offset + size));
            var propertyCount = ReadUInt32(image, (int)offset + IntegerSize);
            if (propertyCount > (size - SectionHeaderSize) / SectionHeaderSize)
            {
                throw Invalid();
            }

            if (new Guid(image.AsSpan(entry, GuidSize)) == GetFormat(document))
            {
                if (descriptor >= 0)
                {
                    throw Invalid();
                }

                descriptor = entry;
                properties = ReadProperties(image.AsSpan((int)offset, (int)size), propertyCount);
            }
        }

        ValidateOverlap(sections);

        return new(image, descriptor, properties, document);
    }

    /// <summary>Rejects overlapping section ranges in bounded sorting time.</summary>
    /// <param name="sections">The validated section ranges.</param>
    private static void ValidateOverlap(List<(uint Start, uint End)> sections)
    {
        sections.Sort(static (left, right) => left.Start.CompareTo(right.Start));
        for (var index = 1; index < sections.Count; index++)
        {
            if (sections[index].Start < sections[index - 1].End)
            {
                throw Invalid();
            }
        }
    }

    /// <summary>Reads payloads only after checking every property offset.</summary>
    /// <param name="section">The complete section.</param>
    /// <param name="count">The bounded property count.</param>
    /// <returns>The preserved opaque property payloads.</returns>
    private static SortedDictionary<uint, byte[]> ReadProperties(ReadOnlySpan<byte> section, uint count)
    {
        var offsets = new SortedDictionary<uint, uint>();
        var ids = new HashSet<uint>();
        for (var index = 0; index < count; index++)
        {
            var entry = checked(SectionHeaderSize + (index * SectionHeaderSize));
            var id = ReadUInt32(section, entry);
            var offset = ReadUInt32(section, entry + IntegerSize);
            if (offset < SectionHeaderSize + (count * SectionHeaderSize) || offset > section.Length - IntegerSize || !ids.Add(id) || !offsets.TryAdd(offset, id))
            {
                throw Invalid();
            }
        }

        var properties = new SortedDictionary<uint, byte[]>();
        uint? previousOffset = null;
        uint previousId = 0;
        foreach (var property in offsets)
        {
            if (previousOffset is uint start)
            {
                properties.Add(previousId, section[(int)start..(int)property.Key].ToArray());
            }

            previousOffset = property.Key;
            previousId = property.Value;
        }

        if (previousOffset is uint last)
        {
            properties.Add(previousId, section[(int)last..].ToArray());
        }

        return properties;
    }

    /// <summary>Measures a supported typed value without treating its opaque suffix as writable capacity.</summary>
    /// <param name="value">The bounded property slot.</param>
    /// <param name="unicodeCodePage">Whether LPSTR values use UTF-16LE storage.</param>
    /// <param name="length">The logical serialized value length.</param>
    /// <returns>Whether the logical value is validated.</returns>
    private static bool TryGetTypedLength(ReadOnlySpan<byte> value, bool unicodeCodePage, out int length)
    {
        const uint fileTimeVariant = 64;
        const int fileTimeSize = 12;
        length = 0;
        if (value.Length < IntegerSize)
        {
            return false;
        }

        var variant = ReadUInt32(value, 0);
        if (variant == fileTimeVariant && value.Length >= fileTimeSize)
        {
            length = fileTimeSize;
            return true;
        }

        if (variant != StringVariant || value.Length < SectionHeaderSize)
        {
            return false;
        }

        var count = ReadUInt32(value, IntegerSize);
        if (count == 0 || count > value.Length - SectionHeaderSize || value[SectionHeaderSize + (int)count - 1] != 0)
        {
            return false;
        }

        if (!HasValidStringTerminator(value, count, unicodeCodePage))
        {
            return false;
        }

        length = SectionHeaderSize + (int)count;
        return true;
    }

    /// <summary>Checks the UTF-16 terminator after the byte count has been bounded to its slot.</summary>
    /// <param name="value">The bounded property slot.</param>
    /// <param name="count">The bounded nonzero payload byte count.</param>
    /// <param name="unicodeCodePage">Whether LPSTR values use UTF-16LE storage.</param>
    /// <returns>Whether the code-page-specific terminator is valid.</returns>
    private static bool HasValidStringTerminator(ReadOnlySpan<byte> value, uint count, bool unicodeCodePage) =>
        !unicodeCodePage || (count >= sizeof(char) && (count & 1) == 0 &&
        BinaryPrimitives.ReadUInt16LittleEndian(value[(SectionHeaderSize + (int)count - sizeof(char))..]) == 0);

    /// <summary>Gets the reserved stream name.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <returns>The compound stream name.</returns>
    private static string GetName(bool document) => document ? "\u0005DocumentSummaryInformation" : "\u0005SummaryInformation";

    /// <summary>Reads one checked little-endian integer.</summary>
    /// <param name="image">The bounded image.</param>
    /// <param name="offset">The validated offset.</param>
    /// <returns>The unsigned value.</returns>
    private static uint ReadUInt32(ReadOnlySpan<byte> image, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(image[offset..]);

    /// <summary>Reads all bytes even when the underlying caller stream returns short reads.</summary>
    /// <param name="content">The property stream.</param>
    /// <param name="position">The starting offset.</param>
    /// <param name="destination">The destination.</param>
    private static void ReadExactly(CompoundFileStreamContent content, long position, Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            var read = content.Read(position, destination);
            if (read == 0)
            {
                throw Invalid();
            }

            position += read;
            destination = destination[read..];
        }
    }

    /// <summary>Creates the corrupt property-stream failure.</summary>
    /// <returns>The format exception.</returns>
    private static System.Runtime.InteropServices.COMException Invalid() => EncryptedPackageEnvelope.CreateStorageFailure(unchecked((int)0x800300FB));

    /// <summary>Returns the exact non-Unicode code pages verified against the native oracle.</summary>
    /// <returns>The verified code-page identifiers.</returns>
    private static ReadOnlySpan<ushort> GetVerifiedStringWriteCodePages()
    {
        const ushort OemUnitedStatesCodePage = 437;
        const ushort OemMultilingualCodePage = 850;
        const ushort JapaneseCodePage = 932;
        const ushort SimplifiedChineseCodePage = 936;
        const ushort KoreanCodePage = 949;
        const ushort TraditionalChineseCodePage = 950;
        const ushort CentralEuropeanCodePage = 1250;
        const ushort CyrillicCodePage = 1251;
        const ushort WesternCodePage = 1252;
        const ushort GreekCodePage = 1253;
        const ushort TurkishCodePage = 1254;
        const ushort HebrewCodePage = 1255;
        const ushort ArabicCodePage = 1256;
        const ushort BalticCodePage = 1257;
        const ushort VietnameseCodePage = 1258;
        const ushort UnregisteredCodePage = 9999;
        const ushort Latin1CodePage = 28_591;
        const ushort Utf7CodePage = 65_000;
        const ushort Utf8CodePage = 65_001;

        return
        [
            OemUnitedStatesCodePage, OemMultilingualCodePage, JapaneseCodePage, SimplifiedChineseCodePage, KoreanCodePage, TraditionalChineseCodePage, CentralEuropeanCodePage,
            CyrillicCodePage, WesternCodePage, GreekCodePage, TurkishCodePage, HebrewCodePage,
            ArabicCodePage, BalticCodePage, VietnameseCodePage, UnregisteredCodePage, Latin1CodePage, Utf7CodePage, Utf8CodePage,
        ];
    }

    /// <summary>Replaces only a verified typed payload, retaining any opaque bytes following its logical value.</summary>
    /// <param name="container">The owning storage.</param>
    /// <param name="id">The property identifier.</param>
    /// <param name="value">The replacement payload.</param>
    /// <returns>Whether the replacement was performed without growing the stream.</returns>
    private bool TryReplaceSameSize(CompoundFileContainer container, uint id, byte[]? value)
    {
        if (value is null || !_properties.TryGetValue(id, out var current) ||
            !TryGetTypedLength(current, HasUnicodeCodePage, out var length) || length != value.Length ||
            !TryGetTypedLength(value, HasUnicodeCodePage, out var replacementLength) || replacementLength != length ||
            ReadUInt32(current, 0) != ReadUInt32(value, 0))
        {
            return false;
        }

        var start = (int)ReadUInt32(_image, _descriptor + GuidSize);
        var count = ReadUInt32(_image, start + IntegerSize);
        for (var index = 0; index < count; index++)
        {
            var entry = start + SectionHeaderSize + (index * SectionHeaderSize);
            if (ReadUInt32(_image, entry) == id)
            {
                var offset = start + (int)ReadUInt32(_image, entry + IntegerSize);
                var image = (byte[])_image.Clone();
                value.CopyTo(image, offset);
                container.RootNode.Children![GetName(_document)].Content!.Write(0, image);
                return true;
            }
        }

        return false;
    }

    /// <summary>Validates and prepares a mutation without modifying the loaded property set.</summary>
    /// <param name="id">The property identifier.</param>
    /// <param name="value">The replacement payload, or null to delete.</param>
    /// <returns>The replacement property dictionary.</returns>
    private SortedDictionary<uint, byte[]> PrepareReplacement(uint id, byte[]? value)
    {
        ValidateWriteCodePage(value is not null && BinaryPrimitives.ReadUInt32LittleEndian(value) == StringVariant);
        var properties = new SortedDictionary<uint, byte[]>(_properties);
        if (value is null)
        {
            _ = properties.Remove(id);
        }
        else
        {
            properties[id] = value;
        }

        return properties;
    }

    /// <summary>Allows code-page-independent changes and string writes verified against the native oracle.</summary>
    /// <param name="stringWrite">Whether the mutation inserts a serialized string.</param>
    private void ValidateWriteCodePage(bool stringWrite)
    {
        const uint codePagePropertyId = 1;
        const int minimumCodePageSize = sizeof(uint) + sizeof(ushort);
        if (_properties.TryGetValue(codePagePropertyId, out var codePage) && codePage.Length >= minimumCodePageSize &&
            BinaryPrimitives.ReadUInt32LittleEndian(codePage) == ShortVariant &&
            (!stringWrite || HasUnicodeCodePage ||
                GetVerifiedStringWriteCodePages().Contains(BinaryPrimitives.ReadUInt16LittleEndian(codePage.AsSpan(IntegerSize)))))
        {
            return;
        }

        throw new NotSupportedException(
            "Updating OLE property sets with a missing or malformed code page, or writing strings with an unverified code page, is not supported.");
    }

    /// <summary>Determines whether assigning a value would retain the current serialized payload.</summary>
    /// <param name="id">The property identifier.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Whether no write is needed.</returns>
    private bool IsUnchanged(uint id, byte[]? value) => value is null
        ? !_properties.ContainsKey(id)
        : _properties.TryGetValue(id, out var current) && value.AsSpan().SequenceEqual(current.AsSpan(0, Math.Min(value.Length, current.Length)));

    /// <summary>Builds the image with a replacement of the standard section: appended to the image, or compacted when that would exceed the supported size.</summary>
    /// <param name="section">The replacement section.</param>
    /// <returns>The image.</returns>
    /// <exception cref="NotSupportedException">The sections the stream keeps alone exceed the supported size.</exception>
    private byte[] BuildImage(byte[] section)
    {
        var start = (_image.Length + AlignmentMask) & ~AlignmentMask;
        if (start + (long)section.Length <= MaximumImageLength)
        {
            var image = new byte[start + section.Length];
            _image.CopyTo(image, 0);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(_descriptor + GuidSize), (uint)start);
            section.CopyTo(image, start);
            return image;
        }

        return Compact(section);
    }

    /// <summary>Lays the sections the descriptors refer to out one after the other, as the system rewrites a property stream, with the standard section replaced.</summary>
    /// <param name="section">The replacement section.</param>
    /// <returns>The compact image.</returns>
    /// <exception cref="NotSupportedException">The sections alone exceed the supported size.</exception>
    private byte[] Compact(byte[] section)
    {
        var count = (int)ReadUInt32(_image, SectionCountOffset);
        var tableEnd = StreamHeaderSize + (count * SectionDescriptorSize);
        long total = tableEnd;
        for (var index = 0; index < count; index++)
        {
            total += (SectionLength(index, section) + AlignmentMask) & ~AlignmentMask;
        }

        if (total > MaximumImageLength)
        {
            throw new NotSupportedException("Updating this OLE property stream would exceed the supported 16 MiB image size.");
        }

        var image = new byte[(int)total];
        _image.AsSpan(0, tableEnd).CopyTo(image);
        var position = tableEnd;
        for (var index = 0; index < count; index++)
        {
            var entry = StreamHeaderSize + (index * SectionDescriptorSize);
            var source = entry == _descriptor ? section : _image.AsSpan((int)ReadUInt32(_image, entry + GuidSize), SectionLength(index, section));
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(entry + GuidSize), (uint)position);
            source.CopyTo(image.AsSpan(position));
            position += (source.Length + AlignmentMask) & ~AlignmentMask;
        }

        return image;
    }

    /// <summary>Gets the length of the section of a descriptor in the stream image, or of the replacement for the standard section.</summary>
    /// <param name="index">The index of the descriptor.</param>
    /// <param name="replacement">The replacement section.</param>
    /// <returns>The length of the section in bytes.</returns>
    private int SectionLength(int index, byte[] replacement)
    {
        var entry = StreamHeaderSize + (index * SectionDescriptorSize);
        return entry == _descriptor ? replacement.Length : (int)ReadUInt32(_image, (int)ReadUInt32(_image, entry + GuidSize));
    }
}
