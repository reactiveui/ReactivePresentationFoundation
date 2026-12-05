// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media;

/// <summary>Reads the byte-encoded (format 0), high-byte mapping (format 2), trimmed table (format 6) and trimmed array (format 10) character maps, and the maps of legacy code pages.</summary>
internal sealed partial class OpenTypeFontMetrics
{
    /// <summary>The cmap table tag.</summary>
    private const uint CmapTag = 0x636D6170;

    /// <summary>The byte-encoded mapping format used by Macintosh Roman records.</summary>
    private const int ByteMapFormat = 0;

    /// <summary>The high-byte mapping format of double-byte code pages.</summary>
    private const int HighByteMapFormat = 2;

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

    /// <summary>The size of the fixed header of a format-2 subtable.</summary>
    private const int HighByteHeaderSize = 6;

    /// <summary>The number of sub-header keys of a format-2 subtable, one for each high byte.</summary>
    private const int HighByteKeyCount = 256;

    /// <summary>The offset of the sub-headers of a format-2 subtable, after the 6-byte header and the sub-header keys.</summary>
    private const int HighByteSubHeadersOffset = HighByteHeaderSize + (WordSize * HighByteKeyCount);

    /// <summary>The size of a sub-header of a format-2 subtable.</summary>
    private const int SubHeaderSize = 8;

    /// <summary>The offset of the entry count in a sub-header.</summary>
    private const int SubHeaderCountOffset = 2;

    /// <summary>The offset of the delta in a sub-header.</summary>
    private const int SubHeaderDeltaOffset = 4;

    /// <summary>The offset of the range offset in a sub-header.</summary>
    private const int SubHeaderRangeOffset = 6;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The Macintosh platform identifier.</summary>
    private const int MacintoshPlatform = 1;

    /// <summary>The Macintosh Roman encoding identifier.</summary>
    private const int MacintoshRomanEncoding = 0;

    /// <summary>The offset of the language field of a format-0, 2, 4 or 6 subtable.</summary>
    private const int LanguageOffset = 4;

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
        format is ByteMapFormat or HighByteMapFormat or BmpMapFormat or TrimmedMapFormat or TrimmedArrayFormat or FullMapFormat or ConstantMapFormat;

    /// <summary>Gets the minimum declared length of a subtable.</summary>
    /// <param name="format">The subtable format.</param>
    /// <returns>The size of the fixed fields.</returns>
    private static int GetMapHeaderSize(ushort format) => format switch
    {
        ByteMapFormat => ByteMapLength,
        HighByteMapFormat => HighByteSubHeadersOffset + SubHeaderSize,
        TrimmedMapFormat => TrimmedMapHeaderSize,
        TrimmedArrayFormat => TrimmedArrayHeaderSize,
        _ => GroupArrayOffset,
    };

    /// <summary>Selects the map of a legacy code page for a face that has no Unicode or symbol map: Macintosh Roman first, then the first other supported record.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="recordsEnd">The end of the encoding-record directory.</param>
    /// <param name="codePage">The .NET code page of the character codes of the selected subtable, or zero.</param>
    /// <returns>The selected subtable, or an empty span when the face has no usable map.</returns>
    private static ReadOnlySpan<byte> SelectAlternateCharacterMap(ReadOnlySpan<byte> cmap, int recordsEnd, out int codePage)
    {
        codePage = 0;
        for (var pass = 0; pass < WordSize; pass++)
        {
            for (var record = CmapHeaderSize; record < recordsEnd; record += EncodingRecordSize)
            {
                var selected = SelectLegacyRecord(cmap, record, pass == 0, out var candidate);
                if (!selected.IsEmpty)
                {
                    codePage = candidate;
                    return selected;
                }
            }
        }

        return default;
    }

    /// <summary>Checks whether an encoding record is a usable map of a legacy code page.</summary>
    /// <param name="cmap">The complete cmap table.</param>
    /// <param name="record">The offset of the encoding record.</param>
    /// <param name="romanOnly">Whether only a Macintosh Roman record qualifies; otherwise any other legacy record does.</param>
    /// <param name="codePage">The .NET code page of the character codes, or zero.</param>
    /// <returns>The subtable of the record, or an empty span when the record does not qualify.</returns>
    private static ReadOnlySpan<byte> SelectLegacyRecord(ReadOnlySpan<byte> cmap, int record, bool romanOnly, out int codePage)
    {
        codePage = 0;
        var platform = U16(cmap, record);
        var encoding = U16(cmap, record + WordSize);
        var isRoman = platform == MacintoshPlatform && encoding == MacintoshRomanEncoding;
        if (OpenTypeLegacyEncodings.GetCodePage(platform, encoding) == 0 || isRoman != romanOnly)
        {
            return default;
        }

        var selected = ValidateSelectedCharacterMap(cmap[(int)U32(cmap, record + DWordSize)..]);
        if (selected.IsEmpty || U16(selected, 0) is not (ByteMapFormat or HighByteMapFormat or BmpMapFormat or TrimmedMapFormat))
        {
            return default;
        }

        codePage = GetSubtableCodePage(platform, encoding, selected);
        return codePage == 0 ? default : selected;
    }

