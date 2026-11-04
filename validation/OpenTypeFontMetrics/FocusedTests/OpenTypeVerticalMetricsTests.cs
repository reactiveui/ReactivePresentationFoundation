// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks independently specified vertical table layouts and failure boundaries.</summary>
public sealed class OpenTypeVerticalMetricsTests
{
    /// <summary>The maxp table tag.</summary>
    private const uint MaxpTag = 0x6D617870;

    /// <summary>The vhea table tag.</summary>
    private const uint VheaTag = 0x76686561;

    /// <summary>The vmtx table tag.</summary>
    private const uint VmtxTag = 0x766D7478;

    /// <summary>The fixture glyph count.</summary>
    private const int GlyphCount = 4;

    /// <summary>The long metric count in the compressed fixture.</summary>
    private const int CompressedMetricCount = 2;

    /// <summary>The line-gap field offset.</summary>
    private const int LineGapOffset = 8;

    /// <summary>The maximum advance field offset.</summary>
    private const int AdvanceMaxOffset = 10;

    /// <summary>The long metric count field offset.</summary>
    private const int MetricCountOffset = 34;

    /// <summary>The maxp glyph-count field offset.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The byte size of a bearing.</summary>
    private const int BearingLength = 2;

    /// <summary>The byte size of a long metric.</summary>
    private const int LongMetricLength = 4;

    /// <summary>The fixture raw ascent.</summary>
    private const short ExpectedAscent = 500;

    /// <summary>The fixture raw descent.</summary>
    private const short ExpectedDescent = -500;

    /// <summary>The fixture declared minimum bottom bearing.</summary>
    private const short ExpectedMinimumBottom = -100;

    /// <summary>The fixture declared maximum vertical extent.</summary>
    private const short ExpectedMaximumExtent = 2000;

    /// <summary>The fixture compressed maximum advance.</summary>
    private const ushort ExpectedMaximumAdvance = 1200;

    /// <summary>Checks exact vhea versions and version-dependent raw line fields.</summary>
    /// <param name="version">The header version.</param>
    /// <param name="lineGap">The raw line gap.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x00010000U, 0)]
    [Arguments(0x00011000U, -20)]
    public async Task ReadsVersionedRawHeader(uint version, short lineGap)
    {
        var metrics = OpenTypeVerticalMetrics.Parse(Font(CreateTables(version, lineGap)));
        await Assert.That(metrics).IsNotNull();
        var header = metrics!.Header;
        await Assert.That(header.Version).IsEqualTo(version);
        await Assert.That(header.Ascent).IsEqualTo(ExpectedAscent);
        await Assert.That(header.Descent).IsEqualTo(ExpectedDescent);
        await Assert.That(header.LineGap).IsEqualTo(lineGap);
        await Assert.That(header.AdvanceHeightMax).IsEqualTo(ExpectedMaximumAdvance);
        await Assert.That(header.MinTopSideBearing).IsEqualTo(short.MinValue);
        await Assert.That(header.MinBottomSideBearing).IsEqualTo(ExpectedMinimumBottom);
        await Assert.That(header.YMaxExtent).IsEqualTo(ExpectedMaximumExtent);
    }

    /// <summary>Checks all-long, compressed and single-long arrays, including signed extremes.</summary>
    /// <param name="layout">The fixture array layout.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="advance">The independent expected advance.</param>
    /// <param name="bearing">The independent expected bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("compressed", 0, 1000, -10)]
    [Arguments("compressed", 1, 1200, 20)]
    [Arguments("compressed", 2, 1200, -32_768)]
    [Arguments("compressed", 3, 1200, 32_767)]
    [Arguments("one", 0, 65_535, -1)]
    [Arguments("one", 1, 65_535, 0)]
    [Arguments("one", 2, 65_535, 1)]
    [Arguments("one", 3, 65_535, -32_768)]
    [Arguments("full", 0, 0, 0)]
    [Arguments("full", 1, 1, -1)]
    [Arguments("full", 2, 65_535, -32_768)]
    [Arguments("full", 3, 2, 32_767)]
    public async Task ReadsCompleteExpandedVerticalMetrics(string layout, int glyph, int advance, int bearing)
    {
        var metrics = OpenTypeVerticalMetrics.Parse(Font(CreateTables(layout: layout)));
        await Assert.That(metrics).IsNotNull();
        await Assert.That(metrics!.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(metrics.GetAdvanceHeight(glyph)).IsEqualTo((ushort)advance);
        await Assert.That(metrics.GetTopSideBearing(glyph)).IsEqualTo((short)bearing);
    }

    /// <summary>Checks the CFF maximum-profile variant independently of horizontal tables.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportsCffMaximumProfilePrefix()
    {
        var tables = CreateTables();
        tables[MaxpTag] = Convert.FromHexString("000050000004");
        var bytes = Font(tables);
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x4F54544F);
        await Assert.That(OpenTypeVerticalMetrics.Parse(bytes)!.GlyphCount).IsEqualTo(GlyphCount);
    }

    /// <summary>Checks bounded expansion at the largest representable nonzero glyph count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportsMaximumGlyphCountWithOneLongMetric()
    {
        var tables = CreateTables(layout: "one");
        BinaryPrimitives.WriteUInt16BigEndian(tables[MaxpTag].AsSpan(GlyphCountOffset), ushort.MaxValue);
        var expanded = new byte[LongMetricLength + (BearingLength * (ushort.MaxValue - 1))];
        BinaryPrimitives.WriteUInt16BigEndian(expanded, ushort.MaxValue);
        tables[VmtxTag] = expanded;
        var metrics = OpenTypeVerticalMetrics.Parse(Font(tables));
        await Assert.That(metrics!.GlyphCount).IsEqualTo((int)ushort.MaxValue);
        await Assert.That(metrics.GetAdvanceHeight(ushort.MaxValue - 1)).IsEqualTo(ushort.MaxValue);
        await Assert.That(metrics.GetTopSideBearing(ushort.MaxValue - 1)).IsEqualTo((short)0);
    }

