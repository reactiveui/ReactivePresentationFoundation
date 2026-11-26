// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Media;

/// <summary>Reads the byte-encoded (format 0), trimmed table (format 6) and trimmed array (format 10) character maps, and Macintosh Roman maps.</summary>
internal sealed partial class OpenTypeFontMetrics
{
    /// <summary>The cmap table tag.</summary>
    private const uint CmapTag = 0x636D6170;

    /// <summary>The byte-encoded mapping format used by Macintosh Roman records.</summary>
    private const int ByteMapFormat = 0;

    /// <summary>The trimmed table mapping format.</summary>
    private const int TrimmedMapFormat = 6;

    /// <summary>The trimmed array mapping format for the full Unicode repertoire.</summary>
    private const int TrimmedArrayFormat = 10;

    /// <summary>The length of a format-0 subtable.</summary>
    private const int ByteMapLength = 262;

    /// <summary>The first glyph-array byte in a format-0 subtable.</summary>
    private const int ByteMapGlyphsOffset = 6;

    /// <summary>The number of codes in a format-0 subtable.</summary>
    private const int ByteMapEntries = 256;

    /// <summary>The length of the fixed part of a format-6 subtable.</summary>
    private const int TrimmedMapHeaderSize = 10;

    /// <summary>The length of the fixed part of a format-10 subtable.</summary>
    private const int TrimmedArrayHeaderSize = 20;

    /// <summary>The Macintosh platform identifier.</summary>
    private const int MacintoshPlatform = 1;

    /// <summary>The Macintosh Roman encoding identifier.</summary>
    private const int MacintoshRomanEncoding = 0;

    /// <summary>The .NET code page for Macintosh Roman.</summary>
    private const int MacintoshRomanCodePage = 10_000;

    /// <summary>The offset of the first code in a format-6 subtable.</summary>
    private const int TrimmedFirstCodeOffset = 6;

    /// <summary>The offset of the entry count in a format-6 subtable.</summary>
    private const int TrimmedCountOffset = 8;

    /// <summary>The offset of the first character in a format-10 subtable.</summary>
    private const int TrimmedArrayStartOffset = 12;

    /// <summary>The offset of the character count in a format-10 subtable.</summary>
    private const int TrimmedArrayCountOffset = 16;

    /// <summary>Checks whether a cmap subtable format maps character codes to glyphs.</summary>
    /// <param name="format">The subtable format.</param>
    /// <returns>Whether this reader interprets the format.</returns>
    private static bool IsKnownMapFormat(ushort format) =>
        format is ByteMapFormat or BmpMapFormat or TrimmedMapFormat or TrimmedArrayFormat or FullMapFormat or ConstantMapFormat;

    /// <summary>Gets the minimum declared length of a subtable.</summary>
    /// <param name="format">The subtable format.</param>
    /// <returns>The size of the fixed fields.</returns>
    private static int GetMapHeaderSize(ushort format) => format switch
    {
        ByteMapFormat => ByteMapLength,
        TrimmedMapFormat => TrimmedMapHeaderSize,
        TrimmedArrayFormat => TrimmedArrayHeaderSize,
        _ => GroupArrayOffset,
    };

    /// <summary>Selects a Macintosh Roman map for a face that has no Unicode or symbol map.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <param name="macintosh">Whether the selected subtable assigns Macintosh Roman codes.</param>
    /// <returns>The selected subtable, or an empty span when the face has no usable map.</returns>
    private static ReadOnlySpan<byte> SelectAlternateCharacterMap(ReadOnlySpan<byte> cmap, int recordsEnd, out bool macintosh)
    {
        macintosh = false;
        for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
        {
            if (U16(cmap, record) != MacintoshPlatform || U16(cmap, record + WordSize) != MacintoshRomanEncoding)
            {
                continue;
            }

            var selected = ValidateSelectedCharacterMap(cmap[(int)U32(cmap, record + DWordSize)..]);
            if (selected.IsEmpty || U16(selected, 0) is not (ByteMapFormat or TrimmedMapFormat))
            {
                continue;
            }

            macintosh = true;
            return selected;
        }

        return default;
    }