    /// <summary>Gets the code page of the character codes of a validated legacy subtable, taking the language of a Macintosh subtable into account.</summary>
    /// <param name="platform">The platform identifier of the encoding record.</param>
    /// <param name="encoding">The encoding identifier of the encoding record.</param>
    /// <param name="subtable">The validated subtable.</param>
    /// <returns>The .NET code page, a negative value that identifies a built-in Macintosh table, or zero when the host cannot convert the codes.</returns>
    private static int GetSubtableCodePage(int platform, int encoding, ReadOnlySpan<byte> subtable)
    {
        // The language field of a Macintosh subtable is the Macintosh language plus one; zero means that the map is language independent.
        var language = U16(subtable, LanguageOffset);
        var candidate = OpenTypeLegacyEncodings.GetCodePage(platform, encoding, platform == MacintoshPlatform && language != 0 ? language - 1 : OpenTypeMacintoshEncodings.NoLanguage);
        return candidate != 0 && OpenTypeLegacyEncodings.IsSupported(candidate) ? candidate : 0;
    }

    /// <summary>Creates the face metrics with the selected character map.</summary>
    /// <param name="unitsPerEm">The design scale.</param>
    /// <param name="advances">The glyph advances.</param>
    /// <param name="bearings">The glyph bearings.</param>
    /// <param name="cmap">The selected subtable, or an empty span.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="symbolMap">Whether the map uses Windows symbol aliases.</param>
    /// <param name="codePage">The .NET code page of the character codes, or zero for Unicode codes.</param>
    /// <returns>The metrics.</returns>
    private static OpenTypeFontMetrics CreateWithCharacterMap(
        ushort unitsPerEm,
        ushort[] advances,
        short[] bearings,
        ReadOnlySpan<byte> cmap,
        ushort glyphCount,
        bool symbolMap,
        int codePage)
    {
        if (cmap.IsEmpty)
        {
            return new(unitsPerEm, advances, bearings, null, [], false, false);
        }

        return codePage != 0
            ? new(unitsPerEm, advances, bearings, ConvertToUnicode(ReadCodeMap(cmap, glyphCount), codePage), [], false, false)
            : CreateWithUnicodeMap(unitsPerEm, advances, bearings, cmap, glyphCount, symbolMap);
    }

    /// <summary>Creates the face metrics with a map of Unicode codes.</summary>
    /// <param name="unitsPerEm">The design scale.</param>
    /// <param name="advances">The glyph advances.</param>
    /// <param name="bearings">The glyph bearings.</param>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="symbolMap">Whether the map uses Windows symbol aliases.</param>
    /// <returns>The metrics.</returns>
    private static OpenTypeFontMetrics CreateWithUnicodeMap(ushort unitsPerEm, ushort[] advances, short[] bearings, ReadOnlySpan<byte> cmap, ushort glyphCount, bool symbolMap)
    {
        var format = U16(cmap, 0);
        return format switch
        {
            BmpMapFormat => new(unitsPerEm, advances, bearings, ReadBmp(cmap, glyphCount, symbolMap), [], symbolMap, false),
            ByteMapFormat or TrimmedMapFormat => new(unitsPerEm, advances, bearings, ReadTrimmed(cmap, glyphCount), [], symbolMap, false),
            TrimmedArrayFormat => new(unitsPerEm, advances, bearings, null, ReadTrimmedArray(cmap, glyphCount), symbolMap, false),
            _ => new(unitsPerEm, advances, bearings, null, ReadGroups(cmap, glyphCount, symbolMap, format == ConstantMapFormat), symbolMap, format == ConstantMapFormat),
        };
    }

    /// <summary>Expands a subtable that maps character codes of at most 16 bits into an array indexed by the code.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The glyph of each code; glyphs outside the face map to zero.</returns>
    private static ushort[] ReadCodeMap(ReadOnlySpan<byte> cmap, ushort glyphCount) => U16(cmap, 0) switch
    {
        HighByteMapFormat => ReadHighByte(cmap, glyphCount),
        BmpMapFormat => ReadBmp(cmap, glyphCount, false),
        _ => ReadTrimmed(cmap, glyphCount),
    };

    /// <summary>Expands a format-0 or format-6 subtable into a map indexed by the code.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The map; glyphs outside the face map to zero.</returns>
    private static ushort[] ReadTrimmed(ReadOnlySpan<byte> cmap, ushort glyphCount)
    {
        var map = new ushort[BmpMapLength];
        var isByteMap = U16(cmap, 0) == ByteMapFormat;
        var (first, count) = isByteMap ? (0, ByteMapEntries) : (U16(cmap, TrimmedFirstCodeOffset), (int)U16(cmap, TrimmedCountOffset));
        var glyphsOffset = isByteMap ? ByteMapGlyphsOffset : TrimmedMapHeaderSize;
        Require(glyphsOffset + ((isByteMap ? 1 : WordSize) * count) <= cmap.Length && first + count <= BmpMapLength);
        for (var i = 0; i < count; i++)
        {
            int glyph = isByteMap ? cmap[glyphsOffset + i] : U16(cmap, glyphsOffset + (WordSize * i));
            if (glyph != 0 && glyph < glyphCount)
            {
                map[first + i] = (ushort)glyph;
            }
        }

        return map;
    }

