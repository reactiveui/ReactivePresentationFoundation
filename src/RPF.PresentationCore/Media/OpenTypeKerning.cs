// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads sorted horizontal format-zero pairs from a retained OpenType kern table.</summary>
internal readonly record struct OpenTypeKerning
{
    /// <summary>The kern table tag.</summary>
    internal const uint Tag = 0x6B65726E;

    /// <summary>The size of each pair and its signed adjustment.</summary>
    private const int RecordSize = 6;

    /// <summary>The pair records in the original font.</summary>
    private readonly ReadOnlyMemory<byte> _pairs;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeKerning"/> struct.</summary>
    /// <param name="table">The optional font table.</param>
    internal OpenTypeKerning(ReadOnlyMemory<byte> table)
    {
        const int TableHeader = 4;
        const int PairHeader = 14;
        const int Horizontal = 1;
        var data = table.Span;
        if (data.Length < TableHeader + PairHeader || BinaryPrimitives.ReadUInt16BigEndian(data) != 0)
        {
            return;
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(data[sizeof(ushort)..]);
        var offset = TableHeader;
        for (var i = 0; i < count && offset <= data.Length - RecordSize; i++)
        {
            var subtable = data[offset..];
            var length = BinaryPrimitives.ReadUInt16BigEndian(subtable[sizeof(ushort)..]);
            if (length < RecordSize || length > subtable.Length)
            {
                return;
            }

            if (length >= PairHeader && BinaryPrimitives.ReadUInt16BigEndian(subtable[sizeof(uint)..]) == Horizontal)
            {
                var bytes = BinaryPrimitives.ReadUInt16BigEndian(subtable[RecordSize..]) * RecordSize;
                if (bytes <= length - PairHeader)
                {
                    _pairs = table.Slice(offset + PairHeader, bytes);
                }

                return;
            }

            offset += length;
        }
    }

    /// <summary>Gets a value indicating whether the face has usable pair data.</summary>
    internal bool HasPairs => !_pairs.IsEmpty;

    /// <summary>Looks up the advance adjustment in design units.</summary>
    /// <param name="left">The preceding glyph.</param>
    /// <param name="right">The following glyph.</param>
    /// <returns>The signed adjustment, or zero for an unlisted pair.</returns>
    internal short GetAdjustment(ushort left, ushort right)
    {
        const int GlyphBits = 16;
        var key = ((uint)left << GlyphBits) | right;
        var data = _pairs.Span;
        var low = 0;
        var high = (data.Length / RecordSize) - 1;
        while (low <= high)
        {
            var middle = (low + high) >> 1;
            var record = data[(middle * RecordSize)..];
            var pair = BinaryPrimitives.ReadUInt32BigEndian(record);
            if (pair == key)
            {
                return BinaryPrimitives.ReadInt16BigEndian(record[sizeof(uint)..]);
            }

            if (pair < key)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return 0;
    }
}
