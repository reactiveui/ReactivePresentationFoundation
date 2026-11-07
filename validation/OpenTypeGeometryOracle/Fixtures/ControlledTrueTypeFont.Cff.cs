// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds independent CFF1 fixtures for native Type 2 observations.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a CFF1 SFNT with an independently controlled glyph one and horizontal metrics.</summary>
    /// <param name="program">The Type 2 program for glyph one.</param>
    /// <param name="privateDictionary">Optional Private DICT operators before Subrs.</param>
    /// <param name="localSubroutines">Optional local subroutines.</param>
    /// <param name="globalSubroutines">Optional global subroutines.</param>
    /// <param name="verticalMetrics">Whether to include independent vhea and vmtx tables.</param>
    /// <param name="topDictionary">Optional Top DICT metadata before CharStrings and Private.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateCff(
        byte[] program,
        byte[]? privateDictionary = null,
        byte[][]? localSubroutines = null,
        byte[][]? globalSubroutines = null,
        bool verticalMetrics = false,
        byte[]? topDictionary = null)
    {
        const uint cffTag = 0x43464620;
        const uint maximumProfileTag = 0x6D617870;
        const uint trueTypeGlyphTag = 0x676C7966;
        const uint trueTypeLocationsTag = 0x6C6F6361;
        const int endChar = 14;
        var identity = Guid.NewGuid().ToString("N");
        var tables = CopyFixtureTables(Create(curve: new(identity, null, null)));
        _ = tables.Remove(trueTypeGlyphTag);
        _ = tables.Remove(trueTypeLocationsTag);
        tables[maximumProfileTag] = [0, 0, 0x50, 0, 0, GlyphCount];
        if (verticalMetrics)
        {
            AddVerticalTables(tables);
        }

        byte[] empty = [endChar];
        byte[] control = [189, 139, 21, 239, 139, 139, 239, 5, endChar];
        var charStrings = CffIndex([empty, program, control, empty, empty, empty, empty]);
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
        var topMetadata = topDictionary ?? [];
        var placeholder = CffIndex([[.. topMetadata, .. CffDictInteger(0), charStringsOperator, .. CffDictInteger(0), .. CffDictInteger(0), privateOperator]]);
        var charStringsOffset = header.Length + names.Length + placeholder.Length + strings.Length + globals.Length;
        var privateOffset = charStringsOffset + charStrings.Length;
        var top = CffIndex([[.. topMetadata, .. CffDictInteger(charStringsOffset), charStringsOperator,
            .. CffDictInteger(privateData.Length), .. CffDictInteger(privateOffset), privateOperator]]);
        tables[cffTag] = [.. header, .. names, .. top, .. strings, .. globals, .. charStrings, .. privateData, .. CffIndex(localSubroutines ?? [])];

        return WrapCff(tables);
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
