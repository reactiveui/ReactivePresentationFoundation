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

    /// <summary>The offset of the vertical origin mapping offset in a VVAR table.</summary>
    private const int VerticalOriginMappingField = 20;

    /// <summary>The size of the fixed part of an MVAR table.</summary>
    private const int MvarHeaderSize = 12;

    /// <summary>The offset of the value record size in an MVAR table.</summary>
    private const int MvarRecordSizeField = 6;

    /// <summary>The offset of the value record count in an MVAR table.</summary>
    private const int MvarRecordCountField = 8;

    /// <summary>The offset of the item variation store offset in an MVAR table.</summary>
    private const int MvarStoreField = 10;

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

    /// <summary>The offset of the vertical origin mapping, or zero.</summary>
    private readonly int _verticalOriginMapping;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVariationMetrics"/> class.</summary>
    /// <param name="bytes">The bytes of the table.</param>
    /// <param name="store">The item variation store.</param>
    /// <param name="advanceMapping">The offset of the advance mapping.</param>
    /// <param name="bearingMapping">The offset of the side bearing mapping.</param>
    /// <param name="verticalOriginMapping">The offset of the vertical origin mapping.</param>
    private OpenTypeVariationMetrics(byte[] bytes, OpenTypeVariationStore store, int advanceMapping, int bearingMapping, int verticalOriginMapping)
    {
        _bytes = bytes;
        _store = store;
        _advanceMapping = advanceMapping;
        _bearingMapping = bearingMapping;
        _verticalOriginMapping = verticalOriginMapping;
    }

    /// <summary>Gets a value indicating whether the table has a mapping for the side bearings.</summary>
    internal bool HasBearingMapping => _bearingMapping != 0;

    /// <summary>Gets a value indicating whether the table has a mapping for the vertical origins.</summary>
    internal bool HasVerticalOriginMapping => _verticalOriginMapping != 0;

    /// <summary>Reads an HVAR or VVAR table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="vertical">Whether the table is a VVAR table, which has a vertical origin mapping; an HVAR table has the item variation store where that offset lies.</param>
    /// <returns>The metrics variations, or null when the table is malformed.</returns>
    internal static OpenTypeVariationMetrics? TryRead(ReadOnlySpan<byte> table, bool vertical)
    {
        if (table.Length < MappingHeaderSize)
        {
            return null;
        }

        var storeOffset = BinaryPrimitives.ReadUInt32BigEndian(table[StoreOffsetField..]);
        var advance = BinaryPrimitives.ReadUInt32BigEndian(table[AdvanceMappingField..]);
        var bearing = table.Length >= BearingMappingField + sizeof(uint) ? BinaryPrimitives.ReadUInt32BigEndian(table[BearingMappingField..]) : 0;
        var origin = vertical && table.Length >= VerticalOriginMappingField + sizeof(uint) ? BinaryPrimitives.ReadUInt32BigEndian(table[VerticalOriginMappingField..]) : 0;
        if (storeOffset >= table.Length || advance > table.Length || bearing > table.Length || origin > table.Length)
        {
            return null;
        }

        return OpenTypeVariationStore.TryRead(table[(int)storeOffset..]) is { } store ? new(table.ToArray(), store, (int)advance, (int)bearing, (int)origin) : null;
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

    /// <summary>Gets the change of the vertical origin of a glyph; the table must have a vertical origin mapping.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="scalars">The region scalars.</param>
    /// <returns>The change in design units, or zero without a mapping.</returns>
    internal double GetVerticalOriginDelta(int glyph, double[] scalars) => _verticalOriginMapping == 0 ? 0 : GetDelta(_verticalOriginMapping, glyph, scalars);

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

        return OpenTypeVariationStore.TryReadIndexMap(_bytes.AsSpan(mapping), glyph, out var outer, out var inner) ? _store.GetDelta(outer, inner, scalars) : 0;
    }
}
