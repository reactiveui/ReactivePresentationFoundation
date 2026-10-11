// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the naming and classification tables of every face in a font file without loading the whole file.</summary>
internal static class SystemFontFaceReader
{
    /// <summary>The 'ttcf' signature of a font collection.</summary>
    private const uint CollectionSignature = 0x74746366;

    /// <summary>The signature of a TrueType-flavored font.</summary>
    private const uint TrueTypeSignature = 0x00010000;

    /// <summary>The signature of a CFF-flavored font.</summary>
    private const uint CffSignature = 0x4F54544F;

    /// <summary>The 'name' table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The 'OS/2' table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The 'head' table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The number of bits of the face index that hold the index of a face within a file; the bits above select a named instance.</summary>
    private const int InstanceShift = 16;

    /// <summary>The size of the SFNT header and the collection header prefix.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of one table directory entry.</summary>
    private const int DirectoryEntrySize = 16;

    /// <summary>The size of a collection face offset.</summary>
    private const int OffsetSize = 4;

    /// <summary>The offset of the table count in the SFNT header.</summary>
    private const int TableCountOffset = 4;

    /// <summary>The offset of the face count in the collection header.</summary>
    private const int FaceCountOffset = 8;

    /// <summary>The offset of the table offset in a directory entry.</summary>
    private const int EntryOffsetPosition = 8;

    /// <summary>The offset of the table length in a directory entry.</summary>
    private const int EntryLengthPosition = 12;

    /// <summary>The largest number of tables a face may declare.</summary>
    private const int MaximumTables = 512;

    /// <summary>The largest number of faces read from one collection.</summary>
    private const int MaximumCollectionFaces = 1024;

    /// <summary>The largest 'name' table that is read.</summary>
    private const int MaximumNameTableBytes = 4 * 1024 * 1024;

    /// <summary>The number of bytes of the 'OS/2' table that classification needs.</summary>
    private const int Os2PrefixBytes = 96;

    /// <summary>The number of bytes of the 'head' table that classification needs.</summary>
    private const int HeadPrefixBytes = 54;

    /// <summary>The largest number of tables in the image of a font.</summary>
    private const int TablesWithFvar = 5;

    /// <summary>The largest variation table that is read.</summary>
    private const int MaximumVariationTableBytes = 64 * 1024;

    /// <summary>The alignment of table data in the image given to the shared parsers.</summary>
    private const int TableAlignment = 4;

    /// <summary>The byte size of the largest table directory that is read.</summary>
    private const int TableDirectoryBytesLimit = MaximumTables * DirectoryEntrySize;

    /// <summary>The name identifier of the legacy family name.</summary>
    private const ushort LegacyFamilyId = 1;

    /// <summary>The name identifier of the legacy face name.</summary>
    private const ushort LegacyFaceId = 2;

    /// <summary>The name identifier of the typographic family name.</summary>
    private const ushort TypographicFamilyId = 16;

    /// <summary>The name identifier of the typographic face name.</summary>
    private const ushort TypographicFaceId = 17;

    /// <summary>The name identifier of the weight-width-slope family name.</summary>
    private const ushort WwsFamilyId = 21;

    /// <summary>The name identifier of the weight-width-slope face name.</summary>
    private const ushort WwsFaceId = 22;

    /// <summary>Reads every face of a font file and adds it to a list.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faces">The list that receives the faces.</param>
    internal static void ReadFile(string path, List<SystemFontFace> faces)
    {
        try
        {
            using var file = File.OpenHandle(path);
            ReadSource(new(file), path, faces);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unreadable file contributes no faces.
        }
    }

    /// <summary>Reads every face of a font that is not a file and adds it to a list.</summary>
    /// <param name="bytes">The bytes of the font.</param>
    /// <param name="location">The absolute location the faces are opened from.</param>
    /// <param name="faces">The list that receives the faces.</param>
    internal static void ReadBytes(byte[] bytes, string location, List<SystemFontFace> faces) => ReadSource(new(bytes), location, faces);

