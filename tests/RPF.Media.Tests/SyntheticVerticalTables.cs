// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Builds the vertical metric tables 'vhea', 'vmtx' and 'VVAR', the version 2 'avar' table and the 'cvar' table of small variable fonts.</summary>
internal static class SyntheticVerticalTables
{
    /// <summary>The tag of the 'vhea' table.</summary>
    internal const uint VheaTag = 0x76686561;

    /// <summary>The tag of the 'vmtx' table.</summary>
    internal const uint VmtxTag = 0x766D7478;

    /// <summary>The tag of the 'VVAR' table.</summary>
    internal const uint VvarTag = 0x56564152;

    /// <summary>The tag of the 'cvar' table.</summary>
    internal const uint CvarTag = 0x63766172;

    /// <summary>The size of the 'vhea' table.</summary>
    private const int VheaSize = 36;

    /// <summary>The offset of the ascent in the 'vhea' table.</summary>
    private const int VheaAscentField = 4;

    /// <summary>The offset of the descent in the 'vhea' table.</summary>
    private const int VheaDescentField = 6;

    /// <summary>The offset of the number of long metrics in the 'vhea' table.</summary>
    private const int VheaMetricCountField = 34;

    /// <summary>The version 1.1 of the 'vhea' table.</summary>
    private const uint VheaVersion = 0x00011000;

    /// <summary>The size of a long vertical metric.</summary>
    private const int VerticalMetricSize = 4;

    /// <summary>The size of the header of the 'VVAR' table.</summary>
    private const int VvarHeaderSize = 24;

    /// <summary>The offset of the item variation store offset in the 'VVAR' table.</summary>
    private const int VvarStoreField = 4;

    /// <summary>The offset of the top side bearing mapping offset in the 'VVAR' table.</summary>
    private const int VvarTopMapField = 12;

    /// <summary>The offset of the vertical origin mapping offset in the 'VVAR' table.</summary>
    private const int VvarOriginMapField = 20;

    /// <summary>The entry format of a delta set index map with one byte per entry that is all inner index.</summary>
    private const byte ByteEntryFormat = 0x07;

    /// <summary>The size of the header of a delta set index map of format 0.</summary>
    private const int MapHeaderSize = 4;

    /// <summary>The size of the tail of a version 2 'avar' table.</summary>
    private const int AvarTailSize = 8;

    /// <summary>The offset of the major version of an 'avar' table.</summary>
    private const int AvarMajorField = 1;

    /// <summary>The major version of the 'avar' table with an item variation store.</summary>
    private const byte AvarVersionTwo = 2;

    /// <summary>The 'cvar' tuple index of a tuple with an embedded peak and its own point numbers.</summary>
    private const ushort EmbeddedPeak = 0xA000;

    /// <summary>The F2Dot14 value of one.</summary>
    private const ushort FixedOne = 0x4000;

    /// <summary>The size of the variation data of the tuple of the 'cvar' table.</summary>
    private const ushort CvarDataSize = 3;

    /// <summary>The offset of the serialized data in the 'cvar' table.</summary>
    private const ushort CvarDataOffset = 14;

    /// <summary>The offset of the tuple variation header in the .cvar. table.</summary>
    private const int CvarTupleField = 8;

    /// <summary>The offset of the peak coordinate in the .cvar. table.</summary>
    private const int CvarPeakField = 12;

    /// <summary>The offset of the delta in the serialized data of the .cvar. table: after the point count and the run header.</summary>
    private const int CvarDeltaPosition = 2;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The control value delta of the 'cvar' table.</summary>
    private const byte ControlValueDelta = 5;

    /// <summary>Creates a 'vhea' table.</summary>
    /// <param name="ascent">The vertical typographic ascent.</param>
    /// <param name="descent">The vertical typographic descent.</param>
    /// <param name="metricCount">The number of long vertical metrics.</param>
    /// <returns>The table.</returns>
    internal static byte[] Vhea(int ascent, int descent, int metricCount)
    {
        var vhea = new byte[VheaSize];
        BinaryPrimitives.WriteUInt32BigEndian(vhea, VheaVersion);
        BinaryPrimitives.WriteInt16BigEndian(vhea.AsSpan(VheaAscentField), (short)ascent);
        BinaryPrimitives.WriteInt16BigEndian(vhea.AsSpan(VheaDescentField), (short)descent);
        BinaryPrimitives.WriteUInt16BigEndian(vhea.AsSpan(VheaMetricCountField), (ushort)metricCount);
        return vhea;
    }

