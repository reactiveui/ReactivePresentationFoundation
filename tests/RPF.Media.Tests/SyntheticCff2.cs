// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;

namespace RPF.Media.Tests;

/// <summary>Builds small OpenType fonts with a CFF2 table.</summary>
internal static class SyntheticCff2
{
    /// <summary>The Type 2 operator rmoveto.</summary>
    internal const byte RelativeMove = 21;

    /// <summary>The Type 2 operator rlineto.</summary>
    internal const byte RelativeLine = 5;

    /// <summary>The CFF2 operator vsindex.</summary>
    internal const byte VariationIndex = 15;

    /// <summary>The CFF2 operator blend.</summary>
    internal const byte Blend = 16;

    /// <summary>The Type 2 operator callsubr.</summary>
    internal const byte CallSubroutine = 10;

    /// <summary>The Top DICT operator of the CharStrings offset.</summary>
    private const byte CharStringsOperator = 17;

    /// <summary>The Top DICT operator of the variation store offset.</summary>
    private const byte VariationStoreOperator = 24;

    /// <summary>The DICT operator that gives the Private DICT size and offset.</summary>
    private const byte PrivateOperator = 18;

    /// <summary>The Private DICT operator of the local subroutines.</summary>
    private const byte SubroutinesOperator = 19;

    /// <summary>The Private DICT operator of the variation index.</summary>
    private const byte VariationIndexOperator = 22;

    /// <summary>The escape byte of two-byte DICT operators.</summary>
    private const byte Escape = 12;

    /// <summary>The second byte of the FDArray operator.</summary>
    private const byte FontDictionaryArraySecond = 36;

    /// <summary>The second byte of the FDSelect operator.</summary>
    private const byte FontDictionarySelectSecond = 37;

    /// <summary>The second byte of the FontMatrix operator.</summary>
    private const byte FontMatrixSecond = 7;

    /// <summary>The CFF2 major version.</summary>
    private const byte MajorVersion = 2;

    /// <summary>The length of the CFF2 header.</summary>
    private const int HeaderSize = 5;

    /// <summary>The size of a five-byte DICT integer.</summary>
    private const int IntegerSize = 5;

    /// <summary>The DICT token of a 32-bit integer.</summary>
    private const byte LongToken = 29;

    /// <summary>The DICT token of a real number.</summary>
    private const byte RealToken = 30;

    /// <summary>The DICT encoding of the number zero.</summary>
    private const byte Zero = 139;

    /// <summary>The Type 2 token of a 16-bit integer.</summary>
    private const byte ShortToken = 28;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The size of an INDEX offset.</summary>
    private const int OffsetSize = 4;

    /// <summary>The nibble that ends a real number.</summary>
    private const int EndNibble = 15;

    /// <summary>The nibble of a decimal point.</summary>
    private const int PointNibble = 10;

    /// <summary>The number of bits of a nibble.</summary>
    private const int NibbleBits = 4;

    /// <summary>The length of a DICT entry with an integer operand and a one-byte operator.</summary>
    private const int OneByteEntry = IntegerSize + 1;

    /// <summary>The length of a DICT entry with an integer operand and a two-byte operator.</summary>
    private const int TwoByteEntry = IntegerSize + 1 + 1;

    /// <summary>The number of nibbles of a byte.</summary>
    private const int NibblesPerByte = 2;

    /// <summary>The size of an encoded real number matrix entry with its two zero operands.</summary>
    private const int MatrixLength = 18;

    /// <summary>The number of ranges of the FDSelect table of the tests.</summary>
    private const int SelectRanges = 3;

    /// <summary>The size of an FDSelect format 4 range.</summary>
    private const int SelectRangeSize = 6;

    /// <summary>The format of the FDSelect table of the tests.</summary>
    private const byte SelectFormat = 4;

    /// <summary>The size of the fixed part of a variation data table.</summary>
    private const int VariationDataSize = 6;

    /// <summary>The size of the fixed part of an item variation store.</summary>
    private const int StoreHeaderSize = 8;

    /// <summary>The offset of the region list offset in an item variation store.</summary>
    private const int StoreRegionListOffset = 2;

