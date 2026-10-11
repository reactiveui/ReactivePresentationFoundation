// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Builds small SFNT fonts and collections from table bytes.</summary>
internal static class SyntheticSfnt
{
    /// <summary>The SFNT version of TrueType outlines.</summary>
    internal const uint TrueTypeVersion = 0x00010000;

    /// <summary>The SFNT version of PostScript outlines.</summary>
    internal const uint PostScriptVersion = 0x4F54544F;

    /// <summary>The head table tag.</summary>
    internal const uint HeadTag = 0x68656164;

    /// <summary>The hhea table tag.</summary>
    internal const uint HheaTag = 0x68686561;

    /// <summary>The maxp table tag.</summary>
    internal const uint MaxpTag = 0x6D617870;

    /// <summary>The hmtx table tag.</summary>
    internal const uint HmtxTag = 0x686D7478;

    /// <summary>The cmap table tag.</summary>
    internal const uint CmapTag = 0x636D6170;

    /// <summary>The CFF2 table tag.</summary>
    internal const uint Cff2Tag = 0x43464632;

    /// <summary>The VORG table tag.</summary>
    internal const uint VorgTag = 0x564F5247;

    /// <summary>The Windows platform identifier of cmap and name records.</summary>
    internal const int WindowsPlatform = 3;

    /// <summary>The Unicode platform identifier of cmap and name records.</summary>
    internal const int UnicodePlatform = 0;

    /// <summary>The Macintosh platform identifier of cmap and name records.</summary>
    internal const int MacintoshPlatform = 1;

    /// <summary>The size of the table directory header.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of a table directory record.</summary>
    private const int RecordSize = 16;

    /// <summary>The offset of the table count in the header.</summary>
    private const int TableCountOffset = 4;

    /// <summary>The offset of the table offset in a record.</summary>
    private const int RecordOffsetField = 8;

    /// <summary>The offset of the table length in a record.</summary>
    private const int RecordLengthField = 12;

    /// <summary>The padding boundary mask of four bytes.</summary>
    private const int BoundaryMask = 3;

    /// <summary>The size of a head table.</summary>
    private const int HeadSize = 54;

    /// <summary>The offset of the magic number in a head table.</summary>
    private const int HeadMagicOffset = 12;

    /// <summary>The magic number of a head table.</summary>
    private const uint HeadMagic = 0x5F0F3CF5;

    /// <summary>The offset of the design units in a head table.</summary>
    private const int UnitsPerEmOffset = 18;

    /// <summary>The size of an hhea table.</summary>
    private const int HheaSize = 36;

    /// <summary>The offset of the ascent in an hhea table.</summary>
    private const int AscentOffset = 4;

    /// <summary>The offset of the descent in an hhea table.</summary>
    private const int DescentOffset = 6;

    /// <summary>The offset of the metric count in an hhea table.</summary>
    private const int MetricCountOffset = 34;

    /// <summary>The size of a maxp table of version 0.5.</summary>
    private const int MaxpSize = 6;

    /// <summary>The version of a maxp table for fonts with PostScript outlines.</summary>
    private const uint MaxpVersion = 0x00005000;

    /// <summary>The offset of the glyph count in a maxp table.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The size of a long horizontal metric.</summary>
    private const int MetricSize = 4;

    /// <summary>The size of a cmap encoding record.</summary>
    private const int EncodingRecordSize = 8;

    /// <summary>The size of the cmap header.</summary>
    private const int CmapHeaderSize = 4;

    /// <summary>The offset of the record count in a cmap header.</summary>
    private const int CmapRecordCountOffset = 2;

    /// <summary>The offset of the subtable offset in a cmap encoding record.</summary>
    private const int EncodingOffsetField = 4;

    /// <summary>The offset of the encoding in a cmap encoding record.</summary>
    private const int EncodingField = 2;

    /// <summary>The format of a trimmed table mapping.</summary>
    private const int TrimmedTableFormat = 6;

    /// <summary>The size of the fixed part of a format 6 subtable.</summary>
    private const int TrimmedTableHeader = 10;

    /// <summary>The offset of the length in a format 6 or format 0 subtable.</summary>
    private const int ShortLengthOffset = 2;

    /// <summary>The offset of the first code in a format 6 subtable.</summary>
    private const int FirstCodeOffset = 6;

    /// <summary>The offset of the code count in a format 6 subtable.</summary>
    private const int CodeCountOffset = 8;

    /// <summary>The size of a glyph entry.</summary>
    private const int GlyphEntrySize = 2;

    /// <summary>The format of a trimmed array mapping.</summary>
    private const uint TrimmedArrayFormat = 10;

