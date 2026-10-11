// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Builds cmap subtables of the formats 2, 4 and 14.</summary>
internal static class SyntheticCmap
{
    /// <summary>The number of sub-header keys of a format 2 subtable.</summary>
    private const int KeyCount = 256;

    /// <summary>The size of the fixed header of a format 2 subtable.</summary>
    private const int Format2Header = 6;

    /// <summary>The size of a sub-header.</summary>
    private const int SubHeaderSize = 8;

    /// <summary>The size of a glyph entry.</summary>
    private const int EntrySize = 2;

    /// <summary>The size of the fixed part of a format 4 subtable.</summary>
    private const int Format4Header = 16;

    /// <summary>The size of a segment of a format 4 subtable.</summary>
    private const int SegmentSize = 8;

    /// <summary>The size of a selector record of a format 14 subtable.</summary>
    private const int SelectorRecordSize = 11;

    /// <summary>The size of the header of a format 14 subtable.</summary>
    private const int Format14Header = 10;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of the format of segment mappings.</summary>
    private const int SegmentFormat = 4;

    /// <summary>The number of the format of variation sequences.</summary>
    private const int VariationFormat = 14;

    /// <summary>The number of the format of high-byte mappings.</summary>
    private const int HighByteFormat = 2;

    /// <summary>The offset of the doubled segment count in a format 4 subtable.</summary>
    private const int SegmentCountField = 6;

    /// <summary>The offset of the end codes in a format 4 subtable.</summary>
    private const int EndCodesField = 14;

    /// <summary>The number of arrays that precede the delta array of a format 4 subtable after the end codes.</summary>
    private const int DeltaArrays = 2;

    /// <summary>The offset of the default table offset in a selector record.</summary>
    private const int DefaultOffsetField = 3;

    /// <summary>The offset of the non-default table offset in a selector record.</summary>
    private const int NonDefaultOffsetField = 7;

    /// <summary>The offset of the record count in a format 14 subtable.</summary>
    private const int SelectorCountField = 6;

    /// <summary>The offset of the entry count in a sub-header.</summary>
    private const int SubHeaderCountField = 2;

    /// <summary>The offset of the range offset in a sub-header.</summary>
    private const int SubHeaderRangeField = 6;

    /// <summary>The number of bits of a 16-bit value.</summary>
    private const int ShortBits = 16;

    /// <summary>The number of bits of a 24-bit value.</summary>
    private const int ThreeByteBits = 24;

    /// <summary>The last code of the Basic Multilingual Plane.</summary>
    private const int LastCode = 0xFFFF;

    /// <summary>Creates a format 2 subtable that maps one-byte codes and two-byte codes.</summary>
    /// <param name="oneByte">The glyph of each one-byte code, keyed by code.</param>
    /// <param name="twoByte">The glyph of each two-byte code, keyed by code with the lead byte in the high byte.</param>
    /// <returns>The subtable.</returns>
    internal static byte[] Format2(IReadOnlyDictionary<int, int> oneByte, IReadOnlyDictionary<int, int> twoByte)
    {
        var leads = new SortedDictionary<int, SortedDictionary<int, int>>();
        foreach (var pair in twoByte)
        {
            var lead = pair.Key >> ByteBits;
            if (!leads.TryGetValue(lead, out var lows))
            {
                lows = [];
                leads[lead] = lows;
            }

            lows[pair.Key & byte.MaxValue] = pair.Value;
        }

        var subHeaders = new List<byte[]>();
        var glyphs = new List<ushort>();
        var keys = new ushort[KeyCount];
        var oneByteFirst = Minimum(oneByte.Keys);
        var oneByteLast = Maximum(oneByte.Keys);
        AddSubHeader(subHeaders, glyphs, oneByteFirst, oneByteLast, oneByte, subHeaderCount: 1 + leads.Count);
        var index = 1;
        foreach (var (lead, lows) in leads)
        {
            keys[lead] = (ushort)(index * SubHeaderSize);
            var first = Minimum(lows.Keys);
            AddSubHeader(subHeaders, glyphs, first, Maximum(lows.Keys), lows, subHeaderCount: 1 + leads.Count);
            index++;
        }

        FixRangeOffsets(subHeaders);
        return Join(keys, subHeaders, glyphs);
    }