    /// <summary>The size of a region index.</summary>
    private const int RegionIndexSize = 2;

    /// <summary>Creates a font with a CFF2 table.</summary>
    /// <param name="spec">The parts of the table.</param>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <param name="advances">The advance width of every glyph.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] CreateFont(Spec spec, int unitsPerEm, params int[] advances) =>
        CreateFont(BuildTable(spec), unitsPerEm, advances);

    /// <summary>Creates a font around a CFF2 table.</summary>
    /// <param name="table">The CFF2 table.</param>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <param name="advances">The advance width of every glyph.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] CreateFont(byte[] table, int unitsPerEm, params int[] advances)
    {
        const int ascent = 800;
        const int descent = -200;
        return SyntheticSfnt.Build(
            SyntheticSfnt.PostScriptVersion,
            [
                (SyntheticSfnt.HeadTag, SyntheticSfnt.Head(unitsPerEm)),
                (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(ascent, descent, advances.Length)),
                (SyntheticSfnt.MaxpTag, SyntheticSfnt.Maxp(advances.Length)),
                (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(advances)),
                (SyntheticSfnt.Cff2Tag, table),
            ]);
    }

    /// <summary>Concatenates the encoded numbers and operators of a charstring.</summary>
    /// <param name="parts">Numbers as integers, and operators as bytes.</param>
    /// <returns>The charstring.</returns>
    internal static byte[] CharString(params object[] parts)
    {
        var bytes = new List<byte>();
        foreach (var part in parts)
        {
            if (part is byte operation)
            {
                bytes.Add(operation);
            }
            else
            {
                var value = (int)part;
                bytes.AddRange([ShortToken, (byte)(value >> ByteBits), (byte)value]);
            }
        }

        return [.. bytes];
    }

    /// <summary>Builds a CFF2 table.</summary>
    /// <param name="spec">The parts of the table.</param>
    /// <returns>The table.</returns>
    internal static byte[] BuildTable(Spec spec)
    {
        var topLength = OneByteEntry + TwoByteEntry + (spec.SecondDictionary ? TwoByteEntry : 0)
            + (spec.RegionCounts is null ? 0 : OneByteEntry) + (spec.FontMatrix == 0 ? 0 : MatrixLength);
        var globalSubroutines = Index([]);
        var charStrings = Index(spec.CharStrings);
        var private0 = BuildPrivate(spec.LocalSubroutines is not null, spec.VariationIndex);
        var private1 = BuildPrivate(false, 0);
        var locals = spec.LocalSubroutines is null ? [] : Index(spec.LocalSubroutines);
        var select = spec.SecondDictionary ? BuildSelect(spec.CharStrings.Length) : [];
        var store = spec.RegionCounts is null ? [] : BuildStore(spec.RegionCounts, spec.Regions);
        var charStringsOffset = HeaderSize + topLength + globalSubroutines.Length;
        var selectOffset = charStringsOffset + charStrings.Length;
        var storeOffset = selectOffset + select.Length;
        var private0Offset = storeOffset + store.Length;
        var private1Offset = private0Offset + private0.Length + locals.Length;
        var fontDictionaryOffset = private1Offset + private1.Length;
        var fontDictionaries = new List<byte[]> { FontDictionary(private0.Length, private0Offset) };
        if (spec.SecondDictionary)
        {
            fontDictionaries.Add(FontDictionary(private1.Length, private1Offset));
        }

        var top = BuildTop(spec, (charStringsOffset, fontDictionaryOffset, selectOffset, storeOffset));
        if (top.Length != topLength)
        {
            throw new InvalidOperationException("The Top DICT length is wrong.");
        }

        var table = new List<byte> { MajorVersion, 0, HeaderSize, (byte)(top.Length >> ByteBits), (byte)top.Length };
        foreach (var part in new[] { top, globalSubroutines, charStrings, select, store, private0, locals, private1, Index([.. fontDictionaries]) })
        {
            table.AddRange(part);
        }

        return [.. table];
    }