    /// <summary>The number of bits of a 16-bit word.</summary>
    private const int WordBits = 16;

    /// <summary>The size of the fixed part of a format 10 subtable.</summary>
    private const int TrimmedArrayHeader = 20;

    /// <summary>The offset of the length in a format 10 subtable.</summary>
    private const int LongLengthOffset = 4;

    /// <summary>The offset of the first code in a format 10 subtable.</summary>
    private const int ArrayFirstCodeOffset = 12;

    /// <summary>The offset of the code count in a format 10 subtable.</summary>
    private const int ArrayCodeCountOffset = 16;

    /// <summary>The length of a format 0 subtable.</summary>
    private const int ByteMapLength = 262;

    /// <summary>The offset of the glyph array in a format 0 subtable.</summary>
    private const int ByteMapGlyphsOffset = 6;

    /// <summary>The size of the fixed part of a VORG table.</summary>
    private const int VorgHeader = 8;

    /// <summary>The size of a VORG record.</summary>
    private const int VorgRecordSize = 4;

    /// <summary>The offset of the default origin in a VORG table.</summary>
    private const int VorgDefaultOffset = 4;

    /// <summary>The offset of the record count in a VORG table.</summary>
    private const int VorgCountOffset = 6;

    /// <summary>The signature of a collection.</summary>
    private const uint CollectionSignature = 0x74746366;

    /// <summary>The size of the header of a collection with one face.</summary>
    private const int CollectionHeaderSize = 16;

    /// <summary>The offset of the version in a collection header.</summary>
    private const int CollectionVersionOffset = 4;

    /// <summary>The offset of the face count in a collection header.</summary>
    private const int CollectionCountOffset = 8;

    /// <summary>The offset of the first face offset in a collection header.</summary>
    private const int CollectionFaceOffset = 12;

