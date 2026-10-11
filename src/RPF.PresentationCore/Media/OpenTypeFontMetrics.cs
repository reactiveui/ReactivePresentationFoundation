// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads default-instance horizontal metrics from standalone SFNT fonts.</summary>
/// <remarks>
/// Supports Unicode and TrueType symbol cmap formats 4 and 12, and Unicode format 13 with supported encoding records.
/// Collections, compressed fonts, shaping, outlines and variable-instance adjustments are outside this reader's contract.
/// The input is not retained. All offsets are checked, and lookups return only valid glyph IDs.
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

    /// <summary>Indicates whether each group maps every code point to the same glyph.</summary>
    private readonly bool _constantGroups;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontMetrics"/> class.</summary>
    /// <param name="unitsPerEm">The font design scale.</param>
    /// <param name="advances">The validated glyph advances.</param>
    /// <param name="bearings">The validated glyph bearings.</param>
    /// <param name="bmp">The optional expanded format-4 map.</param>
    /// <param name="groups">The full-repertoire groups.</param>
    /// <param name="symbolMap">Whether the map uses Windows symbol aliases.</param>
    /// <param name="constantGroups">Whether the groups use format-13 constant glyph IDs.</param>
    private OpenTypeFontMetrics(ushort unitsPerEm, ushort[] advances, short[] bearings, ushort[]? bmp, CharacterGroup[] groups, bool symbolMap, bool constantGroups)
    {
        UnitsPerEm = unitsPerEm;
        _advances = advances;
        _bearings = bearings;
        _bmp = bmp;
        _groups = groups;
        _constantGroups = constantGroups;
        UsesSymbolMap = symbolMap;
    }

    /// <summary>Gets the number of design units per em.</summary>
    internal ushort UnitsPerEm { get; }

    /// <summary>Gets the number of glyphs, including the missing glyph.</summary>
    internal int GlyphCount => _advances.Length;

    /// <summary>Gets a value indicating whether the selected map uses Windows symbol aliases.</summary>
    internal bool UsesSymbolMap { get; }

    /// <summary>Gets the Unicode variation sequences of the cmap table, or null when the face has none.</summary>
    internal OpenTypeVariationSelectors? VariationSelectors { get; private set; }

    /// <summary>Parses the supported SFNT tables without retaining caller-owned memory.</summary>
    /// <param name="data">The complete font bytes.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The immutable validated character and metric data.</returns>
    /// <exception cref="InvalidDataException">Required data is absent or malformed.</exception>
    /// <exception cref="NotSupportedException">The container or cmap format is unsupported.</exception>
    internal static OpenTypeFontMetrics Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = ReadDirectory(data, directoryOffset);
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

        if (!tables.TryGetValue(CmapTag, out var cmapRange) || cmapRange.Length < DWordSize)
        {
            return new(unitsPerEm, advances, bearings, null, [], false, false);
        }

        var cmap = SelectCharacterMap(data.Slice(cmapRange.Offset, cmapRange.Length), U32(data, directoryOffset) is TrueTypeSignature or AppleTrueTypeSignature, out var symbolMap, out var codePage);
        var metrics = CreateWithCharacterMap(unitsPerEm, advances, bearings, cmap, glyphCount, symbolMap, codePage);
        metrics.VariationSelectors = OpenTypeVariationSelectors.TryRead(data.Slice(cmapRange.Offset, cmapRange.Length), glyphCount);
        return metrics;
    }

    /// <summary>Reads and bounds-checks the SFNT table directory.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The unique, nonoverlapping table ranges.</returns>
    internal static Dictionary<uint, TableRange> ReadDirectory(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var (count, entriesStart, directoryEnd, minimumTableOffset) = ReadDirectoryLayout(data, directoryOffset);
        var tables = new Dictionary<uint, TableRange>(count);
        for (var entry = entriesStart; entry < directoryEnd; entry += DirectoryEntrySize)
        {
            var table = ReadTableRange(data, entry, minimumTableOffset, directoryOffset, directoryEnd);
            Require(tables.TryAdd(U32(data, entry), table));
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

    /// <summary>Looks up the first matching table without validating unrelated table ranges.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <param name="tag">The requested four-byte table tag.</param>
    /// <returns>The validated range, or null when the table is absent.</returns>
    internal static TableRange? FindTableRange(ReadOnlySpan<byte> data, int directoryOffset, uint tag)
    {
        var (_, entriesStart, directoryEnd, minimumTableOffset) = ReadDirectoryLayout(data, directoryOffset);
        for (var entry = entriesStart; entry < directoryEnd; entry += DirectoryEntrySize)
        {
            if (U32(data, entry) == tag)
            {
                return ReadTableRange(data, entry, minimumTableOffset, directoryOffset, directoryEnd);
            }
        }

        return null;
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

    /// <summary>Maps a character code to its glyph ID, applying symbol aliases where applicable.</summary>
    /// <param name="scalar">The Unicode code point, including surrogates for symbol and format-13 maps.</param>
    /// <returns>The glyph ID, or zero when the code point is invalid or missing.</returns>
    internal ushort MapCharacter(int scalar)
    {
        if ((uint)scalar > 0x10FFFF || (!UsesSymbolMap && !_constantGroups && scalar is >= 0xD800 and <= 0xDFFF))
        {
            return 0;
        }

        var glyph = MapDirectCharacter(scalar);
        return glyph != 0 || !UsesSymbolMap ? glyph : scalar switch
        {
            <= byte.MaxValue => MapDirectCharacter(scalar + SymbolAliasStart),
            >= SymbolAliasStart and <= SymbolAliasStart + byte.MaxValue => MapDirectCharacter(scalar - SymbolAliasStart),
            _ => (ushort)0
        };
    }

    /// <summary>Maps a base character followed by a variation selector to the glyph of the variation sequence.</summary>
    /// <param name="baseCharacter">The Unicode code point of the base character.</param>
    /// <param name="selector">The Unicode code point of the variation selector.</param>
    /// <param name="isDefault">Whether the sequence is a default sequence, which shows the glyph of the base character.</param>
    /// <returns>The glyph ID, or zero when the face does not list the sequence.</returns>
    internal ushort MapVariationSequence(int baseCharacter, int selector, out bool isDefault)
    {
        isDefault = false;
        if (VariationSelectors is not { } selectors || (uint)baseCharacter > 0x10FFFF)
        {
            return 0;
        }

        var glyph = selectors.Find(baseCharacter, selector, out isDefault);
        if (isDefault)
        {
            return MapCharacter(baseCharacter);
        }

        return glyph < GlyphCount ? glyph : (ushort)0;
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

    /// <summary>Selects a supported symbol or Unicode character map.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="isTrueType">Whether the standalone font has a TrueType signature.</param>
    /// <param name="symbolMap">Whether the selected map uses Windows symbol aliases.</param>
    /// <param name="codePage">The .NET code page of the character codes of the selected map, or zero for a Unicode map.</param>
    /// <returns>The selected subtable, limited to its declared size.</returns>
    private static ReadOnlySpan<byte> SelectCharacterMap(ReadOnlySpan<byte> cmap, bool isTrueType, out bool symbolMap, out int codePage)
    {
        codePage = 0;
        Require(U16(cmap, 0) == 0);
        var count = U16(cmap, WordSize);
        var recordsEnd = CmapHeaderSize + (EncodingRecordSize * count);
        Require(recordsEnd <= cmap.Length);
        var directory = ScanCharacterMapDirectory(cmap, recordsEnd);
        symbolMap = isTrueType && directory.SymbolOnly;

        if (isTrueType && directory.HasSymbol && FindPreferredMixedMap(cmap, recordsEnd) is { } mixedMap)
        {
            symbolMap = mixedMap.Rank == MixedMapRank.Symbol;
            var selected = mixedMap.Format == ConstantMapFormat
                ? GetConstantMapSpan(cmap, recordsEnd, mixedMap.Offset)
                : cmap[mixedMap.Offset..];
            return ValidateSelectedCharacterMap(selected);
        }

        if (directory.HasConstant && FindPreferredConstantMap(cmap, recordsEnd) is int constantOffset)
        {
            return ValidateSelectedCharacterMap(GetConstantMapSpan(cmap, recordsEnd, constantOffset));
        }

        var selectedOffset = directory.UnicodeOffset;
        if (symbolMap)
        {
            selectedOffset = (int)U32(cmap, CmapHeaderSize + DWordSize);
        }
        else if (selectedOffset == 0)
        {
            return SelectAlternateCharacterMap(cmap, recordsEnd, out codePage);
        }

        return ValidateSelectedCharacterMap(cmap[selectedOffset..]);
    }

    /// <summary>Validates the directory and records the candidates for character map selection.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <returns>The legacy Unicode selection and the kinds of records present in the directory.</returns>
    private static (int UnicodeOffset, bool SymbolOnly, bool HasSymbol, bool HasConstant) ScanCharacterMapDirectory(ReadOnlySpan<byte> cmap, int recordsEnd)
    {
        var selectedOffset = 0;
        var selectedRank = 0;
        var hasConstantMap = false;
        var hasSymbolRecord = false;
        var symbolOnly = recordsEnd != CmapHeaderSize;
        for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
        {
            var platform = U16(cmap, record);
            var encoding = U16(cmap, record + WordSize);
            var offset = U32(cmap, record + DWordSize);
            Require(offset >= recordsEnd && offset <= cmap.Length - WordSize);
            var isSymbolRecord = (platform, encoding) is (WindowsPlatform, WindowsSymbolEncoding);
            hasSymbolRecord |= isSymbolRecord;
            symbolOnly &= isSymbolRecord;
            var format = U16(cmap, (int)offset);
            hasConstantMap |= (platform, encoding, format) is (UnicodePlatform, UnicodeConstantEncoding, ConstantMapFormat);
            var rank = GetMapRank(platform, encoding, format);
            if (rank > selectedRank)
            {
                selectedRank = rank;
                selectedOffset = (int)offset;
            }
        }

        return (selectedOffset, symbolOnly, hasSymbolRecord, hasConstantMap);
    }

    /// <summary>Finds the first record at the highest rank in a verified symbol directory.</summary>
    /// <param name="cmap">The complete cmap table with validated record offsets.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <returns>The preferred record, or null to keep the existing selection.</returns>
    private static (int Offset, ushort Format, MixedMapRank Rank)? FindPreferredMixedMap(ReadOnlySpan<byte> cmap, int recordsEnd)
    {
        (int Offset, ushort Format, MixedMapRank Rank) preferred = default;
        for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
        {
            var platform = U16(cmap, record);
            var encoding = U16(cmap, record + WordSize);
            var offset = (int)U32(cmap, record + DWordSize);
            var format = U16(cmap, offset);
            var rank = GetMixedMapRank(platform, encoding, format);
            if (rank == MixedMapRank.Unknown)
            {
                return null;
            }

            if (rank > preferred.Rank)
            {
                preferred = (offset, format, rank);
            }
        }

        return preferred;
    }

    /// <summary>Finds a format-13 map only when it is the first full-repertoire record in a supported directory.</summary>
    /// <param name="cmap">The complete cmap table with validated record offsets.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <returns>The preferred format-13 offset, or null to keep the existing selection.</returns>
    private static int? FindPreferredConstantMap(ReadOnlySpan<byte> cmap, int recordsEnd)
    {
        int? constantOffset = null;
        for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
        {
            var platform = U16(cmap, record);
            var encoding = U16(cmap, record + WordSize);
            var offset = (int)U32(cmap, record + DWordSize);
            var format = U16(cmap, offset);
            if (!HasKnownConstantMapPrecedence(platform, encoding, format))
            {
                return null;
            }

            if (constantOffset.HasValue || format == BmpMapFormat)
            {
                continue;
            }

            if (format == FullMapFormat)
            {
                return null;
            }

            constantOffset = offset;
        }

        return constantOffset;
    }

    /// <summary>Bounds a format-13 subtable by the next distinct encoding-record offset.</summary>
    /// <param name="cmap">The complete cmap table with validated record offsets.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <param name="selectedOffset">The start of the selected subtable.</param>
    /// <returns>The selected subtable and any trailing bytes before the next subtable.</returns>
    private static ReadOnlySpan<byte> GetConstantMapSpan(ReadOnlySpan<byte> cmap, int recordsEnd, int selectedOffset)
    {
        var end = cmap.Length;
        for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
        {
            var offset = (int)U32(cmap, record + DWordSize);
            if (offset > selectedOffset && offset < end)
            {
                end = offset;
            }
        }

        return cmap[selectedOffset..end];
    }

    /// <summary>Validates a selected character map and limits it to its declared length.</summary>
    /// <param name="selected">The selected subtable and any trailing table data.</param>
    /// <returns>The selected subtable, limited to its declared size.</returns>
    private static ReadOnlySpan<byte> ValidateSelectedCharacterMap(ReadOnlySpan<byte> selected)
    {
        Require(selected.Length >= WordSize);
        var selectedFormat = U16(selected, 0);
        if (!IsKnownMapFormat(selectedFormat))
        {
            // A subtable in a format without a character-to-glyph meaning (such as format 14) leaves the face without a character map.
            return default;
        }

        var wordLength = selectedFormat is BmpMapFormat or ByteMapFormat or TrimmedMapFormat or HighByteMapFormat;
        Require(selected.Length >= (wordLength ? DWordSize : TwoDWordSize));
        var length = wordLength ? U16(selected, WordSize) : U32(selected, DWordSize);
        Require(length >= GetMapHeaderSize(selectedFormat) && length <= selected.Length);
        return selected[..(int)length];
    }

    /// <summary>Expands disjoint format-4 segments into a bounded BMP map.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <param name="symbolMap">Whether an out-of-range mapping is treated as missing.</param>
    /// <returns>The validated BMP map.</returns>
    private static ushort[] ReadBmp(ReadOnlySpan<byte> cmap, ushort glyphCount, bool symbolMap)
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
            ValidateBmpRange(cmap, count, start, end, rangePosition, rangeOffset);

            for (var scalar = (int)start; scalar <= end; scalar++)
            {
                var glyph = ReadBmpGlyph(cmap, scalar, start, delta, rangePosition, rangeOffset);
                Require(symbolMap || glyph < glyphCount);
                map[scalar] = glyph < glyphCount ? glyph : (ushort)0;
            }

            previousEnd = end;
        }

        Require(previousEnd == 0xFFFF);
        return map;
    }

    /// <summary>Validates the glyph array range for a format-4 segment.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="count">The number of segments.</param>
    /// <param name="start">The first code point in the segment.</param>
    /// <param name="end">The last code point in the segment.</param>
    /// <param name="rangePosition">The byte position of the range offset.</param>
    /// <param name="rangeOffset">The offset to the segment's glyph array, or zero.</param>
    private static void ValidateBmpRange(ReadOnlySpan<byte> cmap, int count, int start, int end, int rangePosition, int rangeOffset)
    {
        if (rangeOffset == 0)
        {
            return;
        }

        var first = rangePosition + rangeOffset;
        var last = first + (WordSize * (end - start));
        Require(first >= SegmentHeaderSize + (SegmentArrayBytes * count) && last <= cmap.Length - WordSize);
    }

    /// <summary>Reads sorted format-12 or format-13 groups with checked Unicode ranges.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <param name="symbolMap">Whether the map uses Windows symbol aliases.</param>
    /// <param name="constantGroups">Whether every code point in a group uses the same glyph ID.</param>
    /// <returns>The validated mapping groups.</returns>
    private static CharacterGroup[] ReadGroups(ReadOnlySpan<byte> cmap, ushort glyphCount, bool symbolMap, bool constantGroups)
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
            Require(symbolMap || constantGroups || (ulong)glyph + end - start < glyphCount);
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

    /// <summary>Validates the selected SFNT directory header and bounds its records.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The record count, directory bounds, and minimum table offset.</returns>
    private static (int Count, int EntriesStart, int DirectoryEnd, int MinimumTableOffset) ReadDirectoryLayout(ReadOnlySpan<byte> data, int directoryOffset)
    {
        Require(directoryOffset >= 0 && directoryOffset <= data.Length - SfntHeaderSize);
        var signature = U32(data, directoryOffset);
        Require(signature is TrueTypeSignature or AppleTrueTypeSignature or OpenTypeCffSignature);

        var count = U16(data, directoryOffset + DWordSize);
        var entriesStart = directoryOffset + SfntHeaderSize;
        var entriesLength = DirectoryEntrySize * count;
        Require(count is > 0 and <= MaximumTableCount && entriesLength <= data.Length - entriesStart);
        var directoryEnd = entriesStart + entriesLength;
        var minimumTableOffset = directoryOffset == 0 ? directoryEnd : ReadCollectionHeader(data, out _);
        Require(directoryOffset == 0 || directoryOffset >= minimumTableOffset);
        return (count, entriesStart, directoryEnd, minimumTableOffset);
    }

    /// <summary>Validates the table range described by a directory record.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="entry">The byte offset of the bounded directory record.</param>
    /// <param name="minimumTableOffset">The first byte after the font or collection header.</param>
    /// <param name="directoryOffset">The first byte of the selected SFNT directory.</param>
    /// <param name="directoryEnd">The first byte after the selected SFNT directory.</param>
    /// <returns>The validated table range.</returns>
    private static TableRange ReadTableRange(ReadOnlySpan<byte> data, int entry, int minimumTableOffset, int directoryOffset, int directoryEnd)
    {
        var offset = U32(data, entry + TableOffsetPosition);
        var length = U32(data, entry + TableLengthPosition);
        Require(IsTableRangeValid(offset, length, minimumTableOffset, directoryOffset, directoryEnd, data.Length));
        return new((int)offset, (int)length);
    }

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

    /// <summary>Looks up an explicit glyph ID for a validated character code.</summary>
    /// <param name="scalar">The Unicode code point.</param>
    /// <returns>The glyph ID, or zero when the mapping is missing or outside the font's glyph range.</returns>
    private ushort MapDirectCharacter(int scalar)
    {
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
                var glyph = _constantGroups ? group.FirstGlyph : (ulong)group.FirstGlyph + ((uint)scalar - group.Start);
                return glyph < (uint)GlyphCount ? (ushort)glyph : (ushort)0;
            }
        }

        return 0;
    }

    /// <summary>Stores a validated table byte range.</summary>
    /// <param name="Offset">The start in the containing font.</param>
    /// <param name="Length">The declared table length.</param>
    internal readonly record struct TableRange(int Offset, int Length);

    /// <summary>Stores a contiguous Unicode mapping.</summary>
    /// <param name="Start">The first character.</param>
    /// <param name="End">The last character.</param>
    /// <param name="FirstGlyph">The glyph corresponding to the first character.</param>
    private readonly record struct CharacterGroup(uint Start, uint End, uint FirstGlyph);
}
