// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads an item variation store of the OpenType font variations: the region list and the delta sets that CFF2, HVAR, VVAR and MVAR share.</summary>
internal sealed class OpenTypeVariationStore
{
    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The size of a delta set index map header of format 0.</summary>
    private const int MapHeaderSize0 = 4;

    /// <summary>The size of a delta set index map header of format 1.</summary>
    private const int MapHeaderSize1 = 6;

    /// <summary>The mask of the inner index bit count of a map entry format.</summary>
    private const int InnerBitsMask = 0x0F;

    /// <summary>The mask of the entry size of a map entry format after the shift.</summary>
    private const int EntrySizeMask = 0x03;

    /// <summary>The shift of the entry size in a map entry format.</summary>
    private const int EntrySizeShift = 4;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The size of the fixed part of the store: format, region list offset and data count.</summary>
    private const int StoreHeaderSize = 8;

    /// <summary>The size of the fixed part of the region list: axis count and region count.</summary>
    private const int RegionListHeaderSize = 4;

    /// <summary>The number of coordinates of a region on one axis: start, peak and end.</summary>
    private const int AxisCoordinateCount = 3;

    /// <summary>The divisor of a 2.14 fixed-point number.</summary>
    private const double FixedDivisor = 16384.0;

    /// <summary>The largest difference of two coordinates that counts as equal.</summary>
    private const double Epsilon = 1e-9;

    /// <summary>The bytes of the store, owned by the instance.</summary>
    private readonly byte[] _bytes;

    /// <summary>The start, peak and end of each axis of each region, region by region.</summary>
    private readonly double[] _regions;

    /// <summary>The item variation data tables.</summary>
    private readonly DataTable[] _tables;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVariationStore"/> class.</summary>
    /// <param name="bytes">The bytes of the store.</param>
    /// <param name="axisCount">The number of axes of the regions.</param>
    /// <param name="regions">The coordinates of the regions.</param>
    /// <param name="tables">The item variation data tables.</param>
    private OpenTypeVariationStore(byte[] bytes, int axisCount, double[] regions, DataTable[] tables)
    {
        _bytes = bytes;
        AxisCount = axisCount;
        _regions = regions;
        _tables = tables;
    }

    /// <summary>Gets the number of axes of the regions.</summary>
    internal int AxisCount { get; }

    /// <summary>Gets the number of regions of the region list.</summary>
    internal int RegionCount => AxisCount == 0 ? 0 : _regions.Length / (AxisCount * AxisCoordinateCount);

    /// <summary>Gets the number of item variation data tables.</summary>
    internal int DataCount => _tables.Length;

    /// <summary>Reads an item variation store.</summary>
    /// <param name="store">The bytes of the store, which start with its format.</param>
    /// <returns>The store, or null when it is malformed.</returns>
    internal static OpenTypeVariationStore? TryRead(ReadOnlySpan<byte> store)
    {
        if (store.Length < StoreHeaderSize || BinaryPrimitives.ReadUInt16BigEndian(store) != 1)
        {
            return null;
        }

        var regionListOffset = BinaryPrimitives.ReadUInt32BigEndian(store[WordSize..]);
        var dataCount = BinaryPrimitives.ReadUInt16BigEndian(store[(WordSize + DWordSize)..]);
        if (regionListOffset > store.Length - RegionListHeaderSize || store.Length < StoreHeaderSize + (DWordSize * dataCount))
        {
            return null;
        }

        var regions = ReadRegions(store[(int)regionListOffset..], out var axisCount);
        if (regions is null)
        {
            return null;
        }

        var tables = new DataTable[dataCount];
        for (var index = 0; index < tables.Length; index++)
        {
            var offset = BinaryPrimitives.ReadUInt32BigEndian(store[(StoreHeaderSize + (DWordSize * index))..]);
            if (!DataTable.TryRead(store, offset, regions.Length / (Math.Max(axisCount, 1) * AxisCoordinateCount), out tables[index]))
            {
                return null;
            }
        }

        return new(store.ToArray(), axisCount, regions, tables);
    }