    /// <summary>Counts the faces of a font that is not a file from its header.</summary>
    /// <param name="bytes">The bytes of the font.</param>
    /// <returns>The face count: the number of faces of a collection, one for a single font, and zero for an unrecognized font.</returns>
    internal static int GetFaceCount(byte[] bytes)
    {
        var handle = new FontReadSource(bytes);
        Span<byte> header = stackalloc byte[HeaderSize];
        if (!TryRead(handle, 0, header))
        {
            return 0;
        }

        var signature = BinaryPrimitives.ReadUInt32BigEndian(header);
        if (signature == CollectionSignature)
        {
            return (int)Math.Min(BinaryPrimitives.ReadUInt32BigEndian(header[FaceCountOffset..]), MaximumCollectionFaces);
        }

        if (signature is not (TrueTypeSignature or CffSignature))
        {
            return 0;
        }

        var faces = new List<SystemFontFace>();
        ReadSource(handle, string.Empty, faces);
        return Math.Max(faces.Count, 1);
    }

    /// <summary>Counts the faces of a font file from its header.</summary>
    /// <param name="path">The font file.</param>
    /// <returns>The face count: the number of faces of a collection, one for a single font, and zero for an unreadable or unrecognized file.</returns>
    internal static int GetFaceCount(string path)
    {
        try
        {
            using var file = File.OpenHandle(path);
            var handle = new FontReadSource(file);
            Span<byte> header = stackalloc byte[HeaderSize];
            if (!TryRead(handle, 0, header))
            {
                return 0;
            }

            var signature = BinaryPrimitives.ReadUInt32BigEndian(header);
            if (signature == CollectionSignature)
            {
                return (int)Math.Min(BinaryPrimitives.ReadUInt32BigEndian(header[FaceCountOffset..]), MaximumCollectionFaces);
            }

            return signature is TrueTypeSignature or CffSignature ? GetSingleFontFaceCount(path) : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>Reads every face of an open font and adds it to a list.</summary>
    /// <param name="handle">The open font.</param>
    /// <param name="path">The path or absolute location the faces are opened from.</param>
    /// <param name="faces">The list that receives the faces.</param>
    private static void ReadSource(FontReadSource handle, string path, List<SystemFontFace> faces)
    {
        var length = handle.Length;
        Span<byte> header = stackalloc byte[HeaderSize];
        if (!TryRead(handle, 0, header))
        {
            return;
        }

        var signature = BinaryPrimitives.ReadUInt32BigEndian(header);
        if (signature == CollectionSignature)
        {
            ReadCollection(handle, length, path, header, faces);
            return;
        }

        if (signature is TrueTypeSignature or CffSignature)
        {
            TryReadFace(handle, length, 0, 0, path, faces);
        }
    }

    /// <summary>Counts the faces of a font file that is not a collection: one, or the number of named instances of a variable font.</summary>
    /// <param name="path">The font file.</param>
    /// <returns>The number of faces, at least one.</returns>
    private static int GetSingleFontFaceCount(string path)
    {
        var faces = new List<SystemFontFace>();
        ReadFile(path, faces);
        return Math.Max(faces.Count, 1);
    }

    /// <summary>Reads the bytes at an offset into a span.</summary>
    /// <param name="handle">The open font.</param>
    /// <param name="offset">The file offset.</param>
    /// <param name="destination">The span to fill.</param>
    /// <returns>Whether the span was filled completely.</returns>
    private static bool TryRead(FontReadSource handle, long offset, Span<byte> destination) => handle.TryRead(offset, destination);

    /// <summary>Reads the faces of a font collection.</summary>
    /// <param name="handle">The open font.</param>
    /// <param name="length">The file length.</param>
    /// <param name="path">The font file.</param>
    /// <param name="header">The collection header prefix.</param>
    /// <param name="faces">The list that receives the faces.</param>
    private static void ReadCollection(FontReadSource handle, long length, string path, ReadOnlySpan<byte> header, List<SystemFontFace> faces)
    {
        var count = (int)Math.Min(BinaryPrimitives.ReadUInt32BigEndian(header[FaceCountOffset..]), MaximumCollectionFaces);
        var offsets = new byte[count * OffsetSize];
        if (!TryRead(handle, HeaderSize, offsets))
        {
            return;
        }

        for (var index = 0; index < count; index++)
        {
            var offset = BinaryPrimitives.ReadUInt32BigEndian(offsets.AsSpan(index * OffsetSize));
            TryReadFace(handle, length, offset, (uint)index, path, faces);
        }
    }

    /// <summary>Reads one face whose table directory starts at an offset.</summary>
    /// <param name="handle">The open font.</param>
    /// <param name="length">The file length.</param>
    /// <param name="offset">The offset of the table directory.</param>
    /// <param name="faceIndex">The index of the face within the file.</param>
    /// <param name="path">The font file.</param>
    /// <param name="faces">The list that receives the face.</param>
    private static void TryReadFace(FontReadSource handle, long length, long offset, uint faceIndex, string path, List<SystemFontFace> faces)
    {
        if (offset + HeaderSize > length)
        {
            return;
        }

        Span<byte> header = stackalloc byte[HeaderSize];
        if (!TryRead(handle, offset, header))
        {
            return;
        }

        var signature = BinaryPrimitives.ReadUInt32BigEndian(header);
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(header[TableCountOffset..]);
        if (signature is not (TrueTypeSignature or CffSignature) || tableCount is 0 or > MaximumTables)
        {
            return;
        }

        var directory = ArrayPool<byte>.Shared.Rent(TableDirectoryBytesLimit);
        try
        {
            var entries = directory.AsSpan(0, tableCount * DirectoryEntrySize);
            if (TryRead(handle, offset + HeaderSize, entries) && TryBuildImage(handle, length, entries, out var image))
            {
                AddFace(image, faceIndex, path, faces);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(directory);
        }
    }

    /// <summary>Builds a small font image holding only the tables that naming and classification read.</summary>
    /// <param name="handle">The open font.</param>
    /// <param name="length">The file length.</param>
    /// <param name="entries">The table directory entries of the face.</param>
    /// <param name="image">The image, when the required tables exist.</param>
    /// <returns>Whether the image could be built.</returns>
    private static bool TryBuildImage(FontReadSource handle, long length, ReadOnlySpan<byte> entries, out byte[] image)
    {
        image = [];
        var name = FindTable(entries, length, NameTag, MaximumNameTableBytes);
        var head = FindTable(entries, length, HeadTag, HeadPrefixBytes);
        var os2 = FindTable(entries, length, Os2Tag, Os2PrefixBytes);
        if (name.Length == 0 || head.Length < HeadPrefixBytes)
        {
            return false;
        }

        var fvar = FindTable(entries, length, OpenTypeFontVariations.FvarTag, MaximumVariationTableBytes);
        var stat = fvar.Length != 0 ? FindTable(entries, length, OpenTypeStatNames.StatTag, MaximumVariationTableBytes) : default;
        var tables = new List<(uint Tag, (long Offset, int Length) Range)>(TablesWithFvar) { (HeadTag, head), (NameTag, name) };
        if (os2.Length != 0)
        {
            tables.Add((Os2Tag, os2));
        }

        if (fvar.Length != 0)
        {
            tables.Add((OpenTypeFontVariations.FvarTag, fvar));

            if (stat.Length != 0)
            {
                tables.Add((OpenTypeStatNames.StatTag, stat));
            }
        }

        var count = tables.Count;
        var size = HeaderSize + (count * DirectoryEntrySize);
        for (var i = 0; i < count; i++)
        {
            size += Align(tables[i].Range.Length);
        }

        image = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(image, TrueTypeSignature);
        BinaryPrimitives.WriteUInt16BigEndian(image.AsSpan(TableCountOffset), (ushort)count);
        var position = HeaderSize + (count * DirectoryEntrySize);
        for (var i = 0; i < count; i++)
        {
            var entry = HeaderSize + (i * DirectoryEntrySize);
            var (tag, range) = tables[i];
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry), tag);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + EntryOffsetPosition), (uint)position);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + EntryLengthPosition), (uint)range.Length);
            if (!TryRead(handle, range.Offset, image.AsSpan(position, range.Length)))
            {
                return false;
            }

            position += Align(range.Length);
        }

        return true;
    }

    /// <summary>Finds the file range of a table, truncated to a maximum length.</summary>
    /// <param name="entries">The table directory entries.</param>
    /// <param name="fileLength">The file length.</param>
    /// <param name="tag">The table tag.</param>
    /// <param name="maximumLength">The most bytes to read from the table.</param>
    /// <returns>The offset and length of the readable prefix, or a zero length when the table is missing or invalid.</returns>
    private static (long Offset, int Length) FindTable(ReadOnlySpan<byte> entries, long fileLength, uint tag, int maximumLength)
    {
        for (var entry = 0; entry < entries.Length; entry += DirectoryEntrySize)
        {
            if (BinaryPrimitives.ReadUInt32BigEndian(entries[entry..]) != tag)
            {
                continue;
            }

            var offset = BinaryPrimitives.ReadUInt32BigEndian(entries[(entry + EntryOffsetPosition)..]);
            var tableLength = BinaryPrimitives.ReadUInt32BigEndian(entries[(entry + EntryLengthPosition)..]);
            return offset > fileLength || tableLength > fileLength - offset || (tag == NameTag && tableLength > maximumLength)
                ? default
                : (offset, (int)Math.Min(tableLength, maximumLength));
        }

        return default;
    }

    /// <summary>Rounds a table length up to the table alignment.</summary>
    /// <param name="length">The table length.</param>
    /// <returns>The aligned length.</returns>
    private static int Align(int length) => (length + (TableAlignment - 1)) & ~(TableAlignment - 1);

    /// <summary>Parses a built image and adds the face when it has usable names.</summary>
    /// <param name="image">The small font image.</param>
    /// <param name="faceIndex">The index of the face within the file.</param>
    /// <param name="path">The font file.</param>
    /// <param name="faces">The list that receives the face.</param>
    private static void AddFace(byte[] image, uint faceIndex, string path, List<SystemFontFace> faces)
    {
        OpenTypeFontFaceTraits traits;
        try
        {
            traits = OpenTypeFontFaceTraits.Parse(image);
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or ArgumentOutOfRangeException)
        {
            return;
        }

        var (familyNames, faceNames) = SelectNames(image);
        if (familyNames.Length == 0)
        {
            return;
        }

        var variations = OpenTypeFontVariations.TryReadImage(image);
        if (variations is null || variations.Instances.Length == 0)
        {
            faces.Add(new(path, faceIndex, traits, familyNames, faceNames));
            return;
        }

        AddInstances(image, variations, new(path, faceIndex, traits, familyNames, faceNames), faces);
    }

    /// <summary>Adds the named instances of a variable font as faces; the face of the default instance stays when no named instance has the default coordinates.</summary>
    /// <param name="image">The small font image.</param>
    /// <param name="variations">The axes and named instances of the font.</param>
    /// <param name="defaultFace">The face of the default instance.</param>
    /// <param name="faces">The list that receives the faces.</param>
    private static void AddInstances(byte[] image, OpenTypeFontVariations variations, SystemFontFace defaultFace, List<SystemFontFace> faces)
    {
        var hasDefault = false;
        for (var index = 0; index < variations.Instances.Length; index++)
        {
            var instance = variations.Instances[index];
            var isDefault = variations.IsDefault(instance.Coordinates);
            hasDefault |= isDefault;
            var names = instance.SubfamilyNameId == OpenTypeFontVariations.NoName ? ComposeStatNames(image, variations, instance.Coordinates) : ReadNames(image, instance.SubfamilyNameId);
            var traits = variations.GetTraits(instance.Coordinates, defaultFace.Traits);
            var faceIndex = isDefault ? defaultFace.FaceIndex : defaultFace.FaceIndex | ((uint)(index + 1) << InstanceShift);
            faces.Add(new(defaultFace.Path, faceIndex, traits, defaultFace.FamilyNames, names.Length == 0 ? defaultFace.FaceNames : names));
        }

        if (hasDefault)
        {
            return;
        }

        faces.Add(defaultFace);
    }

    /// <summary>Composes the face names of an instance that has no subfamily name from the <c>STAT</c> table.</summary>
    /// <param name="image">The reduced font image.</param>
    /// <param name="variations">The axes and instances.</param>
    /// <param name="coordinates">The user coordinates of the instance.</param>
    /// <returns>The localized names; empty when the font names nothing for the location.</returns>
    private static (string LocaleName, string Text)[] ComposeStatNames(byte[] image, OpenTypeFontVariations variations, double[] coordinates)
    {
        try
        {
            var tables = OpenTypeFontMetrics.ReadDirectory(image);
            if (!tables.TryGetValue(OpenTypeStatNames.StatTag, out var range))
            {
                return [];
            }

            var ids = OpenTypeStatNames.ComposeNameIds(image.AsSpan(range.Offset, range.Length), variations, coordinates);
            return JoinNames(image, ids);
        }
        catch (InvalidDataException)
        {
            return [];
        }
    }

    /// <summary>Joins the names of several name identifiers with spaces, for each locale of the first.</summary>
    /// <param name="image">The reduced font image.</param>
    /// <param name="ids">The name identifiers in order.</param>
    /// <returns>The localized names; empty when there is no identifier or one of them has no name.</returns>
    private static (string LocaleName, string Text)[] JoinNames(byte[] image, ushort[] ids)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        var parts = new (string LocaleName, string Text)[ids.Length][];
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = ReadNames(image, ids[i]);
            if (parts[i].Length == 0)
            {
                return [];
            }
        }

        var first = parts[0];
        var result = new (string LocaleName, string Text)[first.Length];
        for (var locale = 0; locale < result.Length; locale++)
        {
            var text = new System.Text.StringBuilder(first[locale].Text);
            for (var part = 1; part < parts.Length; part++)
            {
                _ = text.Append(' ').Append(PickText(parts[part], first[locale].LocaleName));
            }

            result[locale] = (first[locale].LocaleName, text.ToString());
        }

        return result;
    }

    /// <summary>Picks the text of a locale, otherwise the English text, otherwise the first.</summary>
    /// <param name="names">The localized names, which are not empty.</param>
    /// <param name="localeName">The locale name.</param>
    /// <returns>The text.</returns>
    private static string PickText((string LocaleName, string Text)[] names, string localeName)
    {
        var english = names[0].Text;
        var foundEnglish = false;
        foreach (var (locale, text) in names)
        {
            if (string.Equals(locale, localeName, StringComparison.Ordinal))
            {
                return text;
            }

            if (!foundEnglish && string.Equals(locale, "en-us", StringComparison.Ordinal))
            {
                english = text;
                foundEnglish = true;
            }
        }

        return english;
    }

    /// <summary>Selects the family and face names with the precedence DirectWrite uses.</summary>
    /// <param name="image">The small font image.</param>
    /// <returns>The localized family names and face names.</returns>
    private static ((string LocaleName, string Text)[] FamilyNames, (string LocaleName, string Text)[] FaceNames) SelectNames(byte[] image)
    {
        var family = ReadNames(image, WwsFamilyId);
        if (family.Length != 0)
        {
            return (family, FirstNonEmpty(image, WwsFaceId, TypographicFaceId, LegacyFaceId));
        }

        family = ReadNames(image, TypographicFamilyId);
        return family.Length != 0
            ? (family, FirstNonEmpty(image, TypographicFaceId, LegacyFaceId, LegacyFaceId))
            : (ReadNames(image, LegacyFamilyId), ReadNames(image, LegacyFaceId));
    }

    /// <summary>Reads the first non-empty name list among three name identifiers.</summary>
    /// <param name="image">The small font image.</param>
    /// <param name="first">The preferred identifier.</param>
    /// <param name="second">The identifier tried next.</param>
    /// <param name="third">The identifier tried last.</param>
    /// <returns>The names, or an empty list.</returns>
    private static (string LocaleName, string Text)[] FirstNonEmpty(byte[] image, ushort first, ushort second, ushort third)
    {
        var names = ReadNames(image, first);
        if (names.Length == 0)
        {
            names = ReadNames(image, second);
        }

        return names.Length == 0 ? ReadNames(image, third) : names;
    }

    /// <summary>Reads the localized names of one name identifier, treating unreadable names as absent.</summary>
    /// <param name="image">The small font image.</param>
    /// <param name="nameId">The name identifier.</param>
    /// <returns>The localized names in locale order.</returns>
    private static (string LocaleName, string Text)[] ReadNames(byte[] image, ushort nameId)
    {
        try
        {
            return OpenTypeFontVersionStrings.Parse(image, nameId);
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or ArgumentOutOfRangeException)
        {
            return [];
        }
    }
}
