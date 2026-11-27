// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Holds the Unicode variation sequences of a cmap subtable of format 14.</summary>
internal sealed class OpenTypeVariationSelectors
{
    /// <summary>The Unicode platform identifier.</summary>
    private const int UnicodePlatform = 0;

    /// <summary>The Unicode platform encoding of variation sequences.</summary>
    private const int VariationEncoding = 5;

    /// <summary>The number of the subtable format of variation sequences.</summary>
    private const int VariationFormat = 14;

    /// <summary>The size of the cmap header.</summary>
    private const int CmapHeaderSize = 4;

    /// <summary>The size of an encoding record.</summary>
    private const int EncodingRecordSize = 8;

    /// <summary>The size of the subtable header: format, length and record count.</summary>
    private const int HeaderSize = 10;

    /// <summary>The size of a variation selector record: selector (24 bits) and two offsets.</summary>
    private const int SelectorRecordSize = 11;

    /// <summary>The size of a range of the default table: first value (24 bits) and additional count.</summary>
    private const int RangeSize = 4;

    /// <summary>The size of a mapping of the non-default table: value (24 bits) and glyph.</summary>
    private const int MappingSize = 5;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of ints of a pair.</summary>
    private const int Pair = 2;

    /// <summary>The size of a 24-bit value.</summary>
    private const int ThreeByteSize = 3;

    /// <summary>The size of a 32-bit value.</summary>
    private const int FourByteSize = 4;

    /// <summary>The selectors in ascending order.</summary>
    private readonly Selector[] _selectors;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeVariationSelectors"/> class.</summary>
    /// <param name="selectors">The selectors in ascending order.</param>
    private OpenTypeVariationSelectors(Selector[] selectors) => _selectors = selectors;

    /// <summary>Reads the format 14 subtable of the Unicode platform from a cmap table.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="glyphCount">The number of glyphs of the font.</param>
    /// <returns>The sequences, or null when the table has no well formed subtable of variation sequences.</returns>
    internal static OpenTypeVariationSelectors? TryRead(ReadOnlySpan<byte> cmap, int glyphCount)
    {
        if (cmap.Length < CmapHeaderSize)
        {
            return null;
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(cmap[sizeof(ushort)..]);
        for (var index = 0; index < count && CmapHeaderSize + (EncodingRecordSize * (index + 1)) <= cmap.Length; index++)
        {
            var record = CmapHeaderSize + (EncodingRecordSize * index);
            var offset = BinaryPrimitives.ReadUInt32BigEndian(cmap[(record + FourByteSize)..]);
            if (BinaryPrimitives.ReadUInt16BigEndian(cmap[record..]) == UnicodePlatform
                && BinaryPrimitives.ReadUInt16BigEndian(cmap[(record + sizeof(ushort))..]) == VariationEncoding
                && offset <= cmap.Length - HeaderSize
                && BinaryPrimitives.ReadUInt16BigEndian(cmap[(int)offset..]) == VariationFormat)
            {
                return TryReadSubtable(cmap[(int)offset..], glyphCount);
            }
        }

        return null;
    }

    /// <summary>Finds the sequence of a base character and a variation selector.</summary>
    /// <param name="baseCharacter">The base character.</param>
    /// <param name="selector">The variation selector.</param>
    /// <param name="isDefault">Whether the sequence is listed as a default sequence.</param>
    /// <returns>The glyph of a non-default sequence, or zero.</returns>
    internal ushort Find(int baseCharacter, int selector, out bool isDefault)
    {
        isDefault = false;
        var low = 0;
        var high = _selectors.Length - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / Pair);
            var candidate = _selectors[middle];
            if (selector < candidate.Value)
            {
                high = middle - 1;
            }
            else if (selector > candidate.Value)
            {
                low = middle + 1;
            }
            else
            {
                return candidate.Find(baseCharacter, out isDefault);
            }
        }