    /// <summary>Expands a format-2 subtable (high-byte mapping through sub-headers) into a map indexed by the code.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The map: the code of a one-byte character is the byte, the code of a two-byte character has the lead byte in the high byte.</returns>
    private static ushort[] ReadHighByte(ReadOnlySpan<byte> cmap, ushort glyphCount)
    {
        var maximumKey = 0;
        for (var high = 0; high < HighByteKeyCount; high++)
        {
            var key = U16(cmap, HighByteHeaderSize + (WordSize * high));
            Require(key % SubHeaderSize == 0);
            maximumKey = Math.Max(maximumKey, key);
        }

        Require(HighByteSubHeadersOffset + maximumKey + SubHeaderSize <= cmap.Length);
        var map = new ushort[BmpMapLength];
        for (var high = 0; high < HighByteKeyCount; high++)
        {
            var key = U16(cmap, HighByteHeaderSize + (WordSize * high));
            if (key == 0)
            {
                // A one-byte character: the first sub-header maps the byte itself.
                map[high] = ReadSubHeaderGlyph(cmap, 0, high, glyphCount);
                continue;
            }

            var subHeader = HighByteSubHeadersOffset + key;
            var first = U16(cmap, subHeader);
            var count = U16(cmap, subHeader + SubHeaderCountOffset);
            for (var low = first; low < first + count && low < HighByteKeyCount; low++)
            {
                map[(high << ByteBits) | low] = ReadSubHeaderGlyph(cmap, key, low, glyphCount);
            }
        }

        return map;
    }

    /// <summary>Reads the glyph of the low byte of a character from a sub-header of a format-2 subtable.</summary>
    /// <param name="cmap">The validated subtable.</param>
    /// <param name="key">The byte offset of the sub-header in the sub-header array.</param>
    /// <param name="low">The low byte, or the only byte, of the character.</param>
    /// <param name="glyphCount">The exclusive glyph ID limit.</param>
    /// <returns>The glyph, or zero when the byte lies outside the sub-header or the glyph is not in the face.</returns>
    private static ushort ReadSubHeaderGlyph(ReadOnlySpan<byte> cmap, int key, int low, ushort glyphCount)
    {
        var subHeader = HighByteSubHeadersOffset + key;
        var first = U16(cmap, subHeader);
        var count = U16(cmap, subHeader + SubHeaderCountOffset);
        if (low < first || low >= first + count)
        {
            return 0;
        }

        var delta = BinaryPrimitives.ReadInt16BigEndian(cmap[(subHeader + SubHeaderDeltaOffset)..]);
        var position = subHeader + SubHeaderRangeOffset + U16(cmap, subHeader + SubHeaderRangeOffset) + (WordSize * (low - first));
        Require(position >= HighByteSubHeadersOffset && position <= cmap.Length - WordSize);
        var glyph = U16(cmap, position);
        glyph = glyph == 0 ? (ushort)0 : (ushort)((glyph + delta) & ushort.MaxValue);
        return glyph < glyphCount ? glyph : (ushort)0;
    }

    /// <summary>Converts a map indexed by the codes of a legacy code page into a map indexed by Unicode code units.</summary>
    /// <param name="codeMap">The glyph of each code.</param>
    /// <param name="codePage">The .NET code page of the codes, or the negative value that identifies a built-in Macintosh table.</param>
    /// <returns>The BMP map; when several codes stand for one character the lowest code wins.</returns>
    private static ushort[] ConvertToUnicode(ushort[] codeMap, int codePage)
    {
        var isTable = OpenTypeMacintoshEncodings.TryGetTable(codePage, out var table);
        var decoder = isTable ? null : OpenTypeLegacyEncodings.GetCodeDecoder(codePage);
        var map = new ushort[BmpMapLength];
        for (var code = 0; code < codeMap.Length; code++)
        {
            if (codeMap[code] != 0 && TryDecodeCode(decoder, table, code, out var character) && map[character] == 0)
            {
                map[character] = codeMap[code];
            }
        }

        return map;
    }

    /// <summary>Converts a character code of a legacy character map to a Unicode code unit.</summary>
    /// <param name="decoder">The decoder of a code page, or null for a built-in Macintosh table.</param>
    /// <param name="table">The identifier of the built-in table.</param>
    /// <param name="code">The character code.</param>
    /// <param name="character">The Unicode code unit.</param>
    /// <returns>Whether the code is defined and stands for one BMP character.</returns>
    private static bool TryDecodeCode(Encoding? decoder, int table, int code, out char character)
    {
        if (decoder is not null)
        {
            return OpenTypeLegacyEncodings.TryDecode(decoder, code, out character);
        }

        character = default;
        return code < ByteMapEntries && OpenTypeMacintoshEncodings.TryDecode(table, code, out character);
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
