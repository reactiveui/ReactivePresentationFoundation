// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds independent CFF1 fixtures for native Type 2 observations.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The CFF version-one table tag.</summary>
    private const uint CffFixtureTableTag = 0x43464620;

    /// <summary>Builds a CFF1 SFNT with an independently controlled glyph one and horizontal metrics.</summary>
    /// <param name="program">The Type 2 program for glyph one.</param>
    /// <param name="privateDictionary">Optional Private DICT operators before Subrs.</param>
    /// <param name="localSubroutines">Optional local subroutines.</param>
    /// <param name="globalSubroutines">Optional global subroutines.</param>
    /// <param name="verticalMetrics">Whether to include independent vhea and vmtx tables.</param>
    /// <param name="topDictionary">Optional Top DICT metadata before CharStrings and Private.</param>
    /// <param name="unitsPerEm">The design units written to the head table.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateCff(
        byte[] program,
        byte[]? privateDictionary = null,
        byte[][]? localSubroutines = null,
        byte[][]? globalSubroutines = null,
        bool verticalMetrics = false,
        byte[]? topDictionary = null,
        int unitsPerEm = UnitsPerEm)
    {
        const int endChar = 14;
        const uint headTag = 0x68656164;
        const int unitsPerEmOffset = 18;
        var identity = Guid.NewGuid().ToString("N");
        var tables = CreateCffFaceTables(identity);
        U16(tables[headTag], unitsPerEmOffset, unitsPerEm);
        if (verticalMetrics)
        {
            AddVerticalTables(tables);
        }

        byte[] empty = [endChar];
        byte[] control = [189, 139, 21, 239, 139, 139, 239, 5, endChar];
        tables[CffFixtureTableTag] = CreateCffTable(identity, [empty, program, control, empty, empty, empty, empty], privateDictionary, localSubroutines, globalSubroutines, topDictionary);
        return WrapCff(tables);
    }

    /// <summary>Builds a CFF1 face with independent vertical metrics for the first drawn glyph.</summary>
    /// <param name="program">The Type 2 charstring for glyph one.</param>
    /// <param name="advance">The first drawn glyph's vertical advance.</param>
    /// <param name="top">The first drawn glyph's signed top bearing.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateCffWithVerticalMetrics(byte[] program, ushort advance, short top)
    {
        const uint verticalMetricsTag = 0x766D7478;
        const uint headTag = 0x68656164;
        const int checksumAdjustment = 0x08;
        var tables = CopyFixtureTables(CreateCff(program, verticalMetrics: true));
        var metrics = tables[verticalMetricsTag];
        U16(metrics, DoubleWordSize, advance);
        U16(metrics, DoubleWordSize + WordSize, top);
        U32(tables[headTag], checksumAdjustment, 0);
        return WrapCff(tables);
    }

    /// <summary>Builds a CFF1 SFNT with independent programs for glyphs one and two.</summary>
    /// <param name="program">The Type 2 program for glyph one.</param>
    /// <param name="controlProgram">The Type 2 program for glyph two.</param>
    /// <param name="privateDictionary">Optional shared Private DICT operators.</param>
    /// <param name="includePrivateDictionary">Whether to include the Top DICT Private entry.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateCffWithControlProgram(byte[] program, byte[] controlProgram, byte[]? privateDictionary = null, bool includePrivateDictionary = true)
    {
        const int endChar = 14;
        byte[] empty = [endChar];
        var identity = Guid.NewGuid().ToString("N");
        var tables = CreateCffFaceTables(identity);
        tables[CffFixtureTableTag] = CreateCffTable(identity, [empty, program, controlProgram, empty, empty, empty, empty], privateDictionary, includePrivateDictionary: includePrivateDictionary);
        return WrapCff(tables);
    }

    /// <summary>Builds a CFF1 SFNT with independently assigned glyph names and Type 2 programs.</summary>
    /// <param name="programs">The glyph programs in glyph index order.</param>
    /// <param name="charset">The custom charset payload, or an empty payload with its predefined selector.</param>
    /// <param name="encoding">The custom encoding payload or an empty array for a predefined encoding.</param>
    /// <param name="predefinedEncoding">The Top DICT encoding selector when there is no custom payload.</param>
    /// <param name="localSubroutines">Optional local subroutines.</param>
    /// <param name="globalSubroutines">Optional global subroutines.</param>
    /// <param name="fontMatrix">Optional uniform matrix metadata.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateCffWithCharset(
        byte[][] programs,
        (byte[] Bytes, int PredefinedSelector) charset,
        byte[] encoding,
        int predefinedEncoding,
        byte[][]? localSubroutines,
        byte[][]? globalSubroutines,
        byte[]? fontMatrix = null)
    {
        var identity = Guid.NewGuid().ToString("N");
        var tables = CreateCffFaceTables(identity);

        // FontBBox and CharstringType, followed by a Private DICT with default width 500 and nominal width 400.
        byte[] topDictionary = [.. Convert.FromHexString("8B8BF888F8EC058D0C06"), .. (fontMatrix ?? [])];
        var privateDictionary = Convert.FromHexString("F88814F82415");
        tables[CffFixtureTableTag] = CreateNamedCffTable(
            identity,
            programs,
            privateDictionary,
            localSubroutines,
            globalSubroutines,
            (topDictionary, (charset.Bytes, charset.PredefinedSelector, encoding, predefinedEncoding)));
        return WrapCff(tables);
    }

    /// <summary>Builds a TTC v2 whose faces have different design scales.</summary>
    /// <param name="program">The Type 2 program shared by both glyphs.</param>
    /// <param name="unitsPerEm">The second face's design units per em.</param>
    /// <param name="topDictionary">The second face's Top DICT metadata.</param>
    /// <returns>The complete font collection.</returns>
    internal static byte[] CreateCffDesignScaleCollection(byte[] program, int unitsPerEm, byte[] topDictionary)
    {
        const int firstFaceUnitsPerEm = 2048;
        return CreateCollection(true, Guid.NewGuid().ToString("N"), (faceIndex, _) => faceIndex == 0
            ? CreateCff(program, unitsPerEm: firstFaceUnitsPerEm)
            : CreateCff(program, topDictionary: topDictionary, unitsPerEm: unitsPerEm));
    }

    /// <summary>Encodes a diagonal CFF FontMatrix with two positive real operands.</summary>
    /// <param name="horizontalScale">The horizontal scale.</param>
    /// <param name="verticalScale">The vertical scale.</param>
    /// <returns>The encoded Top DICT entry.</returns>
    internal static byte[] CffFontMatrix(double horizontalScale, double verticalScale)
    {
        const byte zero = 139;
        const byte escapedOperator = 12;
        const byte fontMatrixOperator = 7;
        return [.. CffReal(horizontalScale), zero, zero, .. CffReal(verticalScale), zero, zero, escapedOperator, fontMatrixOperator];
    }

    /// <summary>Encodes an exact Type 2 signed 16.16 number.</summary>
    /// <param name="value">The fixture design value.</param>
    /// <returns>The encoded operand.</returns>
    internal static byte[] CffFixed(double value)
    {
        const int fractionScale = 65_536;
        byte[] result = [255, 0, 0, 0, 0];
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(1), checked((int)(value * fractionScale)));
        return result;
    }

    /// <summary>Encodes a DICT real with its shortest round-trip decimal.</summary>
    /// <param name="value">The real DICT operand.</param>
    /// <returns>The encoded DICT operand.</returns>
    internal static byte[] CffReal(double value)
    {
        const int nibblesPerByte = 2;
        var digits = value.ToString("R", CultureInfo.InvariantCulture)
            .Replace("E-", "C", StringComparison.Ordinal)
            .Replace("E+", "B", StringComparison.Ordinal)
            .Replace('-', 'E')
            .Replace('.', 'A');
        var terminator = digits.Length % nibblesPerByte == 0 ? "FF" : "F";
        return Convert.FromHexString($"1E{digits}{terminator}");
    }

    /// <summary>Builds the shared SFNT tables for a CFF fixture.</summary>
    /// <param name="identity">The face's unique identity.</param>
    /// <returns>The tables with the CFF maximum profile and without TrueType outline tables.</returns>
    private static Dictionary<uint, byte[]> CreateCffFaceTables(string identity)
    {
        const uint maximumProfileTag = 0x6D617870;
        const uint trueTypeGlyphTag = 0x676C7966;
        const uint trueTypeLocationsTag = 0x6C6F6361;
        var tables = CopyFixtureTables(Create(curve: new(identity, null, null)));
        _ = tables.Remove(trueTypeGlyphTag);
        _ = tables.Remove(trueTypeLocationsTag);
        tables[maximumProfileTag] = [0, 0, 0x50, 0, 0, GlyphCount];
        return tables;
    }

    /// <summary>Assembles the CFF table and resolves its internal offsets.</summary>
    /// <param name="identity">The face's unique identity.</param>
    /// <param name="programs">The face's Type 2 glyph programs.</param>
    /// <param name="privateDictionary">Optional Private DICT operators before Subrs.</param>
    /// <param name="localSubroutines">Optional local subroutines.</param>
    /// <param name="globalSubroutines">Optional global subroutines.</param>
    /// <param name="topDictionary">Optional Top DICT metadata before CharStrings and Private.</param>
    /// <param name="includePrivateDictionary">Whether to include the Top DICT Private entry.</param>
    /// <returns>The complete CFF version-one table.</returns>
    private static byte[] CreateCffTable(
        string identity,
        byte[][] programs,
        byte[]? privateDictionary = null,
        byte[][]? localSubroutines = null,
        byte[][]? globalSubroutines = null,
        byte[]? topDictionary = null,
        bool includePrivateDictionary = true) =>
        CreateNamedCffTable(identity, programs, privateDictionary, localSubroutines, globalSubroutines, (topDictionary, null), includePrivateDictionary);

    /// <summary>Assembles the CFF table and resolves its internal offsets.</summary>
    /// <param name="identity">The face's unique identity.</param>
    /// <param name="programs">The face's Type 2 glyph programs.</param>
    /// <param name="privateDictionary">Optional Private DICT operators before Subrs.</param>
    /// <param name="localSubroutines">Optional local subroutines.</param>
    /// <param name="globalSubroutines">Optional global subroutines.</param>
    /// <param name="metadata">Optional Top DICT metadata and glyph naming data.</param>
    /// <param name="includePrivateDictionary">Whether to include the Top DICT Private entry.</param>
    /// <returns>The complete CFF version-one table.</returns>
    private static byte[] CreateNamedCffTable(
        string identity,
        byte[][] programs,
        byte[]? privateDictionary,
        byte[][]? localSubroutines,
        byte[][]? globalSubroutines,
        (byte[]? TopDictionary, (byte[] Charset, int CharsetSelector, byte[] Encoding, int EncodingSelector)? GlyphNames) metadata,
        bool includePrivateDictionary = true)
    {
        var charStrings = CffIndex(programs);
        var globals = CffIndex(globalSubroutines ?? []);
        var privateData = privateDictionary ?? [];
        if (localSubroutines is not null)
        {
            const int subrsOperator = 19;
            const int subrsEntryLength = 6;
            var subrsOffset = privateData.Length + subrsEntryLength;
            privateData = [.. privateData, .. CffDictInteger(subrsOffset), subrsOperator];
        }

        byte[] header = [1, 0, 4, 4];
        var names = CffIndex([Encoding.ASCII.GetBytes($"Probe{identity}")]);
        var strings = CffIndex([]);
        const int charStringsOperator = 17;
        const int privateOperator = 18;
        var topMetadata = metadata.TopDictionary ?? [];
        var (charsetBytes, _, encodingBytes, _) = metadata.GlyphNames ?? ([], 0, [], 0);
        byte[] privatePlaceholder = includePrivateDictionary ? [.. CffDictInteger(0), .. CffDictInteger(0), privateOperator] : [];
        var placeholder = MakeTop(0, 0, privatePlaceholder);
        var charsetOffset = header.Length + names.Length + placeholder.Length + strings.Length + globals.Length;
        var charStringsOffset = charsetOffset + charsetBytes.Length + encodingBytes.Length;
        var privateOffset = charStringsOffset + charStrings.Length;
        byte[] privateEntry = includePrivateDictionary ? [.. CffDictInteger(privateData.Length), .. CffDictInteger(privateOffset), privateOperator] : [];
        var top = MakeTop(charsetOffset, charStringsOffset, privateEntry);
        return [.. header, .. names, .. top, .. strings, .. globals, .. charsetBytes, .. encodingBytes, .. charStrings, .. privateData, .. CffIndex(localSubroutines ?? [])];

        byte[] MakeTop(int charsetStart, int charStringsStart, byte[] privateDictionaryEntry) =>
            CffIndex([[.. topMetadata, .. CffGlyphNameEntries(metadata.GlyphNames, charsetStart), .. CffDictInteger(charStringsStart), charStringsOperator, .. privateDictionaryEntry]]);
    }

    /// <summary>Writes the Top DICT entries that select a custom or predefined glyph naming scheme.</summary>
    /// <param name="glyphNames">The optional naming scheme.</param>
    /// <param name="charsetOffset">The start of the naming payloads.</param>
    /// <returns>The encoded Top DICT entries.</returns>
    private static byte[] CffGlyphNameEntries((byte[] Charset, int CharsetSelector, byte[] Encoding, int EncodingSelector)? glyphNames, int charsetOffset)
    {
        const byte charsetOperator = 15;
        const byte encodingOperator = 16;
        if (glyphNames is not { } names)
        {
            return [];
        }

        var charset = names.Charset.Length == 0 ? names.CharsetSelector : charsetOffset;
        var encoding = names.Encoding.Length == 0 ? names.EncodingSelector : charsetOffset + names.Charset.Length;
        return [.. CffDictInteger(charset), charsetOperator, .. CffDictInteger(encoding), encodingOperator];
    }

    /// <summary>Wraps the tables in a checksum-adjusted OTTO container.</summary>
    /// <param name="tables">The complete table payloads.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    private static byte[] WrapCff(Dictionary<uint, byte[]> tables)
    {
        const uint headTag = 0x68656164;
        const uint openTypeSignature = 0x4F54544F;
        const uint checksumTarget = 0xB1B0AFBA;
        const int tableCountOffset = 4;
        const int directoryTableOffset = 8;
        const int headChecksumOffset = 8;
        var font = Wrap(tables);
        U32(font, 0, openTypeSignature);
        var tableCount = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(tableCountOffset));
        for (var index = 0; index < tableCount; index++)
        {
            var record = DirectoryHeaderSize + (index * DirectoryRecordSize);
            if (BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record)) != headTag)
            {
                continue;
            }

            var checksumAdjustment = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + directoryTableOffset))) + headChecksumOffset;
            U32(font, checksumAdjustment, 0);
            U32(font, checksumAdjustment, unchecked(checksumTarget - Checksum(font)));
            break;
        }

        return font;
    }

    /// <summary>Encodes a CFF DICT signed 32-bit number with constant byte length.</summary>
    /// <param name="value">The fixture DICT value.</param>
    /// <returns>The encoded DICT operand.</returns>
    private static byte[] CffDictInteger(int value)
    {
        byte[] result = [29, 0, 0, 0, 0];
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(1), value);
        return result;
    }

    /// <summary>Writes one CFF INDEX using four-byte offsets for every nonempty index.</summary>
    /// <param name="items">The complete object payloads.</param>
    /// <returns>The encoded INDEX.</returns>
    private static byte[] CffIndex(byte[][] items)
    {
        const int offsetSize = 4;
        const int offsetsStart = 3;
        if (items.Length == 0)
        {
            return [0, 0];
        }

        var dataStart = offsetsStart + (offsetSize * (items.Length + 1));
        var length = dataStart;
        foreach (var item in items)
        {
            length += item.Length;
        }

        var bytes = new byte[length];
        U16(bytes, 0, items.Length);
        bytes[2] = offsetSize;
        var offset = 1;
        for (var index = 0; index < items.Length; index++)
        {
            U32(bytes, offsetsStart + (offsetSize * index), (uint)offset);
            items[index].CopyTo(bytes, dataStart + offset - 1);
            offset += items[index].Length;
        }

        U32(bytes, offsetsStart + (offsetSize * items.Length), (uint)offset);
        return bytes;
    }
}
