// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;

namespace RPF.FontOracle;

/// <summary>Creates independent cmap directory combinations for measured native Symbol cases.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a uniquely named, checksum-correct fixture with the supplied ordered cmap records.</summary>
    /// <param name="records">Platform, encoding, format (4 or 12), and whether the map is empty.</param>
    /// <returns>The self-authored standalone font.</returns>
    internal static byte[] CreateSymbol(params (int Platform, int Encoding, int Format, bool Empty)[] records)
    {
        var subtables = new (int Platform, int Encoding, byte[] Bytes)[records.Length];
        for (var index = 0; index < records.Length; index++)
        {
            var (platform, encoding, format, empty) = records[index];
            subtables[index] = (platform, encoding, SymbolSubtable(format, empty));
        }

        return WithSymbolCmap(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)), subtables);
    }

    /// <summary>Creates ordered Windows symbol subtables with independently chosen glyph indices.</summary>
    /// <param name="records">Formats and their ordered character and glyph pairs.</param>
    /// <returns>The checksum-correct font.</returns>
    internal static byte[] CreateSymbolCharacterMap(params (int Format, (int Code, int Glyph)[] Mappings)[] records) =>
        WithSymbolCharacterMap(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)), records);

    /// <summary>Creates a symbol map over the letter-height fixture with only glyph-header heights.</summary>
    /// <param name="format">The Windows symbol subtable format.</param>
    /// <param name="mappings">The ordered character and glyph pairs.</param>
    /// <returns>The checksum-correct font.</returns>
    internal static byte[] CreateSymbolLetterHeights(int format, params (int Code, int Glyph)[] mappings) =>
        WithSymbolCharacterMap(CreateLetterHeights(length: -0x02, variant: 0x02), [(format, mappings)]);

    /// <summary>Creates an independently named font with an explicit PANOSE family byte.</summary>
    /// <param name="family">The OS/2 PANOSE family byte.</param>
    /// <param name="records">The ordered cmap records.</param>
    /// <returns>The rebuilt standalone font.</returns>
    internal static byte[] CreateSymbolFamily(int family, params (int Platform, int Encoding, int Format, bool Empty)[] records)
    {
        var tables = CopyFixtureTables(CreateSymbol(records));
        tables[0x4F532F32][0x20] = checked((byte)family);
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates an explicit declared OS/2 length and version with a PANOSE family.</summary>
    /// <param name="family">The PANOSE family.</param>
    /// <param name="length">The declared and physical OS/2 table length before alignment.</param>
    /// <param name="version">The independent OS/2 version word.</param>
    /// <returns>The rebuilt checksum-correct font.</returns>
    internal static byte[] CreateSymbolOs2(int family, int length, int version)
    {
        var tables = CopyFixtureTables(CreateSymbolFamily(family, (0x03, 1, 0x04, false)));
        var os2 = tables[0x4F532F32];
        U16(os2, 0, version);
        Array.Resize(ref os2, length);
        tables[0x4F532F32] = os2;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Writes the supplied subtables as Windows symbol records.</summary>
    /// <param name="font">The original font.</param>
    /// <param name="records">Formats and their ordered character and glyph pairs.</param>
    /// <returns>The checksum-correct font.</returns>
    private static byte[] WithSymbolCharacterMap(byte[] font, (int Format, (int Code, int Glyph)[] Mappings)[] records)
    {
        var subtables = new (int Platform, int Encoding, byte[] Bytes)[records.Length];
        for (var index = 0; index < records.Length; index++)
        {
            var (format, mappings) = records[index];
            subtables[index] = (0x03, 0, SymbolMappingSubtable(format, mappings));
        }

        return WithSymbolCmap(font, subtables);
    }

    /// <summary>Replaces the cmap with the supplied directory records in their original order.</summary>
    /// <param name="font">The original font.</param>
    /// <param name="records">Platform, encoding and complete subtable for each record.</param>
    /// <returns>The checksum-correct font.</returns>
    private static byte[] WithSymbolCmap(byte[] font, (int Platform, int Encoding, byte[] Bytes)[] records)
    {
        var tables = CopyFixtureTables(font);
        var offset = 0x04 + (0x08 * records.Length);
        var length = offset;
        foreach (var record in records)
        {
            length += record.Bytes.Length;
        }

        var cmap = new byte[length];
        U16(cmap, 0x02, records.Length);
        for (var index = 0; index < records.Length; index++)
        {
            var entry = 0x04 + (0x08 * index);
            var (platform, encoding, bytes) = records[index];
            U16(cmap, entry, platform);
            U16(cmap, entry + 0x02, encoding);
            U32(cmap, entry + 0x04, checked((uint)offset));
            bytes.CopyTo(cmap, offset);
            offset += bytes.Length;
        }

        tables[0x636D6170] = cmap;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Writes a subtable with one segment or group per independent mapping.</summary>
    /// <param name="format">The format, either 4 or 12.</param>
    /// <param name="mappings">The character and glyph pairs in ascending character order.</param>
    /// <returns>The complete subtable.</returns>
    private static byte[] SymbolMappingSubtable(int format, (int Code, int Glyph)[] mappings) => format switch
    {
        0x04 => SymbolMappingFormatFour(mappings),
        0x0C => SymbolMappingFormatTwelve(mappings),
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    /// <summary>Writes a format-four cmap with singleton delta segments and the required sentinel.</summary>
    /// <param name="mappings">The ordered BMP mappings.</param>
    /// <returns>The complete subtable.</returns>
    private static byte[] SymbolMappingFormatFour((int Code, int Glyph)[] mappings)
    {
        (int Code, int Glyph)[] segments = [.. mappings, (0xFFFF, 0)];
        var count = segments.Length;
        var rangePower = BitOperations.Log2(checked((uint)count));
        var searchRange = 0x02 << rangePower;
        var bytes = new byte[0x10 + (0x08 * count)];
        U16(bytes, 0, 0x04);
        U16(bytes, 0x02, bytes.Length);
        U16(bytes, 0x06, 0x02 * count);
        U16(bytes, 0x08, searchRange);
        U16(bytes, 0x0A, rangePower);
        U16(bytes, 0x0C, (0x02 * count) - searchRange);
        for (var index = 0; index < count; index++)
        {
            var (code, glyph) = segments[index];
            U16(bytes, 0x0E + (0x02 * index), code);
            U16(bytes, 0x10 + (0x02 * (count + index)), code);
            U16(bytes, 0x10 + (0x02 * ((0x02 * count) + index)), (glyph - code) & 0xFFFF);
        }

        return bytes;
    }

    /// <summary>Writes a format-twelve cmap with singleton groups.</summary>
    /// <param name="mappings">The ordered full-repertoire mappings.</param>
    /// <returns>The complete subtable.</returns>
    private static byte[] SymbolMappingFormatTwelve((int Code, int Glyph)[] mappings)
    {
        var bytes = new byte[0x10 + (0x0C * mappings.Length)];
        U16(bytes, 0, 0x0C);
        U32(bytes, 0x04, checked((uint)bytes.Length));
        U32(bytes, 0x0C, checked((uint)mappings.Length));
        for (var index = 0; index < mappings.Length; index++)
        {
            var (code, glyph) = mappings[index];
            var offset = 0x10 + (0x0C * index);
            U32(bytes, offset, checked((uint)code));
            U32(bytes, offset + 0x04, checked((uint)code));
            U32(bytes, offset + 0x08, checked((uint)glyph));
        }

        return bytes;
    }

    /// <summary>Creates a complete format-four or format-twelve map independent of RPF parsing.</summary>
    /// <param name="format">The supported map format.</param>
    /// <param name="empty">Whether no character maps to a visible glyph.</param>
    /// <returns>The big-endian subtable bytes.</returns>
    private static byte[] SymbolSubtable(int format, bool empty)
    {
        if (format == 0x04 && !empty)
        {
            return Cmap().AsSpan(0x0C).ToArray();
        }

        if (format == 0x04)
        {
            var bytes = new byte[0x18];
            U16(bytes, 0, 0x04);
            U16(bytes, 0x02, bytes.Length);
            U16(bytes, 0x06, 0x02);
            U16(bytes, 0x08, 0x02);
            U16(bytes, 0x0E, 0xFFFF);
            U16(bytes, 0x12, 0xFFFF);
            U16(bytes, 0x14, 1);
            return bytes;
        }

        if (format == 0x0C)
        {
            var bytes = new byte[empty ? 0x10 : 0x1C];
            U16(bytes, 0, 0x0C);
            U32(bytes, 0x04, checked((uint)bytes.Length));
            U32(bytes, 0x0C, empty ? 0U : 1U);
            if (!empty)
            {
                U32(bytes, 0x10, 0x41);
                U32(bytes, 0x14, 0x41);
                U32(bytes, 0x18, 1);
            }

            return bytes;
        }

        throw new ArgumentOutOfRangeException(nameof(format));
    }
}