    /// <summary>Looks up an entry of a delta set index map.</summary>
    /// <param name="map">The bytes of the map and what follows it.</param>
    /// <param name="index">The index of the entry; an index past the last entry uses the last entry.</param>
    /// <param name="outer">The index of the item variation data table.</param>
    /// <param name="inner">The index of the delta set in the table.</param>
    /// <returns>Whether the map is well formed and has the entry.</returns>
    internal static bool TryReadIndexMap(ReadOnlySpan<byte> map, int index, out int outer, out int inner)
    {
        outer = 0;
        inner = 0;
        if (map.Length < MapHeaderSize0)
        {
            return false;
        }

        var wide = map[0] != 0;
        var entryFormat = map[1];
        var entrySize = ((entryFormat >> EntrySizeShift) & EntrySizeMask) + 1;
        var innerBits = (entryFormat & InnerBitsMask) + 1;
        var headerSize = wide ? MapHeaderSize1 : MapHeaderSize0;
        var count = wide ? BinaryPrimitives.ReadUInt32BigEndian(map[WordSize..]) : BinaryPrimitives.ReadUInt16BigEndian(map[WordSize..]);
        if (count == 0 || map.Length < headerSize)
        {
            return false;
        }

        var position = headerSize + ((int)Math.Min((uint)index, count - 1) * entrySize);
        if (position + entrySize > map.Length)
        {
            return false;
        }

        uint entry = 0;
        for (var part = 0; part < entrySize; part++)
        {
            entry = (entry << ByteBits) | map[position + part];
        }

        outer = (int)(entry >> innerBits);
        inner = (int)(entry & ((1U << innerBits) - 1));
        return true;
    }

    /// <summary>Computes the scalar of a coordinate in the range of one axis of a region.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="peak">The peak of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="coordinate">The coordinate.</param>
    /// <returns>The scalar from zero to one.</returns>
    internal static double GetAxisScalar(double start, double peak, double end, double coordinate)
    {
        if (Math.Abs(peak) < Epsilon || start > peak || peak > end || (start < 0 && end > 0))
        {
            return 1;
        }

        if (coordinate < start || coordinate > end)
        {
            return 0;
        }

        if (Math.Abs(coordinate - peak) < Epsilon)
        {
            return 1;
        }

        return coordinate < peak ? (coordinate - start) / (peak - start) : (end - coordinate) / (end - peak);
    }

    /// <summary>Gets the number of regions an item variation data table uses.</summary>
    /// <param name="dataIndex">The index of the table.</param>
    /// <returns>The number of region indices, or zero when the table does not exist.</returns>
    internal int GetDataRegionCount(int dataIndex) => (uint)dataIndex < (uint)_tables.Length ? _tables[dataIndex].RegionIndices.Length : 0;

    /// <summary>Computes the scalar of every region at a point of the design space.</summary>
    /// <param name="coordinates">The normalized coordinates of the point, one for each axis; missing axes count as zero.</param>
    /// <returns>The scalar of each region.</returns>
    internal double[] GetRegionScalars(ReadOnlySpan<double> coordinates)
    {
        var scalars = new double[RegionCount];
        for (var region = 0; region < scalars.Length; region++)
        {
            scalars[region] = GetRegionScalar(region, coordinates);
        }

        return scalars;
    }

    /// <summary>Gets the scalars of the regions of an item variation data table, in the order of its region indices.</summary>
    /// <param name="dataIndex">The index of the table.</param>
    /// <param name="regionScalars">The scalars from <see cref="GetRegionScalars"/>.</param>
    /// <returns>The scalars for the table, or an empty array when the table does not exist.</returns>
    internal double[] GetDataScalars(int dataIndex, double[] regionScalars)
    {
        if ((uint)dataIndex >= (uint)_tables.Length)
        {
            return [];
        }

        var indices = _tables[dataIndex].RegionIndices;
        var scalars = new double[indices.Length];
        for (var index = 0; index < scalars.Length; index++)
        {
            scalars[index] = indices[index] < regionScalars.Length ? regionScalars[indices[index]] : 0;
        }

        return scalars;
    }

    /// <summary>Computes the adjustment of one item.</summary>
    /// <param name="outer">The index of the item variation data table.</param>
    /// <param name="inner">The index of the delta set in the table.</param>
    /// <param name="regionScalars">The scalars from <see cref="GetRegionScalars"/>.</param>
    /// <returns>The adjustment in design units, or zero when the item does not exist.</returns>
    internal double GetDelta(int outer, int inner, double[] regionScalars)
    {
        if ((uint)outer >= (uint)_tables.Length)
        {
            return 0;
        }

        var table = _tables[outer];
        if ((uint)inner >= (uint)table.ItemCount)
        {
            return 0;
        }

        var sum = 0.0;
        var position = table.RowsOffset + (inner * table.RowSize);
        var wordSize = table.LongWords ? DWordSize : WordSize;
        for (var index = 0; index < table.RegionIndices.Length; index++)
        {
            var isWord = index < table.WordCount;
            var size = isWord ? wordSize : wordSize / WordSize;
            var delta = ReadDelta(position, size);
            position += size;
            var region = table.RegionIndices[index];
            if (delta != 0 && region < regionScalars.Length)
            {
                sum += delta * regionScalars[region];
            }
        }

        return sum;
    }

