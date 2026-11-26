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

    /// <summary>The padding boundary for glyph records.</summary>
    private const int GlyphAlignment = 4;

    /// <summary>Computes a subset of one face.</summary>
    /// <param name="fontBytes">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the face's table directory.</param>
    /// <param name="glyphs">The glyphs to keep.</param>
    /// <returns>The subset font file.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A requested glyph is not in the face.</exception>
    /// <exception cref="InvalidDataException">The font tables are malformed or the face has no glyph data table.</exception>
    internal static byte[] Compute(byte[] fontBytes, int directoryOffset, IEnumerable<ushort> glyphs)
    {
        var directory = new TrueTypeTableDirectory(fontBytes, directoryOffset);
        var head = directory.Require(TrueTypeTags.Head);
        var hhea = directory.Require(TrueTypeTags.Hhea);
        var maxp = directory.Require(TrueTypeTags.Maxp);
        var hmtx = directory.Require(TrueTypeTags.Hmtx);
        var glyphCount = TrueTypeTableEdits.ReadWord(maxp, TrueTypeTableEdits.GlyphCountOffset);
        var table = new TrueTypeGlyphTable(
            directory.Require(TrueTypeTags.Glyf),
            directory.Require(TrueTypeTags.Loca),
            TrueTypeTableEdits.ReadWord(head, LocationFormatOffset) != 0,
            glyphCount);
        var included = table.CollectClosure(glyphs);
        var keptCount = Array.LastIndexOf(included, true) + 1;
        var (glyf, loca) = BuildGlyphTables(table, included, keptCount);
        var tables = new List<TrueTypeTable>
        {
            new(TrueTypeTags.Head, TrueTypeTableEdits.WithWord(head, LocationFormatOffset, 1)),
            new(TrueTypeTags.Hhea, TrueTypeTableEdits.WithWord(hhea, TrueTypeTableEdits.HorizontalMetricCountOffset, keptCount)),
            new(TrueTypeTags.Maxp, TrueTypeTableEdits.WithWord(maxp, TrueTypeTableEdits.GlyphCountOffset, keptCount)),
            new(TrueTypeTags.Hmtx, TrueTypeTableEdits.BuildMetrics(hmtx, TrueTypeTableEdits.ReadWord(hhea, TrueTypeTableEdits.HorizontalMetricCountOffset), keptCount)),
            new(TrueTypeTags.Loca, loca),
            new(TrueTypeTags.Glyf, glyf),
        };
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Cvt);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Fpgm);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Prep);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Name);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Os2);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Post);
        tables.Add(new(TrueTypeTags.Cmap, TrueTypeTableEdits.CreateEmptyCharacterMap()));
        return TrueTypeFontWriter.Build(tables);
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
}