    /// <summary>Builds the Top DICT.</summary>
    /// <param name="spec">The parts of the table.</param>
    /// <param name="offsets">The offsets of the CharStrings INDEX, the Font DICT INDEX, the FDSelect table and the variation store.</param>
    /// <returns>The dictionary.</returns>
    private static byte[] BuildTop(Spec spec, (int CharStrings, int FontDictionaries, int Select, int Store) offsets)
    {
        var top = new List<byte>(Integer(offsets.CharStrings)) { CharStringsOperator };
        top.AddRange(Integer(offsets.FontDictionaries));
        top.AddRange([Escape, FontDictionaryArraySecond]);
        if (spec.SecondDictionary)
        {
            top.AddRange(Integer(offsets.Select));
            top.AddRange([Escape, FontDictionarySelectSecond]);
        }

        if (spec.RegionCounts is not null)
        {
            top.AddRange(Integer(offsets.Store));
            top.Add(VariationStoreOperator);
        }

        if (spec.FontMatrix != 0)
        {
            top.AddRange(Real(spec.FontMatrix));
            top.AddRange([Zero, Zero]);
            top.AddRange(Real(spec.FontMatrix));
            top.AddRange([Zero, Zero, Escape, FontMatrixSecond]);
        }

        return [.. top];
    }

