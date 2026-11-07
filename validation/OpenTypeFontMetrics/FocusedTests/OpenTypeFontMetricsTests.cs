// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Exercises independent SFNT binary fixtures, without native font libraries.</summary>
public sealed class OpenTypeFontMetricsTests
{
    /// <summary>The SFNT header length.</summary>
    private const int HeaderSize = 12;

    /// <summary>The SFNT directory record length.</summary>
    private const int RecordSize = 16;

    /// <summary>The table offset position within a directory record.</summary>
    private const int OffsetPosition = 8;

    /// <summary>The table length position within a directory record.</summary>
    private const int LengthPosition = 12;

    /// <summary>The table count position within an SFNT header.</summary>
    private const int CountPosition = 4;

    /// <summary>The mask used to align table offsets.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The design scale encoded in the independent fixture.</summary>
    private const ushort DesignScale = 1000;

    /// <summary>The fixture glyph count, including .notdef.</summary>
    private const int GlyphCount = 4;

    /// <summary>The A glyph selected by the full-repertoire fixture.</summary>
    private const ushort FullRepertoireAGlyph = 3;

    /// <summary>One more than the number of available Unicode group starts.</summary>
    private const int ImpossibleGroupCount = 0x110001;

    /// <summary>The start of the group array within the fixture cmap.</summary>
    private const int FixtureGroupArrayOffset = 28;

    /// <summary>The count field offset within the fixture cmap.</summary>
    private const int FixtureGroupCountOffset = 24;

    /// <summary>The format-12 length field offset within the fixture cmap.</summary>
    private const int FixtureFullMapLengthOffset = 16;

    /// <summary>The size of a format-12 mapping group.</summary>
    private const int GroupSize = 12;

    /// <summary>The many-to-one cmap fixture key.</summary>
    private const string ConstantMap = "constant";

    /// <summary>Checks direct, indexed, full-repertoire and missing mappings.</summary>
    /// <param name="map">The fixture map kind.</param>
    /// <param name="scalar">The requested Unicode value.</param>
    /// <param name="expected">The independent expected glyph ID.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("bmp", 0x41, 1)]
    [Arguments("bmp", 0x42, 2)]
    [Arguments("bmp", 0x43, 0)]
    [Arguments("bmp", 0xFFFF, 0)]
    [Arguments("bmp", 0x1F600, 0)]
    [Arguments("array", 0x41, 2)]
    [Arguments("array", 0x42, 0)]
    [Arguments("full", 0x41, 3)]
    [Arguments("full", 0x1F600, 1)]
    [Arguments("full", 0x1F601, 2)]
    [Arguments("full", 0x1F602, 0)]
    [Arguments("full", 0x40, 0)]
    [Arguments("full", 0x42, 0)]
    [Arguments("full", -1, 0)]
    [Arguments("full", 0xD800, 0)]
    [Arguments("full", 0xDFFF, 0)]
    [Arguments("full", 0x110000, 0)]
    [Arguments(ConstantMap, 0x40, 0)]
    [Arguments(ConstantMap, 0x41, 3)]
    [Arguments(ConstantMap, 0x43, 3)]
    [Arguments(ConstantMap, 0x44, 0)]
    [Arguments(ConstantMap, 0x10FFFE, 2)]
    [Arguments(ConstantMap, 0x10FFFF, 2)]
    [Arguments(ConstantMap, 0x110000, 0)]
    public async Task MapsUnicodeAndMissingCharacters(string map, int scalar, int expected)
    {
        var font = OpenTypeFontMetrics.Parse(CreateFont(CreateTables(map)));
        await Assert.That(font.MapCharacter(scalar)).IsEqualTo((ushort)expected);
    }