    /// <summary>Creates the face metrics with the selected character map.</summary>
    /// <param name="unitsPerEm">The design scale.</param>
    /// <param name="advances">The glyph advances.</param>
    /// <param name="bearings">The glyph bearings.</param>
    /// <param name="cmap">The selected subtable, or an empty span.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="symbolMap">Whether the map uses Windows symbol aliases.</param>
    /// <param name="macintosh">Whether the map assigns Macintosh Roman codes.</param>
    /// <returns>The metrics.</returns>
    private static OpenTypeFontMetrics CreateWithCharacterMap(
        ushort unitsPerEm,
        ushort[] advances,
        short[] bearings,
        ReadOnlySpan<byte> cmap,
        ushort glyphCount,
        bool symbolMap,
        bool macintosh)
    {
        if (cmap.IsEmpty)
        {
            return new(unitsPerEm, advances, bearings, null, [], false, false);
        }

        var format = U16(cmap, 0);
        return format switch
        {
            BmpMapFormat => new(unitsPerEm, advances, bearings, ReadBmp(cmap, glyphCount, symbolMap), [], symbolMap, false),
            ByteMapFormat or TrimmedMapFormat => new(unitsPerEm, advances, bearings, ReadTrimmed(cmap, glyphCount, macintosh), [], symbolMap, false),
            TrimmedArrayFormat => new(unitsPerEm, advances, bearings, null, ReadTrimmedArray(cmap, glyphCount), symbolMap, false),
            _ => new(unitsPerEm, advances, bearings, null, ReadGroups(cmap, glyphCount, symbolMap, format == ConstantMapFormat), symbolMap, format == ConstantMapFormat),
        };
    }

    /// <summary>Expands a format-0 or format-6 subtable into a BMP map.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <param name="macintosh">Whether the codes are Macintosh Roman rather than Unicode.</param>
    /// <returns>The BMP map; glyphs outside the face map to zero.</returns>
    private static ushort[] ReadTrimmed(ReadOnlySpan<byte> cmap, ushort glyphCount, bool macintosh)
    {
        var map = new ushort[BmpMapLength];
        var isByteMap = U16(cmap, 0) == ByteMapFormat;
        var (first, count) = isByteMap ? (0, ByteMapEntries) : (U16(cmap, TrimmedFirstCodeOffset), (int)U16(cmap, TrimmedCountOffset));
        var glyphsOffset = isByteMap ? ByteMapGlyphsOffset : TrimmedMapHeaderSize;
        Require(glyphsOffset + ((isByteMap ? 1 : WordSize) * count) <= cmap.Length && first + count <= BmpMapLength);
        var roman = macintosh ? CodePagesEncodingProvider.Instance.GetEncoding(MacintoshRomanCodePage) : null;
        var single = new byte[1];
        for (var i = 0; i < count; i++)
        {
            int glyph = isByteMap ? cmap[glyphsOffset + i] : U16(cmap, glyphsOffset + (WordSize * i));
            if (glyph == 0 || glyph >= glyphCount)
            {
                continue;
            }

            map[ToUnicode(roman, single, first + i)] = (ushort)glyph;
        }

        return map;
    }

    /// <summary>Converts a character code of a map to a Unicode code unit.</summary>
    /// <param name="roman">The Macintosh Roman encoding, or null for a Unicode map.</param>
    /// <param name="single">A buffer of one byte.</param>
    /// <param name="code">The character code.</param>
    /// <returns>The code unit.</returns>
    private static int ToUnicode(Encoding? roman, byte[] single, int code)
    {
        if (roman is null || code > byte.MaxValue)
        {
            return code;
        }

        single[0] = (byte)code;
        return roman.GetString(single)[0];
    }

    /// <summary>Expands a format-10 subtable into single-character groups.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The mapped characters in ascending order.</returns>
    private static CharacterGroup[] ReadTrimmedArray(ReadOnlySpan<byte> cmap, ushort glyphCount)
    {
        var start = U32(cmap, TrimmedArrayStartOffset);
        var count = U32(cmap, TrimmedArrayCountOffset);
        Require(start <= MaximumCharacterGroups && count <= MaximumCharacterGroups - start && (ulong)count * WordSize <= (ulong)(cmap.Length - TrimmedArrayHeaderSize));
        var groups = new List<CharacterGroup>();
        for (var i = 0; i < count; i++)
        {
            var glyph = U16(cmap, TrimmedArrayHeaderSize + (WordSize * i));
            if (glyph != 0 && glyph < glyphCount)
            {
                groups.Add(new(start + (uint)i, start + (uint)i, glyph));
            }
        }

        return [.. groups];
    }
}
