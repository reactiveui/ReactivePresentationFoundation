// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Creates independent many-to-one Unicode cmap fixtures.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a checksum-correct font with a Unicode format 13 map and an optional competing cmap record.</summary>
    /// <param name="groups">The ordered inclusive ranges and their constant glyph IDs.</param>
    /// <param name="other">The competing platform, encoding, format and directory order.</param>
    /// <param name="useGlyphLetterHeights">Whether to use the no-OS/2 font with independent glyph header maxima.</param>
    /// <returns>The standalone font.</returns>
    internal static byte[] CreateCmap13(
        (uint Start, uint End, uint Glyph)[] groups,
        (int Platform, int Encoding, int Format, bool First)? other = null,
        bool useGlyphLetterHeights = false)
    {
        const int headerSize = 0x10;
        const int groupSize = 0x0C;
        const int unicodeFullRepertoire = 6;
        const int competitorAGlyph = 6;
        const int competitorPGlyph = 4;
        const int noOs2Table = -2;
        const int glyphHeaderHeights = 2;
        var map = new byte[headerSize + (groupSize * groups.Length)];
        U16(map, 0, 0x0D);
        U32(map, 0x04, (uint)map.Length);
        U32(map, 0x0C, (uint)groups.Length);
        for (var index = 0; index < groups.Length; index++)
        {
            var (start, end, glyph) = groups[index];
            var offset = headerSize + (groupSize * index);
            U32(map, offset, start);
            U32(map, offset + 0x04, end);
            U32(map, offset + 0x08, glyph);
        }

        var font = useGlyphLetterHeights
            ? CreateLetterHeights(length: noOs2Table, variant: glyphHeaderHeights)
            : Create(curve: new(Guid.NewGuid().ToString("N"), null, null));
        var unicode = (0, unicodeFullRepertoire, map);
        if (other is not { } record)
        {
            return WithSymbolCmap(font, [unicode]);
        }

        var competitor = (record.Platform, record.Encoding, SymbolMappingSubtable(record.Format, [('A', competitorAGlyph), ('P', competitorPGlyph)]));
        return WithSymbolCmap(font, record.First ? [competitor, unicode] : [unicode, competitor]);
    }
}
