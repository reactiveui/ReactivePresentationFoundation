// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the CFF2 table of an OpenType font at its default instance.</summary>
/// <remarks>
/// Layout and operators follow the OpenType specification of the CFF2 table: the five-byte header, the Top DICT with the
/// CharStrings, variation store, Font DICT array, Font DICT select and font matrix entries, 32-bit INDEX counts, Font DICT
/// select formats 0, 3 and 4, charstrings without widths and with the vsindex and blend operators, and Private DICTs with
/// local subroutines and a variation index. Every blend yields its default values, because the weight of each delta at the
/// default instance is zero. The advance of a glyph is the one of the hmtx table.
/// </remarks>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>The length of the CFF2 header.</summary>
    private const int Cff2HeaderSize = 5;

    /// <summary>The offset of the Top DICT length in the CFF2 header.</summary>
    private const int Cff2TopLengthOffset = 3;

    /// <summary>The offset of the header size in the CFF2 header.</summary>
    private const int Cff2HeaderSizeOffset = 2;

    /// <summary>The offset of the item variation data count in an item variation store.</summary>
    private const int StoreDataCountOffset = 6;

    /// <summary>The offset of the first item variation data offset in an item variation store.</summary>
    private const int StoreDataOffsetsOffset = 8;

    /// <summary>The offset of the region index count in an item variation data table.</summary>
    private const int RegionIndexCountOffset = 4;

    /// <summary>The length of a range in an FDSelect format 3 table.</summary>
    private const int Range3Size = 3;

    /// <summary>The length of a range in an FDSelect format 4 table.</summary>
    private const int Range4Size = 6;

    /// <summary>The number of table offsets a CFF2 Top DICT holds.</summary>
    private const int Cff2OffsetEntries = 4;

    /// <summary>The slot of the CharStrings offset.</summary>
    private const int CharStringsSlot = 0;

    /// <summary>The slot of the variation store offset.</summary>
    private const int StoreSlot = 1;

    /// <summary>The slot of the Font DICT array offset.</summary>
    private const int FontDictionariesSlot = 2;

    /// <summary>The slot of the Font DICT select offset.</summary>
    private const int SelectSlot = 3;

    /// <summary>The major version of a CFF2 table.</summary>
    private const int Cff2MajorVersion = 2;

    /// <summary>The FDSelect format with a Font DICT index for every glyph.</summary>
    private const int FontDictionarySelectGlyphs = 0;

    /// <summary>The FDSelect format with 16-bit ranges.</summary>
    private const int FontDictionarySelectRanges = 3;

    /// <summary>The FDSelect format with 32-bit ranges, available only in CFF2.</summary>
    private const int FontDictionarySelectWideRanges = 4;

    /// <summary>Gets the scalars of the active regions of an item variation data table at the instance.</summary>
    /// <param name="index">The item variation data index.</param>
    /// <returns>The scalars, or an empty array at the default instance.</returns>
    internal double[] GetBlendScalars(int index) => (uint)index < (uint)_blendScalars.Length ? _blendScalars[index] : [];

    /// <summary>Gets the number of active regions of an item variation data table of the variation store.</summary>
    /// <param name="index">The item variation data index.</param>
    /// <param name="count">The number of regions the table activates.</param>
    /// <returns>Whether the font has such a table.</returns>
    internal bool TryGetRegionCount(int index, out int count)
    {
        count = 0;
        if ((uint)index >= (uint)_regionCounts.Length)
        {
            return false;
        }

        count = _regionCounts[index];
        return true;
    }

    /// <summary>Parses a CFF2 table.</summary>
    /// <param name="data">The immutable CFF2 table.</param>
    /// <param name="metrics">The validated SFNT metrics.</param>
    /// <param name="variation">The normalized coordinates of the instance, or null for the default instance.</param>
    /// <returns>The validated CFF2 snapshot.</returns>
    private static OpenTypeCffFont ParseCff2(ReadOnlyMemory<byte> data, OpenTypeFontMetrics metrics, double[]? variation)
    {
        var bytes = data.Span;
        Require(bytes.Length >= Cff2HeaderSize && bytes[0] == Cff2MajorVersion, "Invalid CFF2 header.");
        var headerSize = bytes[Cff2HeaderSizeOffset];
        var topLength = BinaryPrimitives.ReadUInt16BigEndian(bytes[Cff2TopLengthOffset..]);
        Require(headerSize >= Cff2HeaderSize && headerSize + topLength <= bytes.Length, "Invalid CFF2 header size.");
        var top = ReadCff2TopDict(bytes.Slice(headerSize, topLength), bytes.Length);
        var offset = headerSize + topLength;
        var globalSubroutines = Index.Read(bytes, ref offset, wideCount: true);
        var charStringsOffset = top.CharStrings;
        var charStrings = Index.Read(bytes, ref charStringsOffset, wideCount: true);
        Require(charStrings.Count == metrics.GlyphCount, "CFF2 CharStrings count differs from maxp.");
        var fontDictionaryOffset = top.FontDictionaries;
        var fontDictionaries = Index.Read(bytes, ref fontDictionaryOffset, wideCount: true);
        Require(fontDictionaries.Count > 0 && fontDictionaries.Count <= ushort.MaxValue, "Invalid CFF2 Font DICT count.");
        var selection = top.SelectOffset == 0
            ? new ushort[metrics.GlyphCount]
            : ReadCff2FontDictionarySelect(bytes[top.SelectOffset..], metrics.GlyphCount, fontDictionaries.Count);
        var dictionaries = new GlyphDictionary[fontDictionaries.Count];
        for (var i = 0; i < dictionaries.Length; i++)
        {
            dictionaries[i] = ReadCff2FontDictionary(bytes, fontDictionaries.Get(bytes, i), top.Matrix, metrics.UnitsPerEm);
        }

        var regionCounts = top.StoreOffset == 0 ? [] : ReadRegionCounts(bytes, top.StoreOffset);
        var blendScalars = variation is null || top.StoreOffset == 0 ? null : ReadBlendScalars(bytes, top.StoreOffset, variation);
        return new(data, (charStrings, globalSubroutines), default, metrics.UnitsPerEm, default, new(selection, dictionaries), new(regionCounts, blendScalars ?? []));
    }

    /// <summary>Reads the entries of a CFF2 Top DICT.</summary>
    /// <param name="data">The Top DICT bytes.</param>
    /// <param name="tableLength">The length of the CFF2 table.</param>
    /// <returns>The offsets of the subtables and the explicit font matrix.</returns>
    private static (int CharStrings, int StoreOffset, int FontDictionaries, int SelectOffset, EmMatrix? Matrix) ReadCff2TopDict(ReadOnlySpan<byte> data, int tableLength)
    {
        Span<double> operands = stackalloc double[MaximumCff2Operands];
        var reader = new DictReader(data);
        Span<int> offsets = stackalloc int[Cff2OffsetEntries];
        EmMatrix? matrix = null;
        while (reader.TryRead(operands, out var operation, out var count))
        {
            if (operation == DictOperator.FontMatrix)
            {
                matrix = ReadEmMatrix(operands[..count]);
                continue;
            }

            var slot = GetCff2OffsetSlot(operation);
            if (slot < 0)
            {
                // Operators this reader has no use for are ignored.
                continue;
            }

            Require(count == 1, "Invalid CFF2 Top DICT offset entry.");
            offsets[slot] = ReadOffset(operands[0], Cff2HeaderSize, tableLength - 1);
        }

        Require(offsets[CharStringsSlot] != 0 && offsets[FontDictionariesSlot] != 0, "Missing CFF2 CharStrings or FDArray offset.");
        return (offsets[CharStringsSlot], offsets[StoreSlot], offsets[FontDictionariesSlot], offsets[SelectSlot], matrix);
    }

    /// <summary>Finds the slot of a Top DICT operator that holds a table offset.</summary>
    /// <param name="operation">The Top DICT operator.</param>
    /// <returns>The slot, or minus one for any other operator.</returns>
    private static int GetCff2OffsetSlot(DictOperator operation) => operation switch
    {
        DictOperator.CharStrings => CharStringsSlot,
        DictOperator.VariationStore => StoreSlot,
        DictOperator.FontDictionaryArray => FontDictionariesSlot,
        DictOperator.FontDictionarySelect => SelectSlot,
        _ => -1,
    };

    /// <summary>Reads one CFF2 Font DICT and the Private DICT and local subroutines it names.</summary>
    /// <param name="table">The CFF2 table.</param>
    /// <param name="fontDictionary">The Font DICT bytes.</param>
    /// <param name="topMatrix">The explicit Top DICT font matrix, when present.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <returns>The glyph settings of the Font DICT.</returns>
    private static GlyphDictionary ReadCff2FontDictionary(ReadOnlySpan<byte> table, ReadOnlySpan<byte> fontDictionary, EmMatrix? topMatrix, ushort unitsPerEm)
    {
        Span<double> operands = stackalloc double[MaximumCff2Operands];
        var reader = new DictReader(fontDictionary);
        (int Offset, int Length) range = default;
        EmMatrix? matrix = null;
        while (reader.TryRead(operands, out var operation, out var count))
        {
            if (operation == DictOperator.Private)
            {
                range = ReadPrivateRange(operands[..count], Cff2HeaderSize, table.Length);
            }
            else if (operation == DictOperator.FontMatrix)
            {
                matrix = ReadEmMatrix(operands[..count]);
            }
        }

        var localSubroutines = default(Index);
        var variationIndex = 0;
        if (range.Offset != 0)
        {
            var (subroutines, vsindex) = ReadCff2Private(table.Slice(range.Offset, range.Length));
            variationIndex = vsindex;
            if (subroutines is int relative)
            {
                Require(relative <= table.Length - range.Offset, "Invalid CFF2 local subroutine offset.");
                var local = range.Offset + relative;
                localSubroutines = Index.Read(table, ref local, wideCount: true);
            }
        }

        var design = ResolveDesign(topMatrix, matrix, unitsPerEm, omittedIsDesignUnits: false);
        return new(localSubroutines, new(0, 0, null, 0, variationIndex), design.Scale, design.Matrix);
    }

    /// <summary>Reads the local subroutine offset and variation index of a CFF2 Private DICT.</summary>
    /// <param name="data">The Private DICT bytes.</param>
    /// <returns>The offset of the local subroutines relative to the Private DICT, when present, and the variation index.</returns>
    private static (int? Subroutines, int VariationIndex) ReadCff2Private(ReadOnlySpan<byte> data)
    {
        Span<double> operands = stackalloc double[MaximumCff2Operands];
        var reader = new DictReader(data);
        int? subroutines = null;
        var variationIndex = 0;
        while (reader.TryRead(operands, out var operation, out var count))
        {
            if (operation == DictOperator.Subroutines && count == 1)
            {
                subroutines = ReadOffset(operands[0], 0, int.MaxValue);
            }
            else if (operation == DictOperator.VariationIndex && count == 1)
            {
                variationIndex = ReadOffset(operands[0], 0, ushort.MaxValue);
            }
        }

        return (subroutines, variationIndex);
    }

    /// <summary>Reads the number of regions each item variation data table of a CFF2 variation store activates.</summary>
    /// <param name="table">The CFF2 table.</param>
    /// <param name="offset">The offset of the variation store.</param>
    /// <returns>The region count of each item variation data table.</returns>
    private static int[] ReadRegionCounts(ReadOnlySpan<byte> table, int offset)
    {
        Require(table.Length - offset >= sizeof(ushort), "Truncated CFF2 variation store.");
        var length = BinaryPrimitives.ReadUInt16BigEndian(table[offset..]);
        Require(length <= table.Length - offset - sizeof(ushort), "Invalid CFF2 variation store length.");
        var store = table.Slice(offset + sizeof(ushort), length);
        Require(store.Length >= StoreDataOffsetsOffset, "Truncated CFF2 item variation store.");
        var count = BinaryPrimitives.ReadUInt16BigEndian(store[StoreDataCountOffset..]);
        Require(store.Length >= StoreDataOffsetsOffset + (count * sizeof(uint)), "Truncated CFF2 item variation data offsets.");
        var counts = new int[count];
        for (var i = 0; i < counts.Length; i++)
        {
            var dataOffset = BinaryPrimitives.ReadUInt32BigEndian(store[(StoreDataOffsetsOffset + (i * sizeof(uint)))..]);
            Require(dataOffset <= (uint)store.Length - RegionIndexCountOffset - sizeof(ushort), "Invalid CFF2 item variation data offset.");
            counts[i] = BinaryPrimitives.ReadUInt16BigEndian(store[((int)dataOffset + RegionIndexCountOffset)..]);
        }

        return counts;
    }

    /// <summary>Computes the scalar of each active region of each item variation data table of a CFF2 variation store at an instance.</summary>
    /// <param name="table">The CFF2 table.</param>
    /// <param name="offset">The offset of the variation store.</param>
    /// <param name="variation">The normalized coordinates of the instance.</param>
    /// <returns>The scalars of each item variation data table, empty when the store is malformed.</returns>
    private static double[][] ReadBlendScalars(ReadOnlySpan<byte> table, int offset, double[] variation)
    {
        var length = BinaryPrimitives.ReadUInt16BigEndian(table[offset..]);
        if (OpenTypeVariationStore.TryRead(table.Slice(offset + sizeof(ushort), length)) is not { } store)
        {
            return [];
        }

        var regions = store.GetRegionScalars(variation);
        var result = new double[store.DataCount][];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = store.GetDataScalars(index, regions);
        }

        return result;
    }

    /// <summary>Reads one Font DICT index per glyph from an FDSelect table of format 0, 3 or 4.</summary>
    /// <param name="data">The CFF2 bytes starting at FDSelect.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="dictionaryCount">The number of Font DICTs.</param>
    /// <returns>The Font DICT index of each glyph.</returns>
    private static ushort[] ReadCff2FontDictionarySelect(ReadOnlySpan<byte> data, int glyphCount, int dictionaryCount)
    {
        Require(!data.IsEmpty, "Truncated CFF2 FDSelect.");
        var format = data[0];
        data = data[1..];
        var selection = new ushort[glyphCount];
        if (format == FontDictionarySelectGlyphs)
        {
            Require(data.Length >= glyphCount, "Truncated CFF2 FDSelect.");
            for (var i = 0; i < selection.Length; i++)
            {
                selection[i] = data[i];
            }
        }
        else if (format is FontDictionarySelectRanges or FontDictionarySelectWideRanges)
        {
            ReadCff2FontDictionaryRanges(data, selection, wide: format == FontDictionarySelectWideRanges);
        }
        else
        {
            throw new InvalidDataException("A CFF2 FDSelect has format 0, 3 or 4.");
        }

        foreach (var dictionary in selection)
        {
            Require(dictionary < dictionaryCount, "Invalid CFF2 FDSelect dictionary index.");
        }

        return selection;
    }

    /// <summary>Expands the ranges of an FDSelect table of format 3 or 4.</summary>
    /// <param name="data">The bytes following the format byte.</param>
    /// <param name="selection">The array that receives the Font DICT index of each glyph.</param>
    /// <param name="wide">Whether the table has format 4 with 32-bit counts and glyph indices.</param>
    private static void ReadCff2FontDictionaryRanges(ReadOnlySpan<byte> data, ushort[] selection, bool wide)
    {
        var countSize = wide ? sizeof(uint) : sizeof(ushort);
        var rangeSize = wide ? Range4Size : Range3Size;
        Require(data.Length >= countSize, "Truncated CFF2 FDSelect ranges.");
        var rangeCount = ReadCff2Number(data, wide);
        Require(rangeCount != 0 && ((ulong)rangeCount * (ulong)rangeSize) + (ulong)countSize + (ulong)countSize <= (ulong)data.Length, "Truncated CFF2 FDSelect ranges.");
        data = data[countSize..];
        var previous = 0U;
        for (var i = 0; i < rangeCount; i++)
        {
            var record = data[(i * rangeSize)..];
            var start = ReadCff2Number(record, wide);
            var dictionary = wide ? BinaryPrimitives.ReadUInt16BigEndian(record[sizeof(uint)..]) : record[sizeof(ushort)];
            Require(i == 0 ? start == 0 : start > previous, "Invalid CFF2 FDSelect range start.");
            var end = ReadCff2Number(data[((i + 1) * rangeSize)..], wide);
            Require(end > start && end <= selection.Length, "Invalid CFF2 FDSelect range end.");
            selection.AsSpan((int)start, (int)(end - start)).Fill(dictionary);
            previous = start;
        }
    }

    /// <summary>Reads a 16-bit or 32-bit big-endian number.</summary>
    /// <param name="data">The bytes that start with the number.</param>
    /// <param name="wide">Whether the number has 32 bits.</param>
    /// <returns>The number.</returns>
    private static uint ReadCff2Number(ReadOnlySpan<byte> data, bool wide) =>
        wide ? BinaryPrimitives.ReadUInt32BigEndian(data) : BinaryPrimitives.ReadUInt16BigEndian(data);
}