    /// <summary>Checks absent tables and source-backed immutable arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesAbsenceAndOwnedSnapshotValues()
    {
        var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
        var original = Font(tables);
        var source = new OpenTypeFontData(new("file:///snapshot.ttf"), original, OpenTypeFontMetrics.Parse(original));
        await Assert.That(source.ReadVerticalMetrics()).IsNull();
        foreach (var pair in CreateTables())
        {
            tables[pair.Key] = pair.Value;
        }

        var bytes = Font(tables);
        source = new(new("file:///snapshot.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        var metrics = source.ReadVerticalMetrics();
        Array.Clear(bytes);
        await Assert.That(metrics!.GetAdvanceHeight(1)).IsEqualTo(ExpectedMaximumAdvance);
        await Assert.That(() => metrics.GetAdvanceHeight(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => metrics.GetAdvanceHeight(GlyphCount)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => metrics.GetTopSideBearing(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => metrics.GetTopSideBearing(GlyphCount)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Rejects orphaned vertical tables and missing required glyph counts.</summary>
    /// <param name="removed">The removed table.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(VheaTag)]
    [Arguments(VmtxTag)]
    [Arguments(MaxpTag)]
    public async Task RejectsMissingRequiredCompanionTable(uint removed)
    {
        var tables = CreateTables();
        _ = tables.Remove(removed);
        var bytes = Font(tables);
        await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks every incomplete vhea or compressed vmtx table.</summary>
    /// <param name="tag">The table to truncate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(VheaTag)]
    [Arguments(VmtxTag)]
    public async Task RejectsEveryTruncatedVerticalTable(uint tag)
    {
        var complete = CreateTables()[tag];
        for (var length = 0; length < complete.Length; length++)
        {
            var tables = CreateTables();
            tables[tag] = complete[..length];
            var bytes = Font(tables);
            await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Checks reserved fields, metric format and invalid metric cardinalities.</summary>
    /// <param name="offset">The header corruption offset.</param>
    /// <param name="replacement">The malformed word.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(24, "0001")]
    [Arguments(26, "0001")]
    [Arguments(28, "0001")]
    [Arguments(30, "0001")]
    [Arguments(32, "0001")]
    [Arguments(34, "0000")]
    [Arguments(34, "0005")]
    public async Task RejectsMalformedHeaderFields(int offset, string replacement)
    {
        var tables = CreateTables();
        Convert.FromHexString(replacement).CopyTo(tables[VheaTag], offset);
        var bytes = Font(tables);
        await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks the reserved line gap in version 1.0.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsNonzeroVersionOneReservedLineGap()
    {
        var bytes = Font(CreateTables(0x00010000, 1));
        await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that similar-looking unsupported version encodings are not guessed.</summary>
    /// <param name="version">The unsupported version.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x00010001U)]
    [Arguments(0x00011999U)]
    [Arguments(0x00020000U)]
    public async Task RejectsUnknownHeaderVersion(uint version)
    {
        var bytes = Font(CreateTables(version));
        await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<NotSupportedException>();
    }

    /// <summary>Checks truncated, unsupported and zero-count maximum profiles.</summary>
    /// <param name="profile">The malformed profile.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("00005000")]
    [Arguments("000050000000")]
    [Arguments("000100000004")]
    [Arguments("000200000004")]
    public async Task RejectsMalformedMaximumProfile(string profile)
    {
        var tables = CreateTables();
        tables[MaxpTag] = Convert.FromHexString(profile);
        var bytes = Font(tables);
        await Assert.That(() => OpenTypeVerticalMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Builds independent raw maxp, vhea and vmtx fixtures.</summary>
    /// <param name="version">The header version.</param>
    /// <param name="lineGap">The raw version-dependent gap.</param>
    /// <param name="layout">The encoded metric layout.</param>
    /// <returns>The three-table fixture without horizontal or outline dependencies.</returns>
    private static Dictionary<uint, byte[]> CreateTables(uint version = 0x00011000, short lineGap = 0, string layout = "compressed")
    {
        var header = Convert.FromHexString("0001100001F4FE0C000004B08000FF9C07D0000000010000000000000000000000000002");
        BinaryPrimitives.WriteUInt32BigEndian(header, version);
        BinaryPrimitives.WriteInt16BigEndian(header.AsSpan(LineGapOffset), lineGap);
        var (count, encoded, maximum) = layout switch
        {
            "one" => (1, "FFFFFFFF000000018000", ushort.MaxValue),
            "full" => (GlyphCount, "000000000001FFFFFFFF800000027FFF", ushort.MaxValue),
            _ => (CompressedMetricCount, "03E8FFF604B0001480007FFF", ExpectedMaximumAdvance),
        };
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(MetricCountOffset), (ushort)count);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(AdvanceMaxOffset), maximum);
        return new()
        {
            [MaxpTag] = OpenTypeFontMetricsTests.CreateTables("bmp")[MaxpTag],
            [VheaTag] = header,
            [VmtxTag] = Convert.FromHexString(encoded),
        };
    }

    /// <summary>Wraps the independently specified tables in a standalone SFNT.</summary>
    /// <param name="tables">The table fixture.</param>
    /// <returns>The complete SFNT bytes.</returns>
    private static byte[] Font(Dictionary<uint, byte[]> tables) => OpenTypeFontMetricsTests.CreateFont(tables);
}
