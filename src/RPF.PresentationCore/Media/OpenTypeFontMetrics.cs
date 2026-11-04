// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads default-instance horizontal metrics from standalone SFNT fonts.</summary>
/// <remarks>
/// Supports Unicode cmap formats 4 and 12. Collections, compressed fonts, shaping,
/// outlines and variable-instance adjustments are outside this reader's contract.
/// The input is not retained. All offsets and mapped glyph IDs are checked before publication.
/// </remarks>
internal sealed partial class OpenTypeFontMetrics
{
    /// <summary>Stores default-instance advance widths indexed by glyph ID.</summary>
    private readonly ushort[] _advances;

    /// <summary>Stores signed left side bearings indexed by glyph ID.</summary>
    private readonly short[] _bearings;

    /// <summary>Stores the expanded BMP map when format 4 was selected.</summary>
    private readonly ushort[]? _bmp;

    /// <summary>Stores sorted full-repertoire mapping groups.</summary>
    private readonly CharacterGroup[] _groups;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontMetrics"/> class.</summary>
    /// <param name="unitsPerEm">The font design scale.</param>
    /// <param name="advances">The validated glyph advances.</param>
    /// <param name="bearings">The validated glyph bearings.</param>
    /// <param name="bmp">The optional expanded format-4 map.</param>
    /// <param name="groups">The format-12 groups.</param>
    private OpenTypeFontMetrics(ushort unitsPerEm, ushort[] advances, short[] bearings, ushort[]? bmp, CharacterGroup[] groups)
    {
        UnitsPerEm = unitsPerEm;
        _advances = advances;
        _bearings = bearings;
        _bmp = bmp;
        _groups = groups;
    }

    /// <summary>Gets the number of design units per em.</summary>
    internal ushort UnitsPerEm { get; }

    /// <summary>Gets the number of glyphs, including the missing glyph.</summary>
    internal int GlyphCount => _advances.Length;

    /// <summary>Parses the supported SFNT tables without retaining caller-owned memory.</summary>
    /// <param name="data">The complete standalone font.</param>
    /// <returns>The immutable validated character and metric data.</returns>
    /// <exception cref="InvalidDataException">Required data is absent or malformed.</exception>
    /// <exception cref="NotSupportedException">The container or Unicode cmap format is unsupported.</exception>
    internal static OpenTypeFontMetrics Parse(ReadOnlySpan<byte> data)
    {
        var tables = ReadDirectory(data);
        var head = GetTable(data, tables, 0x68656164, HeadTableSize);
        Require(U32(head, HeadMagicOffset) == 0x5F0F3CF5);
        var unitsPerEm = U16(head, UnitsPerEmOffset);
        Require(unitsPerEm is >= MinimumUnitsPerEm and <= MaximumUnitsPerEm);
        var maxp = GetTable(data, tables, 0x6D617870, MaximumProfileHeaderSize);
        var maxpVersion = U32(maxp, 0);
        ValidateMaximumProfile(maxp, maxpVersion);
        var glyphCount = U16(maxp, DWordSize);
        Require(glyphCount != 0);
        var hhea = GetTable(data, tables, 0x68686561, HorizontalHeaderSize);
        Require(U32(hhea, 0) == 0x00010000 && U16(hhea, MetricFormatOffset) == 0);
        var metricCount = U16(hhea, MetricCountOffset);
        Require(metricCount != 0 && metricCount <= glyphCount);
        var hmtx = GetTable(data, tables, 0x686D7478, (DWordSize * metricCount) + (WordSize * (glyphCount - metricCount)));
        var advances = new ushort[glyphCount];
        var bearings = new short[glyphCount];
        for (var i = 0; i < glyphCount; i++)
        {
            advances[i] = U16(hmtx, DWordSize * Math.Min(i, metricCount - 1));
            var bearingOffset = i < metricCount ? (DWordSize * i) + WordSize : (DWordSize * metricCount) + (WordSize * (i - metricCount));
            bearings[i] = BinaryPrimitives.ReadInt16BigEndian(hmtx[bearingOffset..]);
        }

        var cmap = SelectCharacterMap(GetTable(data, tables, 0x636D6170, DWordSize));
        return U16(cmap, 0) == BmpMapFormat
            ? new(unitsPerEm, advances, bearings, ReadBmp(cmap, glyphCount), [])
            : new(unitsPerEm, advances, bearings, null, ReadGroups(cmap, glyphCount));
    }