    /// <summary>Creates a format 4 subtable with one segment for each code.</summary>
    /// <param name="glyphs">The glyph of each code, keyed by code.</param>
    /// <returns>The subtable.</returns>
    internal static byte[] Format4(IReadOnlyDictionary<int, int> glyphs)
    {
        var codes = new List<int>(glyphs.Keys);
        codes.Sort();
        var count = codes.Count + 1;
        var subtable = new byte[Format4Header + (SegmentSize * count)];
        BinaryPrimitives.WriteUInt16BigEndian(subtable, SegmentFormat);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(EntrySize), (ushort)subtable.Length);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(SegmentCountField), (ushort)(count * EntrySize));
        for (var index = 0; index < count; index++)
        {
            var code = index < codes.Count ? codes[index] : LastCode;
            var glyph = index < codes.Count ? glyphs[code] : 0;
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(EndCodesField + (EntrySize * index)), (ushort)code);
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(Format4Header + (EntrySize * count) + (EntrySize * index)), (ushort)code);
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(Format4Header + (EntrySize * DeltaArrays * count) + (EntrySize * index)), (ushort)(glyph - code));
        }

        return subtable;
    }

    /// <summary>Creates a format 14 subtable of variation sequences.</summary>
    /// <param name="selectors">The variation selectors with their default ranges (first base character and additional count) and non-default mappings (base character and glyph).</param>
    /// <returns>The subtable.</returns>
    internal static byte[] Format14(params (int Selector, (int First, int Additional)[] Defaults, (int Base, int Glyph)[] Mappings)[] selectors)
    {
        var body = new List<byte>();
        var records = new byte[SelectorRecordSize * selectors.Length];
        var start = Format14Header + records.Length;
        for (var index = 0; index < selectors.Length; index++)
        {
            var (selector, defaults, mappings) = selectors[index];
            var defaultOffset = 0;
            var mappingOffset = 0;
            if (defaults.Length != 0)
            {
                defaultOffset = start + body.Count;
                body.AddRange(UInt32(defaults.Length));
                foreach (var (first, additional) in defaults)
                {
                    body.AddRange(UInt24(first));
                    body.Add((byte)additional);
                }
            }

            if (mappings.Length != 0)
            {
                mappingOffset = start + body.Count;
                body.AddRange(UInt32(mappings.Length));
                foreach (var (baseCharacter, glyph) in mappings)
                {
                    body.AddRange(UInt24(baseCharacter));
                    body.Add((byte)(glyph >> ByteBits));
                    body.Add((byte)glyph);
                }
            }

            var record = SelectorRecordSize * index;
            UInt24(selector).CopyTo(records, record);
            UInt32(defaultOffset).CopyTo(records, record + DefaultOffsetField);
            UInt32(mappingOffset).CopyTo(records, record + NonDefaultOffsetField);
        }

        var subtable = new byte[start + body.Count];
        BinaryPrimitives.WriteUInt16BigEndian(subtable, VariationFormat);
        BinaryPrimitives.WriteUInt32BigEndian(subtable.AsSpan(EntrySize), (uint)subtable.Length);
        BinaryPrimitives.WriteUInt32BigEndian(subtable.AsSpan(SelectorCountField), (uint)selectors.Length);
        records.CopyTo(subtable, Format14Header);
        body.CopyTo(subtable, start);
        return subtable;
    }

    /// <summary>Adds a sub-header and its glyph entries.</summary>
    /// <param name="subHeaders">The sub-headers so far.</param>
    /// <param name="glyphs">The glyph entries so far.</param>
    /// <param name="first">The first low byte.</param>
    /// <param name="last">The last low byte.</param>
    /// <param name="map">The glyph of each code of the sub-header, keyed by its low byte or its code.</param>
    /// <param name="subHeaderCount">The number of sub-headers of the subtable.</param>
    private static void AddSubHeader(List<byte[]> subHeaders, List<ushort> glyphs, int first, int last, IReadOnlyDictionary<int, int> map, int subHeaderCount)
    {
        var header = new byte[SubHeaderSize];
        var count = first > last ? 0 : last - first + 1;
        BinaryPrimitives.WriteUInt16BigEndian(header, (ushort)first);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(SubHeaderCountField), (ushort)count);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(SubHeaderRangeField), (ushort)glyphs.Count);
        subHeaders.Add(header);
        for (var low = first; low <= last; low++)
        {
            glyphs.Add((ushort)(map.TryGetValue(low, out var glyph) ? glyph : 0));
        }

        _ = subHeaderCount;
    }

    /// <summary>Turns the glyph positions stored in the range offsets into byte offsets from the range offset fields.</summary>
    /// <param name="subHeaders">The sub-headers.</param>
    private static void FixRangeOffsets(List<byte[]> subHeaders)
    {
        for (var index = 0; index < subHeaders.Count; index++)
        {
            var position = BinaryPrimitives.ReadUInt16BigEndian(subHeaders[index].AsSpan(SubHeaderRangeField));
            var remaining = ((subHeaders.Count - index) * SubHeaderSize) - SubHeaderRangeField;
            BinaryPrimitives.WriteUInt16BigEndian(subHeaders[index].AsSpan(SubHeaderRangeField), (ushort)(remaining + (position * EntrySize)));
        }
    }

    /// <summary>Joins the parts of a format 2 subtable.</summary>
    /// <param name="keys">The sub-header keys.</param>
    /// <param name="subHeaders">The sub-headers.</param>
    /// <param name="glyphs">The glyph entries.</param>
    /// <returns>The subtable.</returns>
    private static byte[] Join(ushort[] keys, List<byte[]> subHeaders, List<ushort> glyphs)
    {
        var length = Format2Header + (EntrySize * KeyCount) + (SubHeaderSize * subHeaders.Count) + (EntrySize * glyphs.Count);
        var subtable = new byte[length];
        BinaryPrimitives.WriteUInt16BigEndian(subtable, HighByteFormat);
        BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(EntrySize), (ushort)length);
        for (var index = 0; index < KeyCount; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(Format2Header + (EntrySize * index)), keys[index]);
        }

        var position = Format2Header + (EntrySize * KeyCount);
        foreach (var header in subHeaders)
        {
            header.CopyTo(subtable, position);
            position += SubHeaderSize;
        }

        foreach (var glyph in glyphs)
        {
            BinaryPrimitives.WriteUInt16BigEndian(subtable.AsSpan(position), glyph);
            position += EntrySize;
        }

        return subtable;
    }

    /// <summary>Gets the smallest value of a collection.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The smallest value, or 1 for none.</returns>
    private static int Minimum(IEnumerable<int> values)
    {
        var result = int.MaxValue;
        foreach (var value in values)
        {
            result = Math.Min(result, value);
        }

        return result == int.MaxValue ? 1 : result;
    }

    /// <summary>Gets the largest value of a collection.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The largest value, or 0 for none.</returns>
    private static int Maximum(IEnumerable<int> values)
    {
        var result = 0;
        foreach (var value in values)
        {
            result = Math.Max(result, value);
        }

        return result;
    }

    /// <summary>Encodes a 24-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The three bytes.</returns>
    private static byte[] UInt24(int value) => [(byte)(value >> ShortBits), (byte)(value >> ByteBits), (byte)value];

    /// <summary>Encodes a 32-bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The four bytes.</returns>
    private static byte[] UInt32(int value) => [(byte)(value >> ThreeByteBits), (byte)(value >> ShortBits), (byte)(value >> ByteBits), (byte)value];
}
