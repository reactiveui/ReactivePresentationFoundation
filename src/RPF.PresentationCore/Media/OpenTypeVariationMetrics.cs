// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the metrics variations of a variable font: the advance and side bearing deltas of 'HVAR' and 'VVAR' and the font-wide deltas of 'MVAR'.</summary>
internal sealed class OpenTypeVariationMetrics
{
    /// <summary>The HVAR table tag.</summary>
    internal const uint HvarTag = 0x48564152;

    /// <summary>The VVAR table tag.</summary>
    internal const uint VvarTag = 0x56564152;

    /// <summary>The MVAR table tag.</summary>
    internal const uint MvarTag = 0x4D564152;

    /// <summary>The size of the fixed part of an HVAR or VVAR table up to the first mapping offset.</summary>
    private const int MappingHeaderSize = 12;

    /// <summary>The offset of the item variation store offset in an HVAR or VVAR table.</summary>
    private const int StoreOffsetField = 4;

    /// <summary>The offset of the advance mapping offset in an HVAR or VVAR table.</summary>
    private const int AdvanceMappingField = 8;

    /// <summary>The offset of the side bearing mapping offset in an HVAR or VVAR table.</summary>
    private const int BearingMappingField = 12;

    /// <summary>The size of the fixed part of an MVAR table.</summary>
    private const int MvarHeaderSize = 12;

    /// <summary>The offset of the value record size in an MVAR table.</summary>
    private const int MvarRecordSizeField = 6;

    /// <summary>The offset of the value record count in an MVAR table.</summary>
    private const int MvarRecordCountField = 8;

    /// <summary>The offset of the item variation store offset in an MVAR table.</summary>
    private const int MvarStoreField = 10;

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

    /// <summary>The size of an MVAR value record: tag, outer index and inner index.</summary>
    private const int MvarRecordMinimumSize = 8;

    /// <summary>The offset of the outer index in an MVAR value record.</summary>
    private const int MvarOuterField = 4;

    /// <summary>The offset of the inner index in an MVAR value record.</summary>
    private const int MvarInnerField = 6;

    /// <summary>The bytes of the table, owned by the instance.</summary>
    private readonly byte[] _bytes;

    /// <summary>The item variation store.</summary>
    private readonly OpenTypeVariationStore _store;

    /// <summary>The offset of the advance mapping, or zero.</summary>
    private readonly int _advanceMapping;

    /// <summary>The offset of the side bearing mapping, or zero.</summary>
    private readonly int _bearingMapping;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVariationMetrics"/> class.</summary>
    /// <param name="bytes">The bytes of the table.</param>
    /// <param name="store">The item variation store.</param>
    /// <param name="advanceMapping">The offset of the advance mapping.</param>
    /// <param name="bearingMapping">The offset of the side bearing mapping.</param>
    private OpenTypeVariationMetrics(byte[] bytes, OpenTypeVariationStore store, int advanceMapping, int bearingMapping)
    {
        _bytes = bytes;
        _store = store;
        _advanceMapping = advanceMapping;
        _bearingMapping = bearingMapping;
    }

    /// <summary>Gets a value indicating whether the table has a mapping for the side bearings.</summary>
    internal bool HasBearingMapping => _bearingMapping != 0;

    /// <summary>Reads an HVAR or VVAR table.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The metrics variations, or null when the table is malformed.</returns>
    internal static OpenTypeVariationMetrics? TryRead(ReadOnlySpan<byte> table)
    {
        if (table.Length < MappingHeaderSize)
        {
            return null;
        }

        var storeOffset = BinaryPrimitives.ReadUInt32BigEndian(table[StoreOffsetField..]);
        var advance = BinaryPrimitives.ReadUInt32BigEndian(table[AdvanceMappingField..]);
        var bearing = table.Length >= BearingMappingField + sizeof(uint) ? BinaryPrimitives.ReadUInt32BigEndian(table[BearingMappingField..]) : 0;
        if (storeOffset >= table.Length || advance > table.Length || bearing > table.Length)
        {
            return null;
        }

        return OpenTypeVariationStore.TryRead(table[(int)storeOffset..]) is { } store ? new(table.ToArray(), store, (int)advance, (int)bearing) : null;
    }