    /// <summary>Builds a standalone font.</summary>
    /// <param name="version">The SFNT version.</param>
    /// <param name="tables">The tables.</param>
    /// <returns>The font bytes, with every table on a four-byte boundary.</returns>
    internal static byte[] Build(uint version, IReadOnlyList<(uint Tag, byte[] Data)> tables)
    {
        var sorted = Sort(tables);
        var font = new byte[HeaderSize + (RecordSize * sorted.Count)];
        BinaryPrimitives.WriteUInt32BigEndian(font, version);
        BinaryPrimitives.WriteUInt16BigEndian(font.AsSpan(TableCountOffset), (ushort)sorted.Count);
        var position = font.Length;
        for (var index = 0; index < sorted.Count; index++)
        {
            var record = HeaderSize + (RecordSize * index);
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(record), sorted[index].Tag);
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(record + RecordOffsetField), (uint)position);
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(record + RecordLengthField), (uint)sorted[index].Data.Length);
            position += (sorted[index].Data.Length + BoundaryMask) & ~BoundaryMask;
        }

        Array.Resize(ref font, position);
        var offset = HeaderSize + (RecordSize * sorted.Count);
        foreach (var table in sorted)
        {
            table.Data.CopyTo(font, offset);
            offset += (table.Data.Length + BoundaryMask) & ~BoundaryMask;
        }

        return font;
    }

    /// <summary>Builds a collection with one face whose tables follow each other without padding, so that most of them start off four-byte boundaries.</summary>
    /// <param name="version">The SFNT version of the face.</param>
    /// <param name="tables">The tables of the face.</param>
    /// <returns>The collection bytes.</returns>
    internal static byte[] BuildUnalignedCollection(uint version, IReadOnlyList<(uint Tag, byte[] Data)> tables)
    {
        var sorted = Sort(tables);
        var directorySize = HeaderSize + (RecordSize * sorted.Count);
        var length = CollectionHeaderSize + directorySize;
        foreach (var table in sorted)
        {
            length += table.Data.Length;
        }

        var collection = new byte[length];
        BinaryPrimitives.WriteUInt32BigEndian(collection, CollectionSignature);
        BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(CollectionVersionOffset), TrueTypeVersion);
        BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(CollectionCountOffset), 1);
        BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(CollectionFaceOffset), CollectionHeaderSize);
        BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(CollectionHeaderSize), version);
        BinaryPrimitives.WriteUInt16BigEndian(collection.AsSpan(CollectionHeaderSize + TableCountOffset), (ushort)sorted.Count);
        var position = CollectionHeaderSize + directorySize;
        for (var index = 0; index < sorted.Count; index++)
        {
            var record = CollectionHeaderSize + HeaderSize + (RecordSize * index);
            BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(record), sorted[index].Tag);
            BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(record + RecordOffsetField), (uint)position);
            BinaryPrimitives.WriteUInt32BigEndian(collection.AsSpan(record + RecordLengthField), (uint)sorted[index].Data.Length);
            sorted[index].Data.CopyTo(collection, position);
            position += sorted[index].Data.Length;
        }

        return collection;
    }

    /// <summary>Reads the tables of a standalone font.</summary>
    /// <param name="font">The font bytes.</param>
    /// <returns>The tables in directory order.</returns>
    internal static List<(uint Tag, byte[] Data)> ReadTables(byte[] font)
    {
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(TableCountOffset));
        var tables = new List<(uint Tag, byte[] Data)>(count);
        for (var index = 0; index < count; index++)
        {
            var record = HeaderSize + (RecordSize * index);
            var offset = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + RecordOffsetField));
            var length = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + RecordLengthField));
            tables.Add((BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record)), font.AsSpan(offset, length).ToArray()));
        }

        return tables;
    }

    /// <summary>Replaces or adds a table of a standalone font.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="tag">The tag of the table to replace or add.</param>
    /// <param name="data">The new table.</param>
    /// <returns>The new font bytes.</returns>
    internal static byte[] WithTable(byte[] font, uint tag, byte[] data)
    {
        var tables = ReadTables(font);
        _ = tables.RemoveAll(table => table.Tag == tag);
        tables.Add((tag, data));
        return Build(BinaryPrimitives.ReadUInt32BigEndian(font), tables);
    }

    /// <summary>Creates a head table.</summary>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <returns>The table.</returns>
    internal static byte[] Head(int unitsPerEm)
    {
        var head = new byte[HeadSize];
        BinaryPrimitives.WriteUInt32BigEndian(head, TrueTypeVersion);
        BinaryPrimitives.WriteUInt32BigEndian(head.AsSpan(HeadMagicOffset), HeadMagic);
        BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(UnitsPerEmOffset), (ushort)unitsPerEm);
        return head;
    }

    /// <summary>Creates an hhea table.</summary>
    /// <param name="ascent">The ascent.</param>
    /// <param name="descent">The descent, which is negative.</param>
    /// <param name="metricCount">The number of long horizontal metrics.</param>
    /// <returns>The table.</returns>
    internal static byte[] Hhea(int ascent, int descent, int metricCount)
    {
        var hhea = new byte[HheaSize];
        BinaryPrimitives.WriteUInt32BigEndian(hhea, TrueTypeVersion);
        BinaryPrimitives.WriteInt16BigEndian(hhea.AsSpan(AscentOffset), (short)ascent);
        BinaryPrimitives.WriteInt16BigEndian(hhea.AsSpan(DescentOffset), (short)descent);
        BinaryPrimitives.WriteUInt16BigEndian(hhea.AsSpan(MetricCountOffset), (ushort)metricCount);
        return hhea;
    }

    /// <summary>Creates a version 0.5 maxp table.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The table.</returns>
    internal static byte[] Maxp(int glyphCount)
    {
        var maxp = new byte[MaxpSize];
        BinaryPrimitives.WriteUInt32BigEndian(maxp, MaxpVersion);
        BinaryPrimitives.WriteUInt16BigEndian(maxp.AsSpan(GlyphCountOffset), (ushort)glyphCount);
        return maxp;
    }

    /// <summary>Creates an hmtx table with a long metric for every glyph.</summary>
    /// <param name="advances">The advance widths.</param>
    /// <returns>The table.</returns>
    internal static byte[] Hmtx(params int[] advances)
    {
        var hmtx = new byte[advances.Length * MetricSize];
        for (var index = 0; index < advances.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(hmtx.AsSpan(index * MetricSize), (ushort)advances[index]);
        }

        return hmtx;
    }

    /// <summary>Creates a cmap table.</summary>
    /// <param name="records">The encoding records with their subtables.</param>
    /// <returns>The table.</returns>
    internal static byte[] Cmap(params (int Platform, int Encoding, byte[] Subtable)[] records)
    {
        var header = CmapHeaderSize + (EncodingRecordSize * records.Length);
        var length = header;
        foreach (var record in records)
        {
            length += record.Subtable.Length;
        }

        var cmap = new byte[length];
        BinaryPrimitives.WriteUInt16BigEndian(cmap.AsSpan(CmapRecordCountOffset), (ushort)records.Length);
        var position = header;
        for (var index = 0; index < records.Length; index++)
        {
            var record = CmapHeaderSize + (EncodingRecordSize * index);
            BinaryPrimitives.WriteUInt16BigEndian(cmap.AsSpan(record), (ushort)records[index].Platform);
            BinaryPrimitives.WriteUInt16BigEndian(cmap.AsSpan(record + EncodingField), (ushort)records[index].Encoding);
            BinaryPrimitives.WriteUInt32BigEndian(cmap.AsSpan(record + EncodingOffsetField), (uint)position);
            records[index].Subtable.CopyTo(cmap, position);
            position += records[index].Subtable.Length;
        }

        return cmap;
    }

    /// <summary>Creates a format 6 trimmed table mapping.</summary>
    /// <param name="firstCode">The first character code.</param>
    /// <param name="glyphs">The glyph of each code from the first.</param>
    /// <returns>The subtable.</returns>
    internal static byte[] CmapFormat6(int firstCode, params int[] glyphs)
    {
        var subtable = new byte[TrimmedTableHeader + (GlyphEntrySize * glyphs.Length)];
        BinaryPrimitives.WriteUInt16BigEndian(subtable, TrimmedTableFormat);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(ShortLengthOffset), (ushort)subtable.Length);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(FirstCodeOffset), (ushort)firstCode);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(CodeCountOffset), (ushort)glyphs.Length);
        for (var index = 0; index < glyphs.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(TrimmedTableHeader + (GlyphEntrySize * index)), (ushort)glyphs[index]);
        }

        return subtable;
    }

    /// <summary>Creates a format 10 trimmed array mapping.</summary>
    /// <param name="firstCode">The first character code.</param>
    /// <param name="glyphs">The glyph of each code from the first.</param>
    /// <returns>The subtable.</returns>
    internal static byte[] CmapFormat10(int firstCode, params int[] glyphs)
    {
        var subtable = new byte[TrimmedArrayHeader + (GlyphEntrySize * glyphs.Length)];
        BinaryPrimitives.WriteUInt32BigEndian(subtable, TrimmedArrayFormat << WordBits);
        BinaryPrimitives.WriteUInt32BigEndian(subtable.AsSpan(LongLengthOffset), (uint)subtable.Length);
        BinaryPrimitives.WriteUInt32BigEndian(subtable.AsSpan(ArrayFirstCodeOffset), (uint)firstCode);
        BinaryPrimitives.WriteUInt32BigEndian(subtable.AsSpan(ArrayCodeCountOffset), (uint)glyphs.Length);
        for (var index = 0; index < glyphs.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(TrimmedArrayHeader + (GlyphEntrySize * index)), (ushort)glyphs[index]);
        }

        return subtable;
    }

    /// <summary>Creates a format 0 byte mapping.</summary>
    /// <param name="glyphs">The glyph of each code, keyed by code.</param>
    /// <returns>The subtable.</returns>
    internal static byte[] CmapFormat0(IReadOnlyDictionary<int, int> glyphs)
    {
        var subtable = new byte[ByteMapLength];
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(ShortLengthOffset), ByteMapLength);
        foreach (var pair in glyphs)
        {
            subtable[ByteMapGlyphsOffset + pair.Key] = (byte)pair.Value;
        }

        return subtable;
    }

    /// <summary>Creates a VORG table.</summary>
    /// <param name="defaultOrigin">The vertical origin of the glyphs without a record.</param>
    /// <param name="records">The glyph indices with their vertical origins, in ascending order of glyph.</param>
    /// <returns>The table.</returns>
    internal static byte[] Vorg(int defaultOrigin, params (int Glyph, int Origin)[] records)
    {
        var vorg = new byte[VorgHeader + (VorgRecordSize * records.Length)];
        BinaryPrimitives.WriteUInt16BigEndian(vorg, 1);
        BinaryPrimitives.WriteInt16BigEndian(vorg.AsSpan(VorgDefaultOffset), (short)defaultOrigin);
        BinaryPrimitives.WriteUInt16BigEndian(vorg.AsSpan(VorgCountOffset), (ushort)records.Length);
        for (var index = 0; index < records.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(vorg.AsSpan(VorgHeader + (VorgRecordSize * index)), (ushort)records[index].Glyph);
            BinaryPrimitives.WriteInt16BigEndian(vorg.AsSpan(VorgHeader + (VorgRecordSize * index) + GlyphEntrySize), (short)records[index].Origin);
        }

        return vorg;
    }

    /// <summary>Orders tables by tag.</summary>
    /// <param name="tables">The tables.</param>
    /// <returns>A sorted copy.</returns>
    private static List<(uint Tag, byte[] Data)> Sort(IReadOnlyList<(uint Tag, byte[] Data)> tables)
    {
        var sorted = new List<(uint Tag, byte[] Data)>(tables);
        sorted.Sort(static (left, right) => left.Tag.CompareTo(right.Tag));
        return sorted;
    }
}
