// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Edits the tables a subset font shares with the font it is taken from.</summary>
internal static class TrueTypeTableEdits
{
    /// <summary>The offset of numberOfHMetrics in the horizontal header.</summary>
    internal const int HorizontalMetricCountOffset = 34;

    /// <summary>The offset of numGlyphs in the maximum profile.</summary>
    internal const int GlyphCountOffset = 4;

    /// <summary>The size of a long horizontal metric.</summary>
    private const int MetricSize = 4;

    /// <summary>The length of a short entry in the horizontal metrics table.</summary>
    private const int SideBearingSize = 2;

    /// <summary>A character map with a single Unicode BMP subtable that maps no characters.</summary>
    private static readonly byte[] EmptyCharacterMap =
    [
        0, 0, 0, 1, 0, 3, 0, 1, 0, 0, 0, 12,
        0, 4, 0, 24, 0, 0, 0, 2, 0, 2, 0, 0, 0, 0,
        0xFF, 0xFF, 0, 0, 0xFF, 0xFF, 0, 1, 0, 0,
    ];

    /// <summary>Gets a copy of the character map that maps no characters.</summary>
    /// <returns>The table.</returns>
    internal static byte[] CreateEmptyCharacterMap() => (byte[])EmptyCharacterMap.Clone();

    /// <summary>Reads a big-endian word.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">The table is too short.</exception>
    internal static int ReadWord(byte[] table, int offset) =>
        offset + sizeof(ushort) <= table.Length
            ? BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(offset))
            : throw new InvalidDataException("A font table is truncated.");

    /// <summary>Copies a table with one replaced word.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The modified copy.</returns>
    internal static byte[] WithWord(byte[] table, int offset, int value)
    {
        _ = ReadWord(table, offset);
        var copy = (byte[])table.Clone();
        BinaryPrimitives.WriteUInt16BigEndian(copy.AsSpan(offset), (ushort)value);
        return copy;
    }

    /// <summary>Adds a table when the face has it.</summary>
    /// <param name="tables">The output tables.</param>
    /// <param name="directory">The source directory.</param>
    /// <param name="tag">The table tag.</param>
    internal static void AddOptional(List<TrueTypeTable> tables, TrueTypeTableDirectory directory, uint tag)
    {
        if (directory.Find(tag) is not { } data)
        {
            return;
        }

        tables.Add(new(tag, data));
    }

    /// <summary>Expands horizontal metrics so every kept glyph has a full record.</summary>
    /// <param name="source">The source metrics.</param>
    /// <param name="metricCount">The number of long metrics in the source.</param>
    /// <param name="keptCount">The number of glyphs in the result.</param>
    /// <returns>The new metrics table.</returns>
    /// <exception cref="InvalidDataException">The source metrics are malformed.</exception>
    internal static byte[] BuildMetrics(byte[] source, int metricCount, int keptCount)
    {
        if (metricCount == 0 || metricCount * MetricSize > source.Length)
        {
            throw new InvalidDataException("The horizontal metrics table is truncated.");
        }

        var result = new byte[keptCount * MetricSize];
        for (var glyph = 0; glyph < keptCount; glyph++)
        {
            var advance = source.AsSpan(Math.Min(glyph, metricCount - 1) * MetricSize, sizeof(ushort));
            var bearingOffset = glyph < metricCount
                ? (glyph * MetricSize) + sizeof(ushort)
                : (metricCount * MetricSize) + ((glyph - metricCount) * SideBearingSize);
            var target = result.AsSpan(glyph * MetricSize);
            advance.CopyTo(target);
            if (bearingOffset + SideBearingSize <= source.Length)
            {
                source.AsSpan(bearingOffset, SideBearingSize).CopyTo(target[sizeof(ushort)..]);
            }
        }

        return result;
    }
}