    /// <summary>Reads the changes of the font-wide values of an MVAR table at an instance.</summary>
    /// <param name="table">The table.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <returns>The change of each value keyed by its tag; empty when the table is absent or malformed.</returns>
    internal static Dictionary<uint, double> ReadFontDeltas(ReadOnlySpan<byte> table, ReadOnlySpan<double> coordinates)
    {
        var result = new Dictionary<uint, double>();
        if (table.Length < MvarHeaderSize)
        {
            return result;
        }

        var size = BinaryPrimitives.ReadUInt16BigEndian(table[MvarRecordSizeField..]);
        var count = BinaryPrimitives.ReadUInt16BigEndian(table[MvarRecordCountField..]);
        var storeOffset = BinaryPrimitives.ReadUInt16BigEndian(table[MvarStoreField..]);
        if (size < MvarRecordMinimumSize || storeOffset == 0 || storeOffset >= table.Length || MvarHeaderSize + ((long)size * count) > table.Length
            || OpenTypeVariationStore.TryRead(table[storeOffset..]) is not { } store)
        {
            return result;
        }

        var scalars = store.GetRegionScalars(coordinates);
        for (var index = 0; index < count; index++)
        {
            var record = table[(MvarHeaderSize + (size * index))..];
            result[BinaryPrimitives.ReadUInt32BigEndian(record)] = store.GetDelta(
                BinaryPrimitives.ReadUInt16BigEndian(record[MvarOuterField..]),
                BinaryPrimitives.ReadUInt16BigEndian(record[MvarInnerField..]),
                scalars);
        }

        return result;
    }

    /// <summary>Computes the region scalars of the store at an instance.</summary>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <returns>The scalar of each region.</returns>
    internal double[] GetScalars(ReadOnlySpan<double> coordinates) => _store.GetRegionScalars(coordinates);

    /// <summary>Gets the change of the advance of a glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="scalars">The region scalars.</param>
    /// <returns>The change in design units.</returns>
    internal double GetAdvanceDelta(int glyph, double[] scalars) => GetDelta(_advanceMapping, glyph, scalars);

    /// <summary>Gets the change of the side bearing of a glyph; the lower side bearing for HVAR and the top side bearing for VVAR.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="scalars">The region scalars.</param>
    /// <returns>The change in design units.</returns>
    internal double GetBearingDelta(int glyph, double[] scalars) => _bearingMapping == 0 ? 0 : GetDelta(_bearingMapping, glyph, scalars);

    /// <summary>Gets a delta through a delta set index map.</summary>
    /// <param name="mapping">The offset of the map, or zero for the identity map.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="scalars">The region scalars.</param>
    /// <returns>The delta.</returns>
    private double GetDelta(int mapping, int glyph, double[] scalars)
    {
        if (mapping == 0)
        {
            return _store.GetDelta(0, glyph, scalars);
        }

        var map = _bytes.AsSpan(mapping);
        if (map.Length < MapHeaderSize0)
        {
            return 0;
        }

        var wide = map[0] != 0;
        var entryFormat = map[1];
        var entrySize = ((entryFormat >> EntrySizeShift) & EntrySizeMask) + 1;
        var innerBits = (entryFormat & InnerBitsMask) + 1;
        var headerSize = wide ? MapHeaderSize1 : MapHeaderSize0;
        var count = wide ? BinaryPrimitives.ReadUInt32BigEndian(map[sizeof(ushort)..]) : BinaryPrimitives.ReadUInt16BigEndian(map[sizeof(ushort)..]);
        if (count == 0 || map.Length < headerSize)
        {
            return 0;
        }

        var index = (int)Math.Min((uint)glyph, count - 1);
        var position = headerSize + (index * entrySize);
        if (position + entrySize > map.Length)
        {
            return 0;
        }

        uint entry = 0;
        for (var part = 0; part < entrySize; part++)
        {
            entry = (entry << ByteBits) | map[position + part];
        }

        return _store.GetDelta((int)(entry >> innerBits), (int)(entry & ((1U << innerBits) - 1)), scalars);
    }
}
