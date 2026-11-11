// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Creates a TrueType font that keeps only the requested glyphs and the glyphs they compose.</summary>
/// <remarks>Glyph indices are preserved. Trailing unused glyphs are removed and every other unused glyph is blank.</remarks>
internal static class TrueTypeSubsetter
{
    /// <summary>The offset of indexToLocFormat in the font header.</summary>
    private const int LocationFormatOffset = 50;

    /// <summary>The offset of numberOfHMetrics in the horizontal header.</summary>
    private const int HorizontalMetricCountOffset = 34;

    /// <summary>The offset of numGlyphs in the maximum profile.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The size of a long horizontal metric.</summary>
    private const int MetricSize = 4;

    /// <summary>The padding boundary for glyph records.</summary>
    private const int GlyphAlignment = 4;

    /// <summary>The length of a short entry in the horizontal metrics table.</summary>
    private const int SideBearingSize = 2;

    /// <summary>A character map with a single Unicode BMP subtable that maps no characters.</summary>
    private static readonly byte[] EmptyCharacterMap =
    [
        0, 0, 0, 1, 0, 3, 0, 1, 0, 0, 0, 12,
        0, 4, 0, 24, 0, 0, 0, 2, 0, 2, 0, 0, 0, 0,
        0xFF, 0xFF, 0, 0, 0xFF, 0xFF, 0, 1, 0, 0,
    ];

    /// <summary>Computes a subset of one face.</summary>
    /// <param name="fontBytes">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the face's table directory.</param>
    /// <param name="glyphs">The glyphs to keep.</param>
    /// <returns>The subset font file.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A requested glyph is not in the face.</exception>
    /// <exception cref="NotSupportedException">The face does not use TrueType outlines.</exception>
    /// <exception cref="InvalidDataException">The font tables are malformed.</exception>
    internal static byte[] Compute(byte[] fontBytes, int directoryOffset, IEnumerable<ushort> glyphs)
    {
        var directory = new TrueTypeTableDirectory(fontBytes, directoryOffset);
        var head = directory.Require(TrueTypeTags.Head);
        var hhea = directory.Require(TrueTypeTags.Hhea);
        var maxp = directory.Require(TrueTypeTags.Maxp);
        var hmtx = directory.Require(TrueTypeTags.Hmtx);
        var glyphCount = ReadWord(maxp, GlyphCountOffset);
        var table = new TrueTypeGlyphTable(
            directory.Require(TrueTypeTags.Glyf),
            directory.Require(TrueTypeTags.Loca),
            ReadWord(head, LocationFormatOffset) != 0,
            glyphCount);
        var included = table.CollectClosure(glyphs);
        var keptCount = Array.LastIndexOf(included, true) + 1;
        var (glyf, loca) = BuildGlyphTables(table, included, keptCount);
        var tables = new List<TrueTypeTable>
        {
            new(TrueTypeTags.Head, WithWord(head, LocationFormatOffset, 1)),
            new(TrueTypeTags.Hhea, WithWord(hhea, HorizontalMetricCountOffset, keptCount)),
            new(TrueTypeTags.Maxp, WithWord(maxp, GlyphCountOffset, keptCount)),
            new(TrueTypeTags.Hmtx, BuildMetrics(hmtx, ReadWord(hhea, HorizontalMetricCountOffset), keptCount)),
            new(TrueTypeTags.Loca, loca),
            new(TrueTypeTags.Glyf, glyf),
        };
        AddOptional(tables, directory, TrueTypeTags.Cvt);
        AddOptional(tables, directory, TrueTypeTags.Fpgm);
        AddOptional(tables, directory, TrueTypeTags.Prep);
        AddOptional(tables, directory, TrueTypeTags.Name);
        AddOptional(tables, directory, TrueTypeTags.Os2);
        AddOptional(tables, directory, TrueTypeTags.Post);
        tables.Add(new(TrueTypeTags.Cmap, EmptyCharacterMap));
        return TrueTypeFontWriter.Build(tables);
    }

    /// <summary>Reads a big-endian word.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">The table is too short.</exception>
    private static int ReadWord(byte[] table, int offset) =>
        offset + sizeof(ushort) <= table.Length
            ? BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(offset))
            : throw new InvalidDataException("A font table is truncated.");

    /// <summary>Copies a table with one replaced word.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The modified copy.</returns>
    private static byte[] WithWord(byte[] table, int offset, int value)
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
    private static void AddOptional(List<TrueTypeTable> tables, TrueTypeTableDirectory directory, uint tag)
    {
        if (directory.Find(tag) is not { } data)
        {
            return;
        }

        tables.Add(new(tag, data));
    }

    /// <summary>Builds long-format glyph and location tables.</summary>
    /// <param name="table">The source glyphs.</param>
    /// <param name="included">The glyphs to keep.</param>
    /// <param name="keptCount">The number of glyphs in the result.</param>
    /// <returns>The glyph and location tables.</returns>
    private static (byte[] Glyphs, byte[] Locations) BuildGlyphTables(TrueTypeGlyphTable table, bool[] included, int keptCount)
    {
        var locations = new byte[(keptCount + 1) * sizeof(uint)];
        using var glyphs = new MemoryStream();
        for (var glyph = 0; glyph < keptCount; glyph++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(locations.AsSpan(glyph * sizeof(uint)), (uint)glyphs.Length);
            if (!included[glyph])
            {
                continue;
            }

            var record = table.GetGlyph(glyph);
            glyphs.Write(record);
            glyphs.SetLength((glyphs.Length + (GlyphAlignment - 1)) & ~(GlyphAlignment - 1));
            glyphs.Position = glyphs.Length;
        }

        BinaryPrimitives.WriteUInt32BigEndian(locations.AsSpan(keptCount * sizeof(uint)), (uint)glyphs.Length);
        return (glyphs.ToArray(), locations);
    }

    /// <summary>Expands horizontal metrics so every kept glyph has a full record.</summary>
    /// <param name="source">The source metrics.</param>
    /// <param name="metricCount">The number of long metrics in the source.</param>
    /// <param name="keptCount">The number of glyphs in the result.</param>
    /// <returns>The new metrics table.</returns>
    /// <exception cref="InvalidDataException">The source metrics are malformed.</exception>
    private static byte[] BuildMetrics(byte[] source, int metricCount, int keptCount)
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