    /// <summary>Encodes a DICT integer of five bytes.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The encoded number.</returns>
    private static byte[] Integer(int value)
    {
        var bytes = new byte[IntegerSize];
        bytes[0] = LongToken;
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(1), value);
        return bytes;
    }

    /// <summary>Encodes a DICT real number written with six decimals.</summary>
    /// <param name="value">The value, which is less than one.</param>
    /// <returns>The encoded number.</returns>
    private static byte[] Real(double value)
    {
        var nibbles = new List<int>();
        foreach (var character in value.ToString("0.000000", CultureInfo.InvariantCulture))
        {
            nibbles.Add(character == '.' ? PointNibble : character - '0');
        }

        nibbles.Add(EndNibble);
        if ((nibbles.Count & 1) != 0)
        {
            nibbles.Add(EndNibble);
        }

        var bytes = new List<byte> { RealToken };
        for (var index = 0; index < nibbles.Count; index += NibblesPerByte)
        {
            bytes.Add((byte)((nibbles[index] << NibbleBits) | nibbles[index + 1]));
        }

        return [.. bytes];
    }

    /// <summary>Builds a Font DICT.</summary>
    /// <param name="privateLength">The length of the Private DICT.</param>
    /// <param name="privateOffset">The offset of the Private DICT.</param>
    /// <returns>The Font DICT.</returns>
    private static byte[] FontDictionary(int privateLength, int privateOffset) =>
        [.. Integer(privateLength), .. Integer(privateOffset), PrivateOperator];

    /// <summary>Builds a Private DICT.</summary>
    /// <param name="hasLocalSubroutines">Whether local subroutines follow the dictionary directly.</param>
    /// <param name="variationIndex">The variation index.</param>
    /// <returns>The dictionary.</returns>
    private static byte[] BuildPrivate(bool hasLocalSubroutines, int variationIndex)
    {
        var dictionary = new List<byte>(Integer(variationIndex)) { VariationIndexOperator };
        if (hasLocalSubroutines)
        {
            // The subroutines follow the dictionary, whose length includes the entry written here.
            dictionary.AddRange(Integer(dictionary.Count + IntegerSize + 1));
            dictionary.Add(SubroutinesOperator);
        }

        return [.. dictionary];
    }

    /// <summary>Builds an FDSelect table of format 4 that gives glyph one to the second Font DICT.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The table.</returns>
    private static byte[] BuildSelect(int glyphCount)
    {
        var select = new byte[1 + OffsetSize + (SelectRanges * SelectRangeSize) + OffsetSize];
        select[0] = SelectFormat;
        BinaryPrimitives.WriteUInt32BigEndian(select.AsSpan(1), SelectRanges);
        var position = 1 + OffsetSize;
        for (var range = 0; range < SelectRanges; range++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(select.AsSpan(position), (uint)range);
            BinaryPrimitives.WriteUInt16BigEndian(select.AsSpan(position + OffsetSize), (ushort)(range & 1));
            position += SelectRangeSize;
        }

        BinaryPrimitives.WriteUInt32BigEndian(select.AsSpan(position), (uint)glyphCount);
        return select;
    }

    /// <summary>Builds a variation store with an item variation data table for each region count.</summary>
    /// <param name="regionCounts">The number of regions of each table.</param>
    /// <param name="regions">The regions of the first axis, or null for a store without a region list.</param>
    /// <returns>The store with its length.</returns>
    private static byte[] BuildStore(int[] regionCounts, (double Start, double Peak, double End)[]? regions)
    {
        var store = new List<byte> { 0, 1, 0, 0, 0, 0, (byte)(regionCounts.Length >> ByteBits), (byte)regionCounts.Length };
        var dataStart = StoreHeaderSize + (OffsetSize * regionCounts.Length);
        foreach (var count in regionCounts)
        {
            store.AddRange([0, 0, (byte)(dataStart >> ByteBits), (byte)dataStart]);
            dataStart += VariationDataSize + (RegionIndexSize * count);
        }

        foreach (var count in regionCounts)
        {
            store.AddRange([0, 0, 0, 0, (byte)(count >> ByteBits), (byte)count]);
            for (var region = 0; region < count; region++)
            {
                store.AddRange([0, (byte)region]);
            }
        }

        // The region list offset points at the end of the data: the list itself is not read.
        var bytes = store.ToArray();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(StoreRegionListOffset), (uint)bytes.Length);
        if (regions is not null)
        {
            bytes = [.. bytes, .. BuildRegionList(regions)];
        }

        return [(byte)(bytes.Length >> ByteBits), (byte)bytes.Length, .. bytes];
    }

    /// <summary>Builds the region list of a store with one axis.</summary>
    /// <param name="regions">The start, peak and end of each region.</param>
    /// <returns>The region list.</returns>
    private static byte[] BuildRegionList((double Start, double Peak, double End)[] regions)
    {
        const double fixedScale = 16384.0;
        var list = new List<byte> { 0, 1, (byte)(regions.Length >> ByteBits), (byte)regions.Length };
        foreach (var (start, peak, end) in regions)
        {
            foreach (var value in new[] { start, peak, end })
            {
                var scaled = (int)Math.Round(value * fixedScale);
                list.AddRange([(byte)(scaled >> ByteBits), (byte)scaled]);
            }
        }

        return [.. list];
    }

    /// <summary>Builds a CFF2 INDEX with 32-bit counts.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The INDEX.</returns>
    private static byte[] Index(byte[][] objects)
    {
        if (objects.Length == 0)
        {
            return new byte[OffsetSize];
        }

        var bytes = new List<byte> { 0, 0, (byte)(objects.Length >> ByteBits), (byte)objects.Length, OffsetSize };
        var offset = 1U;
        var number = new byte[OffsetSize];
        BinaryPrimitives.WriteUInt32BigEndian(number, offset);
        bytes.AddRange(number);
        foreach (var item in objects)
        {
            offset += (uint)item.Length;
            BinaryPrimitives.WriteUInt32BigEndian(number, offset);
            bytes.AddRange(number);
        }

        foreach (var item in objects)
        {
            bytes.AddRange(item);
        }

        return [.. bytes];
    }

    /// <summary>Describes the parts of a CFF2 table.</summary>
    /// <param name="CharStrings">The charstring of every glyph.</param>
    /// <param name="LocalSubroutines">The local subroutines of the first Font DICT.</param>
    /// <param name="RegionCounts">The number of regions of each item variation data table, or null for a font without a variation store.</param>
    /// <param name="VariationIndex">The variation index of the Private DICT.</param>
    /// <param name="FontMatrix">The scale of the Top DICT matrix, or zero to omit the matrix.</param>
    /// <param name="SecondDictionary">Whether to add a second Font DICT and an FDSelect format 4 table that gives glyph one to it.</param>
    /// <param name="Regions">The regions of the first axis in the region list of the variation store, or null for a store without a region list.</param>
    internal sealed record Spec(
        byte[][] CharStrings,
        byte[][]? LocalSubroutines = null,
        int[]? RegionCounts = null,
        int VariationIndex = 0,
        double FontMatrix = 0,
        bool SecondDictionary = false,
        (double Start, double Peak, double End)[]? Regions = null);
}