    /// <summary>Creates a 'vmtx' table with a long metric for every glyph.</summary>
    /// <param name="metrics">The advance height and the top side bearing of each glyph.</param>
    /// <returns>The table.</returns>
    internal static byte[] Vmtx(params (int Advance, int Top)[] metrics)
    {
        var vmtx = new byte[metrics.Length * VerticalMetricSize];
        for (var index = 0; index < metrics.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(vmtx.AsSpan(index * VerticalMetricSize), (ushort)metrics[index].Advance);
            BinaryPrimitives.WriteInt16BigEndian(vmtx.AsSpan((index * VerticalMetricSize) + sizeof(ushort)), (short)metrics[index].Top);
        }

        return vmtx;
    }

    /// <summary>Creates a 'VVAR' table of one axis whose item variation store holds one item per row.</summary>
    /// <param name="regions">The regions of the axis.</param>
    /// <param name="rows">The delta of each item in each region; item n is the advance height delta of glyph n.</param>
    /// <param name="topItems">The item of the top side bearing delta of each glyph, or null for no top side bearing mapping.</param>
    /// <param name="originItems">The item of the vertical origin delta of each glyph, or null for no vertical origin mapping.</param>
    /// <returns>The table.</returns>
    internal static byte[] Vvar((double Start, double Peak, double End)[] regions, int[][] rows, int[]? topItems, int[]? originItems)
    {
        var store = SyntheticVariations.ItemStore(regions, rows);
        var header = new byte[VvarHeaderSize];
        header[1] = 1;
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(VvarStoreField), VvarHeaderSize);
        var next = VvarHeaderSize + store.Length;
        var tail = new List<byte>();
        next = AddMap(tail, header, VvarTopMapField, topItems, next);
        _ = AddMap(tail, header, VvarOriginMapField, originItems, next);
        return [.. header, .. store, .. tail];
    }

    /// <summary>Creates a version 2 'avar' table whose item variation store holds one item with one delta per region.</summary>
    /// <param name="maps">The segment map of each axis.</param>
    /// <param name="regions">The regions of the axis.</param>
    /// <param name="delta">The delta of the item in the first region, in 1/16384 units of the normalized coordinate.</param>
    /// <returns>The table.</returns>
    internal static byte[] Avar2((double From, double To)[][] maps, (double Start, double Peak, double End)[] regions, int delta)
    {
        var segments = SyntheticVariations.Avar(maps);
        segments[AvarMajorField] = AvarVersionTwo;
        var tail = new byte[AvarTailSize];
        BinaryPrimitives.WriteUInt32BigEndian(tail.AsSpan(sizeof(uint)), (uint)(segments.Length + AvarTailSize));
        var row = new int[regions.Length];
        row[0] = delta;
        return [.. segments, .. tail, .. SyntheticVariations.ItemStore(regions, [row])];
    }

    /// <summary>Creates a 'cvar' table of one tuple with one control value delta.</summary>
    /// <returns>The table.</returns>
    internal static byte[] Cvar()
    {
        var cvar = new byte[CvarDataOffset + CvarDataSize];
        cvar[1] = 1;
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(sizeof(uint)), 1);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(sizeof(uint) + sizeof(ushort)), CvarDataOffset);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(CvarTupleField), CvarDataSize);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(CvarTupleField + sizeof(ushort)), EmbeddedPeak);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(CvarPeakField), FixedOne);
        cvar[CvarDataOffset + CvarDeltaPosition] = ControlValueDelta;
        return cvar;
    }

    /// <summary>Appends a delta set index map to a table and writes its offset into the header.</summary>
    /// <param name="tail">The bytes after the store.</param>
    /// <param name="header">The header.</param>
    /// <param name="field">The offset of the map offset in the header.</param>
    /// <param name="items">The inner index of each glyph, or null for no map.</param>
    /// <param name="position">The offset the map starts at.</param>
    /// <returns>The offset after the map.</returns>
    private static int AddMap(List<byte> tail, byte[] header, int field, int[]? items, int position)
    {
        if (items is null)
        {
            return position;
        }

        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(field), (uint)position);
        tail.AddRange([0, ByteEntryFormat, (byte)(items.Length >> ByteBits), (byte)items.Length]);
        foreach (var item in items)
        {
            tail.Add((byte)item);
        }

        return position + MapHeaderSize + items.Length;
    }
}