        return 0;
    }

    /// <summary>Reads a 24-bit big-endian value.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="offset">The offset of the value.</param>
    /// <returns>The value.</returns>
    private static int ReadUInt24(ReadOnlySpan<byte> data, int offset) => (data[offset] << (ByteBits * Pair)) | (data[offset + 1] << ByteBits) | data[offset + (ThreeByteSize - 1)];

    /// <summary>Reads a subtable of format 14.</summary>
    /// <param name="table">The subtable and the bytes after it.</param>
    /// <param name="glyphCount">The number of glyphs of the font.</param>
    /// <returns>The sequences, or null when the subtable is malformed.</returns>
    private static OpenTypeVariationSelectors? TryReadSubtable(ReadOnlySpan<byte> table, int glyphCount)
    {
        var length = BinaryPrimitives.ReadUInt32BigEndian(table[sizeof(ushort)..]);
        var count = BinaryPrimitives.ReadUInt32BigEndian(table[(sizeof(ushort) + FourByteSize)..]);
        if (length < HeaderSize || length > table.Length || count > (length - HeaderSize) / SelectorRecordSize)
        {
            return null;
        }

        var bounded = table[..(int)length];
        var selectors = new Selector[count];
        var previous = -1;
        for (var index = 0; index < selectors.Length; index++)
        {
            var record = HeaderSize + (SelectorRecordSize * index);
            var value = ReadUInt24(bounded, record);
            var defaults = ReadDefaults(bounded, BinaryPrimitives.ReadUInt32BigEndian(bounded[(record + ThreeByteSize)..]));
            var mappings = ReadMappings(bounded, BinaryPrimitives.ReadUInt32BigEndian(bounded[(record + ThreeByteSize + FourByteSize)..]), glyphCount);
            if (value <= previous || defaults is null || mappings is null)
            {
                return null;
            }

            previous = value;
            selectors[index] = new(value, defaults, mappings);
        }

        return new(selectors);
    }

    /// <summary>Reads a default table.</summary>
    /// <param name="table">The subtable.</param>
    /// <param name="offset">The offset of the default table, or zero when there is none.</param>
    /// <returns>The ranges as pairs of the first and the last base character, or null when the table is malformed.</returns>
    private static int[]? ReadDefaults(ReadOnlySpan<byte> table, uint offset)
    {
        if (offset == 0)
        {
            return [];
        }

        if (offset > table.Length - FourByteSize)
        {
            return null;
        }

        var count = BinaryPrimitives.ReadUInt32BigEndian(table[(int)offset..]);
        if (count > (table.Length - offset - FourByteSize) / RangeSize)
        {
            return null;
        }

        var ranges = new int[count * Pair];
        for (var index = 0; index < count; index++)
        {
            var position = (int)offset + FourByteSize + (RangeSize * index);
            var first = ReadUInt24(table, position);
            ranges[index * Pair] = first;
            ranges[(index * Pair) + 1] = first + table[position + ThreeByteSize];
        }

        return ranges;
    }

    /// <summary>Reads a non-default table.</summary>
    /// <param name="table">The subtable.</param>
    /// <param name="offset">The offset of the non-default table, or zero when there is none.</param>
    /// <param name="glyphCount">The number of glyphs of the font.</param>
    /// <returns>The mappings as pairs of the base character and the glyph, or null when the table is malformed.</returns>
    private static int[]? ReadMappings(ReadOnlySpan<byte> table, uint offset, int glyphCount)
    {
        if (offset == 0)
        {
            return [];
        }

        if (offset > table.Length - FourByteSize)
        {
            return null;
        }

        var count = BinaryPrimitives.ReadUInt32BigEndian(table[(int)offset..]);
        if (count > (table.Length - offset - FourByteSize) / MappingSize)
        {
            return null;
        }

        var mappings = new int[count * Pair];
        var previous = -1;
        for (var index = 0; index < count; index++)
        {
            var position = (int)offset + FourByteSize + (MappingSize * index);
            var value = ReadUInt24(table, position);
            var glyph = BinaryPrimitives.ReadUInt16BigEndian(table[(position + ThreeByteSize)..]);
            if (value <= previous || glyph >= glyphCount)
            {
                return null;
            }

            previous = value;
            mappings[index * Pair] = value;
            mappings[(index * Pair) + 1] = glyph;
        }

        return mappings;
    }

    /// <summary>The sequences of one variation selector.</summary>
    /// <param name="Value">The variation selector.</param>
    /// <param name="Defaults">The default ranges as pairs of the first and the last base character.</param>
    /// <param name="Mappings">The non-default mappings as pairs of the base character and the glyph.</param>
    private readonly record struct Selector(int Value, int[] Defaults, int[] Mappings)
    {
        /// <summary>Finds a base character among the mappings, then among the default ranges.</summary>
        /// <param name="baseCharacter">The base character.</param>
        /// <param name="isDefault">Whether the sequence is a default sequence.</param>
        /// <returns>The glyph of a non-default sequence, or zero.</returns>
        internal ushort Find(int baseCharacter, out bool isDefault)
        {
            isDefault = false;
            var low = 0;
            var high = (Mappings.Length / Pair) - 1;
            while (low <= high)
            {
                var middle = low + ((high - low) / Pair);
                var value = Mappings[middle * Pair];
                if (baseCharacter == value)
                {
                    return (ushort)Mappings[(middle * Pair) + 1];
                }

                if (baseCharacter < value)
                {
                    high = middle - 1;
                }
                else
                {
                    low = middle + 1;
                }
            }

            for (var index = 0; index < Defaults.Length; index += Pair)
            {
                if (baseCharacter >= Defaults[index] && baseCharacter <= Defaults[index + 1])
                {
                    isDefault = true;
                    return 0;
                }
            }

            return 0;
        }
    }
}