    /// <summary>Reads and bounds-checks the SFNT table directory.</summary>
    /// <param name="data">The complete font.</param>
    /// <returns>The unique, nonoverlapping table ranges.</returns>
    internal static Dictionary<uint, TableRange> ReadDirectory(ReadOnlySpan<byte> data)
    {
        Require(data.Length >= SfntHeaderSize);
        var signature = U32(data, 0);
        if (signature is not (0x00010000 or 0x4F54544F))
        {
            throw new NotSupportedException("Only standalone TrueType and OpenType SFNT fonts are supported.");
        }

        var count = U16(data, DWordSize);
        var directoryEnd = SfntHeaderSize + (DirectoryEntrySize * count);
        Require(count is > 0 and <= MaximumTableCount && directoryEnd <= data.Length);
        var tables = new Dictionary<uint, TableRange>(count);
        for (var i = 0; i < count; i++)
        {
            var entry = SfntHeaderSize + (DirectoryEntrySize * i);
            var offset = U32(data, entry + TableOffsetPosition);
            var length = U32(data, entry + TableLengthPosition);
            Require(offset >= directoryEnd && (offset & AlignmentMask) == 0 && offset <= data.Length && length <= data.Length - offset);
            Require(tables.TryAdd(U32(data, entry), new((int)offset, (int)length)));
        }

        var ranges = new TableRange[tables.Count];
        tables.Values.CopyTo(ranges, 0);
        Array.Sort(ranges, static (left, right) => left.Offset.CompareTo(right.Offset));
        for (var i = 1; i < ranges.Length; i++)
        {
            Require(ranges[i - 1].Offset + ranges[i - 1].Length <= ranges[i].Offset);
        }

        return tables;
    }

    /// <summary>Returns a required table after validating its minimum size.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="tables">The validated directory.</param>
    /// <param name="tag">The four-byte table tag.</param>
    /// <param name="minimumLength">The minimum readable size.</param>
    /// <returns>The table bytes.</returns>
    internal static ReadOnlySpan<byte> GetTable(ReadOnlySpan<byte> data, Dictionary<uint, TableRange> tables, uint tag, int minimumLength)
    {
        Require(tables.TryGetValue(tag, out var table) && table.Length >= minimumLength);
        return data.Slice(table.Offset, table.Length);
    }

