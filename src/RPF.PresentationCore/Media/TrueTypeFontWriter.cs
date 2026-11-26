// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Assembles an SFNT font file from complete tables.</summary>
internal static class TrueTypeFontWriter
{
    /// <summary>The SFNT version for TrueType outlines.</summary>
    private const uint TrueTypeVersion = 0x00010000;

    /// <summary>The size of the offset table.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of one table record.</summary>
    private const int RecordSize = 16;

    /// <summary>The padding boundary for tables.</summary>
    private const int Alignment = 4;

    /// <summary>The value the whole-font checksum is subtracted from.</summary>
    private const uint ChecksumMagic = 0xB1B0AFBA;

    /// <summary>The offset of the checksum adjustment in the font header table.</summary>
    private const int ChecksumAdjustmentOffset = 8;

    /// <summary>The offset of the checksum within a record.</summary>
    private const int ChecksumField = 4;

    /// <summary>The offset of the table offset within a record.</summary>
    private const int OffsetField = 8;

    /// <summary>The offset of the table length within a record.</summary>
    private const int LengthField = 12;

    /// <summary>The offset of the search range in the offset table.</summary>
    private const int SearchRangeField = 6;

    /// <summary>The number of header words between the search range and the range shift.</summary>
    private const int RemainingHeaderWords = 2;

    /// <summary>Builds a font file from tables.</summary>
    /// <param name="tables">The tables, which are ordered by tag before writing.</param>
    /// <returns>The font file.</returns>
    internal static byte[] Build(List<TrueTypeTable> tables) => Build(tables, TrueTypeVersion);

    /// <summary>Builds a font file from tables.</summary>
    /// <param name="tables">The tables, which are ordered by tag before writing.</param>
    /// <param name="version">The SFNT version: the TrueType version, or OTTO for PostScript outlines.</param>
    /// <returns>The font file.</returns>
    internal static byte[] Build(List<TrueTypeTable> tables, uint version)
    {
        tables.Sort(static (left, right) => left.Tag.CompareTo(right.Tag));
        var length = HeaderSize + (tables.Count * RecordSize);
        foreach (var table in tables)
        {
            length += Pad(table.Data.Length);
        }

        var font = new byte[length];
        WriteHeader(font, tables.Count, version);
        var position = HeaderSize + (tables.Count * RecordSize);
        var headOffset = -1;
        for (var index = 0; index < tables.Count; index++)
        {
            var table = tables[index];
            WriteRecord(font, index, table, position);
            table.Data.CopyTo(font, position);
            headOffset = table.Tag == TrueTypeTags.Head ? position : headOffset;
            position += Pad(table.Data.Length);
        }

        if (headOffset >= 0)
        {
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(headOffset + ChecksumAdjustmentOffset), ChecksumMagic - Checksum(font));
        }

        return font;
    }

    /// <summary>Sums a buffer as big-endian words, treating missing trailing bytes as zero.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The wrapped checksum.</returns>
    internal static uint Checksum(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        var index = 0;
        for (; index + Alignment <= data.Length; index += Alignment)
        {
            sum += BinaryPrimitives.ReadUInt32BigEndian(data[index..]);
        }

        Span<byte> tail = stackalloc byte[Alignment];
        data[index..].CopyTo(tail);
        return sum + BinaryPrimitives.ReadUInt32BigEndian(tail);
    }

    /// <summary>Rounds a length up to the table alignment.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The padded length.</returns>
    private static int Pad(int length) => (length + (Alignment - 1)) & ~(Alignment - 1);

    /// <summary>Writes the offset table.</summary>
    /// <param name="font">The output.</param>
    /// <param name="count">The table count.</param>
    /// <param name="version">The SFNT version.</param>
    private static void WriteHeader(byte[] font, int count, uint version)
    {
        var selector = 0;
        while ((1 << (selector + 1)) <= count)
        {
            selector++;
        }

        var searchRange = (1 << selector) * RecordSize;
        BinaryPrimitives.WriteUInt32BigEndian(font, version);
        BinaryPrimitives.WriteUInt16BigEndian(font.AsSpan(sizeof(uint)), (ushort)count);
        BinaryPrimitives.WriteUInt16BigEndian(font.AsSpan(SearchRangeField), (ushort)searchRange);
        BinaryPrimitives.WriteUInt16BigEndian(font.AsSpan(SearchRangeField + sizeof(ushort)), (ushort)selector);
        BinaryPrimitives.WriteUInt16BigEndian(font.AsSpan(SearchRangeField + (RemainingHeaderWords * sizeof(ushort))), (ushort)((count * RecordSize) - searchRange));
    }

    /// <summary>Writes one directory record.</summary>
    /// <param name="font">The output.</param>
    /// <param name="index">The record index.</param>
    /// <param name="table">The table.</param>
    /// <param name="offset">The table offset.</param>
    private static void WriteRecord(byte[] font, int index, TrueTypeTable table, int offset)
    {
        var record = font.AsSpan(HeaderSize + (index * RecordSize));
        BinaryPrimitives.WriteUInt32BigEndian(record, table.Tag);
        BinaryPrimitives.WriteUInt32BigEndian(record[ChecksumField..], Checksum(table.Data));
        BinaryPrimitives.WriteUInt32BigEndian(record[OffsetField..], (uint)offset);
        BinaryPrimitives.WriteUInt32BigEndian(record[LengthField..], (uint)table.Data.Length);
    }
}
