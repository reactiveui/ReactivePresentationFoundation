// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Creates independent cmap directory combinations for measured native Symbol cases.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a uniquely named, checksum-correct fixture with the supplied ordered cmap records.</summary>
    /// <param name="records">Platform, encoding, format (4 or 12), and whether the map is empty.</param>
    /// <returns>The self-authored standalone font.</returns>
    internal static byte[] CreateSymbol(params (int Platform, int Encoding, int Format, bool Empty)[] records)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        var subtables = new byte[records.Length][];
        var length = 0x04 + (0x08 * records.Length);
        for (var index = 0; index < records.Length; index++)
        {
            var record = records[index];
            subtables[index] = SymbolSubtable(record.Format, record.Empty);
            length += subtables[index].Length;
        }

        var cmap = new byte[length];
        U16(cmap, 0x02, records.Length);
        var offset = 0x04 + (0x08 * records.Length);
        for (var index = 0; index < records.Length; index++)
        {
            var entry = 0x04 + (0x08 * index);
            U16(cmap, entry, records[index].Platform);
            U16(cmap, entry + 0x02, records[index].Encoding);
            U32(cmap, entry + 0x04, checked((uint)offset));
            subtables[index].CopyTo(cmap, offset);
            offset += subtables[index].Length;
        }

        tables[0x636D6170] = cmap;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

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