    /// <summary>Maps a Unicode scalar to its glyph ID, or zero when absent.</summary>
    /// <param name="scalar">The Unicode scalar value.</param>
    /// <returns>The glyph ID; invalid Unicode scalars also return zero.</returns>
    internal ushort MapCharacter(int scalar)
    {
        if ((uint)scalar > 0x10FFFF || scalar is >= 0xD800 and <= 0xDFFF)
        {
            return 0;
        }

        if (_bmp is not null)
        {
            return scalar < _bmp.Length ? _bmp[scalar] : (ushort)0;
        }

        var low = 0;
        var high = _groups.Length - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / WordSize);
            var group = _groups[middle];
            if ((uint)scalar < group.Start)
            {
                high = middle - 1;
            }
            else if ((uint)scalar > group.End)
            {
                low = middle + 1;
            }
            else
            {
                return (ushort)(group.FirstGlyph + (uint)scalar - group.Start);
            }
        }

        return 0;
    }

    /// <summary>Gets an unscaled horizontal advance in design units.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <returns>The advance width.</returns>
    internal ushort GetAdvanceWidth(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _advances[glyphId];
    }

    /// <summary>Gets an unscaled horizontal left side bearing in design units.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <returns>The signed bearing.</returns>
    internal short GetLeftSideBearing(int glyphId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, GlyphCount);
        return _bearings[glyphId];
    }

    /// <summary>Selects a supported Unicode map, preferring the full repertoire.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <returns>The selected subtable, limited to its declared size.</returns>
    private static ReadOnlySpan<byte> SelectCharacterMap(ReadOnlySpan<byte> cmap)
    {
        Require(U16(cmap, 0) == 0);
        var count = U16(cmap, WordSize);
        var recordsEnd = CmapHeaderSize + (EncodingRecordSize * count);
        Require(recordsEnd <= cmap.Length);
        var selectedOffset = 0;
        var selectedRank = 0;
        for (var i = 0; i < count; i++)
        {
            var record = CmapHeaderSize + (EncodingRecordSize * i);
            var platform = U16(cmap, record);
            var encoding = U16(cmap, record + WordSize);
            var offset = U32(cmap, record + DWordSize);
            Require(offset >= recordsEnd && offset <= cmap.Length - WordSize);
            var format = U16(cmap, (int)offset);
            var rank = GetMapRank(platform, encoding, format);
            if (rank > selectedRank)
            {
                selectedRank = rank;
                selectedOffset = (int)offset;
            }
        }

        if (selectedRank == 0)
        {
            throw new NotSupportedException("A Unicode cmap in format 4 or 12 is required.");
        }

        var selected = cmap[selectedOffset..];
        Require(selected.Length >= (selectedRank == 1 ? DWordSize : TwoDWordSize));
        var length = selectedRank == 1 ? U16(selected, WordSize) : U32(selected, DWordSize);
        Require(length >= GroupArrayOffset && length <= selected.Length);
        return selected[..(int)length];
    }

    /// <summary>Expands disjoint format-4 segments into a bounded BMP map.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The validated BMP map.</returns>
    private static ushort[] ReadBmp(ReadOnlySpan<byte> cmap, ushort glyphCount)
    {
        Require(cmap.Length >= GroupArrayOffset);
        var twiceCount = U16(cmap, SegmentCountOffset);
        var count = twiceCount / WordSize;
        Require(twiceCount != 0 && (twiceCount & 1) == 0 && SegmentHeaderSize + (SegmentArrayBytes * count) <= cmap.Length);
        Require(U16(cmap, EndCodesOffset + (WordSize * count)) == 0);
        var map = new ushort[BmpMapLength];
        var previousEnd = -1;
        for (var i = 0; i < count; i++)
        {
            var end = U16(cmap, EndCodesOffset + (WordSize * i));
            var start = U16(cmap, SegmentHeaderSize + (WordSize * count) + (WordSize * i));
            var delta = U16(cmap, SegmentHeaderSize + (DWordSize * count) + (WordSize * i));
            var rangePosition = SegmentHeaderSize + (ThreeWordSize * count) + (WordSize * i);
            var rangeOffset = U16(cmap, rangePosition);
            Require(start <= end && start > previousEnd && (rangeOffset & 1) == 0);
            Require(i != count - 1 || start == ushort.MaxValue);
            if (rangeOffset != 0)
            {
                var first = rangePosition + rangeOffset;
                var last = first + (WordSize * (end - start));
                Require(first >= SegmentHeaderSize + (SegmentArrayBytes * count) && last <= cmap.Length - WordSize);
            }

            for (var scalar = (int)start; scalar <= end; scalar++)
            {
                var glyph = ReadBmpGlyph(cmap, scalar, start, delta, rangePosition, rangeOffset);
                Require(glyph < glyphCount);
                map[scalar] = glyph;
            }

            previousEnd = end;
        }

        Require(previousEnd == 0xFFFF);
        return map;
    }

    /// <summary>Reads sorted format-12 groups with checked Unicode and glyph ranges.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The validated mapping groups.</returns>
    private static CharacterGroup[] ReadGroups(ReadOnlySpan<byte> cmap, ushort glyphCount)
    {
        Require(cmap.Length >= GroupArrayOffset && U16(cmap, WordSize) == 0);
        var count = U32(cmap, GroupCountOffset);
        Require(count <= MaximumCharacterGroups && count <= (cmap.Length - GroupArrayOffset) / GroupRecordSize);
        var groups = new CharacterGroup[(int)count];
        for (var i = 0; i < groups.Length; i++)
        {
            var record = GroupArrayOffset + (GroupRecordSize * i);
            var start = U32(cmap, record);
            var end = U32(cmap, record + DWordSize);
            var glyph = U32(cmap, record + TwoDWordSize);
            Require(start <= end && end <= 0x10FFFF && (i == 0 || start > groups[i - 1].End));
            Require((ulong)glyph + end - start < glyphCount);
            groups[i] = new(start, end, glyph);
        }

        return groups;
    }

    /// <summary>Reads an unsigned big-endian word at a previously checked offset.</summary>
    /// <param name="data">The containing bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Reads an unsigned big-endian double word at a previously checked offset.</summary>
    /// <param name="data">The containing bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned double word.</returns>
    private static uint U32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Rejects malformed font data before it can be consumed.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The SFNT font contains missing, truncated or inconsistent table data.");
    }

    /// <summary>Stores a validated table byte range.</summary>
    /// <param name="Offset">The start in the containing font.</param>
    /// <param name="Length">The declared table length.</param>
    internal readonly record struct TableRange(int Offset, int Length);

    /// <summary>Stores a contiguous sequential Unicode mapping.</summary>
    /// <param name="Start">The first character.</param>
    /// <param name="End">The last character.</param>
    /// <param name="FirstGlyph">The glyph corresponding to the first character.</param>
    private readonly record struct CharacterGroup(uint Start, uint End, uint FirstGlyph);
}