    /// <summary>Reads the region list.</summary>
    /// <param name="list">The bytes of the region list and what follows.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <returns>The start, peak and end of each axis of each region, or null when the list is malformed.</returns>
    private static double[]? ReadRegions(ReadOnlySpan<byte> list, out int axisCount)
    {
        axisCount = BinaryPrimitives.ReadUInt16BigEndian(list);
        var regionCount = BinaryPrimitives.ReadUInt16BigEndian(list[WordSize..]);
        var values = (long)axisCount * regionCount * AxisCoordinateCount;
        if (RegionListHeaderSize + (values * WordSize) > list.Length)
        {
            return null;
        }

        var regions = new double[values];
        for (var index = 0; index < regions.Length; index++)
        {
            regions[index] = BinaryPrimitives.ReadInt16BigEndian(list[(RegionListHeaderSize + (WordSize * index))..]) / FixedDivisor;
        }

        return regions;
    }

    /// <summary>Reads a signed delta.</summary>
    /// <param name="position">The position in the store.</param>
    /// <param name="size">The size of the delta: one, two or four bytes.</param>
    /// <returns>The delta.</returns>
    private int ReadDelta(int position, int size) => size switch
    {
        1 => (sbyte)_bytes[position],
        WordSize => BinaryPrimitives.ReadInt16BigEndian(_bytes.AsSpan(position)),
        _ => BinaryPrimitives.ReadInt32BigEndian(_bytes.AsSpan(position)),
    };

    /// <summary>Computes the scalar of one region.</summary>
    /// <param name="region">The index of the region.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <returns>The scalar from zero to one.</returns>
    private double GetRegionScalar(int region, ReadOnlySpan<double> coordinates)
    {
        var scalar = 1.0;
        for (var axis = 0; axis < AxisCount; axis++)
        {
            var at = ((region * AxisCount) + axis) * AxisCoordinateCount;
            var coordinate = axis < coordinates.Length ? coordinates[axis] : 0;
            scalar *= GetAxisScalar(_regions[at], _regions[at + 1], _regions[at + WordSize], coordinate);
            if (scalar < Epsilon)
            {
                return 0;
            }
        }

        return scalar;
    }

    /// <summary>Describes an item variation data table.</summary>
    /// <param name="ItemCount">The number of delta sets.</param>
    /// <param name="WordCount">The number of deltas of a set that have two bytes (or four bytes with long words).</param>
    /// <param name="LongWords">Whether the large deltas have four bytes and the small ones two.</param>
    /// <param name="RegionIndices">The regions of the deltas of a set.</param>
    /// <param name="RowsOffset">The offset of the first delta set in the store.</param>
    /// <param name="RowSize">The size of a delta set in bytes.</param>
    private readonly record struct DataTable(int ItemCount, int WordCount, bool LongWords, int[] RegionIndices, int RowsOffset, int RowSize)
    {
        /// <summary>The size of the fixed part of an item variation data table: item count, word delta count and region index count.</summary>
        private const int DataHeaderSize = 6;

        /// <summary>The flag of the word delta count that selects 32-bit and 16-bit deltas instead of 16-bit and 8-bit deltas.</summary>
        private const int LongWordsFlag = 0x8000;

        /// <summary>The mask of the word delta count.</summary>
        private const int WordDeltaCountMask = 0x7FFF;

        /// <summary>Reads an item variation data table.</summary>
        /// <param name="store">The bytes of the store.</param>
        /// <param name="offset">The offset of the table.</param>
        /// <param name="regionCount">The number of regions of the store.</param>
        /// <param name="table">The table.</param>
        /// <returns>Whether the table is well formed.</returns>
        internal static bool TryRead(ReadOnlySpan<byte> store, uint offset, int regionCount, out DataTable table)
        {
            table = default;
            if (offset > store.Length - DataHeaderSize)
            {
                return false;
            }

            var data = store[(int)offset..];
            var itemCount = BinaryPrimitives.ReadUInt16BigEndian(data);
            var wordField = BinaryPrimitives.ReadUInt16BigEndian(data[WordSize..]);
            var indexCount = BinaryPrimitives.ReadUInt16BigEndian(data[(DataHeaderSize - WordSize)..]);
            var wordCount = wordField & WordDeltaCountMask;
            var longWords = (wordField & LongWordsFlag) != 0;
            if (wordCount > indexCount || DataHeaderSize + (WordSize * indexCount) > data.Length)
            {
                return false;
            }

            var indices = new int[indexCount];
            for (var index = 0; index < indices.Length; index++)
            {
                indices[index] = BinaryPrimitives.ReadUInt16BigEndian(data[(DataHeaderSize + (WordSize * index))..]);
                if (indices[index] >= regionCount)
                {
                    return false;
                }
            }

            var wordSize = longWords ? DWordSize : WordSize;
            var rowSize = (wordCount * wordSize) + ((indexCount - wordCount) * (wordSize / WordSize));
            var rowsOffset = (int)offset + DataHeaderSize + (WordSize * indexCount);
            if ((long)itemCount * rowSize > data.Length - DataHeaderSize - (WordSize * indexCount))
            {
                return false;
            }

            table = new(itemCount, wordCount, longWords, indices, rowsOffset, rowSize);
            return true;
        }
    }
}