    /// <summary>Checks signed bearings and the final shared advance width.</summary>
    /// <param name="glyph">The glyph ID.</param>
    /// <param name="advance">The independent expected advance.</param>
    /// <param name="bearing">The independent expected bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 500, -10)]
    [Arguments(1, 600, 20)]
    [Arguments(2, 600, -30)]
    [Arguments(3, 600, 40)]
    public async Task ReadsUnscaledHorizontalMetrics(int glyph, int advance, int bearing)
    {
        var font = OpenTypeFontMetrics.Parse(CreateFont(CreateTables("bmp")));
        await Assert.That(font.UnitsPerEm).IsEqualTo(DesignScale);
        await Assert.That(font.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(font.GetAdvanceWidth(glyph)).IsEqualTo((ushort)advance);
        await Assert.That(font.GetLeftSideBearing(glyph)).IsEqualTo((short)bearing);
    }

    /// <summary>Checks that a full-repertoire record replaces an earlier BMP record.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrefersFullRepertoireToEarlierBmpRecord()
    {
        var tables = CreateTables("bmp");
        var bmp = tables[0x636D6170];
        var full = CreateTables("full")[0x636D6170];
        tables[0x636D6170] =
        [
            .. Convert.FromHexString("0000000200030001000000140003000A00000034"),
            .. bmp.AsSpan(HeaderSize).ToArray(),
            .. full.AsSpan(HeaderSize).ToArray(),
        ];
        var font = OpenTypeFontMetrics.Parse(CreateFont(tables));
        await Assert.That(font.MapCharacter('A')).IsEqualTo(FullRepertoireAGlyph);
        await Assert.That(font.MapCharacter(0x1F600)).IsEqualTo((ushort)1);
    }

    /// <summary>Checks caller ownership and glyph index validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnsValidatedDataAndRejectsInvalidIndices()
    {
        var bytes = CreateFont(CreateTables("bmp"));
        var font = OpenTypeFontMetrics.Parse(bytes);
        Array.Clear(bytes);
        await Assert.That(font.MapCharacter('A')).IsEqualTo((ushort)1);
        await Assert.That(() => font.GetAdvanceWidth(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => font.GetLeftSideBearing(GlyphCount)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks every truncation of the declared fixture font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEveryTruncatedFont()
    {
        var bytes = CreateFont(CreateTables("full"));
        for (var length = 0; length < bytes.Length; length++)
        {
            var truncated = bytes[..length];
            await Assert.That(() => OpenTypeFontMetrics.Parse(truncated)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Rejects an impossible group count even when all declared bytes exist.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsImpossibleGroupCountBeforeAllocatingGroups()
    {
        var tables = CreateTables("full");
        var original = tables[0x636D6170];
        var oversized = new byte[FixtureGroupArrayOffset + (GroupSize * ImpossibleGroupCount)];
        original.CopyTo(oversized, 0);
        BinaryPrimitives.WriteUInt32BigEndian(oversized.AsSpan(FixtureFullMapLengthOffset), (uint)(oversized.Length - HeaderSize));
        BinaryPrimitives.WriteUInt32BigEndian(oversized.AsSpan(FixtureGroupCountOffset), ImpossibleGroupCount);
        tables[0x636D6170] = oversized;
        var bytes = CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks corrupt declarations, ranges, offsets and glyph indices.</summary>
    /// <param name="map">The map fixture kind.</param>
    /// <param name="tag">The table to corrupt.</param>
    /// <param name="offset">The byte offset within that table.</param>
    /// <param name="replacement">The malformed replacement bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("bmp", 0x68656164U, 18, "0000")]
    [Arguments("bmp", 0x6D617870U, 4, "0000")]
    [Arguments("bmp", 0x68686561U, 34, "0000")]
    [Arguments("bmp", 0x68686561U, 34, "0005")]
    [Arguments("array", 0x636D6170U, 18, "0003")]
    [Arguments("array", 0x636D6170U, 40, "FFFF")]
    [Arguments("array", 0x636D6170U, 40, "0002")]
    [Arguments("array", 0x636D6170U, 32, "0043")]
    [Arguments("array", 0x636D6170U, 44, "000A")]
    [Arguments("array", 0x636D6170U, 28, "FFFE")]
    [Arguments("array", 0x636D6170U, 34, "FFFE00010002")]
    [Arguments("bmp", 0x636D6170U, 14, "0000")]
    [Arguments("bmp", 0x636D6170U, 14, "0001")]
    [Arguments("full", 0x636D6170U, 16, "00000000")]
    [Arguments("full", 0x636D6170U, 16, "00000001")]
    [Arguments("full", 0x636D6170U, 24, "FFFFFFFF")]
    [Arguments("full", 0x636D6170U, 48, "FFFFFFFF")]
    [Arguments("full", 0x636D6170U, 40, "00000041")]
    [Arguments("full", 0x636D6170U, 44, "00110000")]
    [Arguments(ConstantMap, 0x636D6170U, 14, "0001")]
    [Arguments(ConstantMap, 0x636D6170U, 16, "0000000F")]
    [Arguments(ConstantMap, 0x636D6170U, 16, "00000027")]
    [Arguments(ConstantMap, 0x636D6170U, 16, "00000029")]
    [Arguments(ConstantMap, 0x636D6170U, 16, "FFFFFFFF")]
    [Arguments(ConstantMap, 0x636D6170U, 24, "00000003")]
    [Arguments(ConstantMap, 0x636D6170U, 24, "FFFFFFFF")]
    [Arguments(ConstantMap, 0x636D6170U, 28, "00000044")]
    [Arguments(ConstantMap, 0x636D6170U, 40, "00000043")]
    [Arguments(ConstantMap, 0x636D6170U, 44, "00110000")]
    public async Task RejectsMalformedTables(string map, uint tag, int offset, string replacement)
    {
        var tables = CreateTables(map);
        Convert.FromHexString(replacement).CopyTo(tables[tag], offset);
        var bytes = CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Glyph IDs outside the font's index range leave their groups unmapped.</summary>
    /// <param name="glyph">The raw uint glyph ID.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(4U)]
    [Arguments(0x10001U)]
    [Arguments(uint.MaxValue)]
    public async Task SkipsUnmappedFormat13GroupsWithoutTruncatingGlyphIds(uint glyph)
    {
        const int firstGroupGlyphOffset = 36;
        const ushort lastGlyph = 2;
        var tables = CreateTables(ConstantMap);
        BinaryPrimitives.WriteUInt32BigEndian(tables[0x636D6170].AsSpan(firstGroupGlyphOffset), glyph);
        var font = OpenTypeFontMetrics.Parse(CreateFont(tables));

        await Assert.That(font.MapCharacter('B')).IsEqualTo((ushort)0);
        await Assert.That(font.MapCharacter(0x10FFFF)).IsEqualTo(lastGlyph);
    }

    /// <summary>Allows trailing bytes within the selected subtable's declared bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParsesFormat13GroupsWithDeclaredPadding()
    {
        const int paddedLength = 0x2C;
        const ushort lastGlyph = 2;
        var tables = CreateTables(ConstantMap);
        tables[0x636D6170] = [.. tables[0x636D6170], 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt32BigEndian(tables[0x636D6170].AsSpan(FixtureFullMapLengthOffset), paddedLength);
        var font = OpenTypeFontMetrics.Parse(CreateFont(tables));

        await Assert.That(font.MapCharacter('C')).IsEqualTo(FullRepertoireAGlyph);
        await Assert.That(font.MapCharacter(0x10FFFF)).IsEqualTo(lastGlyph);
    }

    /// <summary>Rejects a length that would consume bytes from a distinct cmap record.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsFormat13LengthSpanningAnotherSubtable()
    {
        const int twoRecordDirectorySize = 20;
        const int lengthFieldOffset = 4;
        const int overlappingLength = 0x29;
        var tables = CreateTables(ConstantMap);
        var bmp = CreateTables("bmp")[0x636D6170];
        tables[0x636D6170] =
        [
            .. Convert.FromHexString("000000020000000600000014000300010000003C"),
            .. tables[0x636D6170].AsSpan(HeaderSize).ToArray(),
            .. bmp.AsSpan(HeaderSize).ToArray(),
        ];
        BinaryPrimitives.WriteUInt32BigEndian(tables[0x636D6170].AsSpan(twoRecordDirectorySize + lengthFieldOffset), overlappingLength);
        var bytes = CreateFont(tables);

        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Preserves the earlier reader's format 4 selection for unverified mixed directories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UsesExistingFormat4SelectionInUnverifiedMixedDirectories()
    {
        var tables = CreateTables(ConstantMap);
        var bmp = CreateTables("bmp")[0x636D6170];
        tables[0x636D6170] =
        [
            .. Convert.FromHexString("000000020000000600000014000000000000003C"),
            .. tables[0x636D6170].AsSpan(HeaderSize).ToArray(),
            .. bmp.AsSpan(HeaderSize).ToArray(),
        ];
        var font = OpenTypeFontMetrics.Parse(CreateFont(tables));

        await Assert.That(font.MapCharacter('A')).IsEqualTo((ushort)1);
        await Assert.That(font.MapCharacter(0x10FFFF)).IsEqualTo((ushort)0);
    }

    /// <summary>A Windows symbol format 13 map remains outside the supported formats.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsWindowsSymbolFormat13()
    {
        var tables = CreateTables(ConstantMap);
        Convert.FromHexString("00030000").CopyTo(tables[0x636D6170], CountPosition);
        var bytes = CreateFont(tables);

        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<NotSupportedException>();
    }

    /// <summary>Checks unsigned overflow, duplicate tags and overlapping table ranges.</summary>
    /// <param name="offset">The directory byte offset.</param>
    /// <param name="replacement">The malformed replacement bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(20, "FFFFFFFF")]
    [Arguments(24, "FFFFFFFF")]
    [Arguments(28, "68656164")]
    [Arguments(36, "0000005C")]
    public async Task RejectsMalformedDirectory(int offset, string replacement)
    {
        var bytes = CreateFont(CreateTables("bmp"));
        Convert.FromHexString(replacement).CopyTo(bytes, offset);
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that unsupported formats have explicit failures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedContainersAndMaps()
    {
        var tables = CreateTables("bmp");
        Convert.FromHexString("0006").CopyTo(tables[0x636D6170], HeaderSize);
        var bytes = CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<NotSupportedException>();
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x74746366);
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<NotSupportedException>();
    }

    /// <summary>Creates independent literal binary table fixtures.</summary>
    /// <param name="map">The desired Unicode map kind.</param>
    /// <returns>The five required table contents.</returns>
    internal static Dictionary<uint, byte[]> CreateTables(string map)
    {
        // Format 4: A/B -> 1/2 by delta, then FFFF -> 0 sentinel.
        // Array variant: [1,0] + delta 1 -> [2,0].
        // Format 12: A -> 3 and 1F600/1F601 -> 1/2.
        // Format 13: A through C -> 3 and 10FFFE/10FFFF -> 2.
        var cmap = map switch
        {
            "array" => "00000001000300010000000C00040024000000040004000100000042FFFF00000041FFFFFFC000010004000000010000",
            "full" => "000000010003000A0000000C000C00000000002800000000000000020000004100000041000000030001F6000001F60100000001",
            ConstantMap => "00000001000000060000000C000D00000000002800000000000000020000004100000043000000030010FFFE0010FFFF00000002",
            _ => "00000001000300010000000C00040020000000040004000100000042FFFF00000041FFFFFFC0000100000000",
        };
        if (map == "array")
        {
            // The indexed segment uses positive delta one rather than direct -64.
            cmap = cmap.Replace("FFFFFFC0", "FFFF0001", StringComparison.Ordinal);
        }

        return new()
        {
            [0x68656164] = Convert.FromHexString("0001000000000000000000005F0F3CF5000003E80000000000000000000000000000000000000000000000000000000000000000000000"),
            [0x6D617870] = Convert.FromHexString("0001000000040000000000000000000000000000000000000000000000000000"),
            [0x68686561] = Convert.FromHexString("000100000000000000000000000000000000000000000000000000000000000000000002"),
            [0x686D7478] = Convert.FromHexString("01F4FFF602580014FFE20028"),
            [0x636D6170] = Convert.FromHexString(cmap),
        };
    }

    /// <summary>Wraps table fixtures in a bounds-correct standalone SFNT container.</summary>
    /// <param name="tables">The independent table bytes.</param>
    /// <returns>The complete synthetic font data.</returns>
    internal static byte[] CreateFont(Dictionary<uint, byte[]> tables)
    {
        var size = HeaderSize + (RecordSize * tables.Count);
        foreach (var table in tables.Values)
        {
            size = Align(size) + table.Length;
        }

        var bytes = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x00010000);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(CountPosition), (ushort)tables.Count);
        var offset = HeaderSize + (RecordSize * tables.Count);
        var entry = HeaderSize;
        foreach (var table in tables)
        {
            offset = Align(offset);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(entry), table.Key);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(entry + OffsetPosition), (uint)offset);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(entry + LengthPosition), (uint)table.Value.Length);
            table.Value.CopyTo(bytes, offset);
            offset += table.Value.Length;
            entry += RecordSize;
        }

        return bytes;
    }

    /// <summary>Rounds a table start up to four-byte alignment.</summary>
    /// <param name="offset">The unaligned start.</param>
    /// <returns>The aligned byte offset.</returns>
    private static int Align(int offset) => (offset + AlignmentMask) & ~AlignmentMask;
}
