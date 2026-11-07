// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks glyph header widths and malformed location boundaries.</summary>
public sealed class OpenTypeFontGlyphBoundsTests
{
    /// <summary>The glyph locations table tag.</summary>
    private const uint LocaTag = 0x6C6F6361;

    /// <summary>The glyph data table tag.</summary>
    private const uint GlyfTag = 0x676C7966;

    /// <summary>The font header table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>A one-contour glyph with horizontal bounds from -100 to 300.</summary>
    private const string BoundedGlyph = "0001FF9C0000012C0000";

    /// <summary>The location format offset in the font header.</summary>
    private const int LocationFormatOffset = 50;

    /// <summary>The glyph data format offset in the font header.</summary>
    private const int GlyphDataFormatOffset = 52;

    /// <summary>An arbitrary glyph data format value.</summary>
    private const short OtherGlyphDataFormat = 42;

    /// <summary>The expected width of the bounded glyph.</summary>
    private const int BoundedWidth = 400;

    /// <summary>The composite glyph index in the four-glyph fixture.</summary>
    private const ushort CompositeGlyphIndex = 2;

    /// <summary>The empty glyph index in the four-glyph fixture.</summary>
    private const ushort EmptyGlyphIndex = 3;

    /// <summary>The number of glyphs in the four-glyph fixture.</summary>
    private const ushort FixtureGlyphCount = 4;

    /// <summary>The size of a long location entry.</summary>
    private const int LongLocationSize = 4;

    /// <summary>Tests both location encodings and signed header widths, regardless of contour type.</summary>
    /// <param name="shortLocations">Whether locations are encoded as half offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReadsSignedGlyphHeaderWidths(bool shortLocations)
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(
            shortLocations,
            BoundedGlyph,
            "0000012C0000FF9C0000", // zero contours, 300 to -100
            "FFFF800000007FFF0000", // composite, full signed range
            string.Empty);
        var reader = Create(tables, FixtureGlyphCount);

        await Assert.That(reader.GetWidth(0)).IsEqualTo(BoundedWidth);
        await Assert.That(reader.GetWidth(1)).IsEqualTo(-BoundedWidth);
        await Assert.That(reader.GetWidth(CompositeGlyphIndex)).IsEqualTo(ushort.MaxValue);
        await Assert.That(reader.GetWidth(EmptyGlyphIndex)).IsEqualTo(0);
        await Assert.That(reader.GetWidth(FixtureGlyphCount)).IsEqualTo(0);
    }

    /// <summary>Checks that any nonzero location format is interpreted as long.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonzeroLocationFormatUsesLongEntries()
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(false, BoundedGlyph);
        BinaryPrimitives.WriteInt16BigEndian(tables[HeadTag].AsSpan(LocationFormatOffset), -1);
        BinaryPrimitives.WriteInt16BigEndian(tables[HeadTag].AsSpan(GlyphDataFormatOffset), OtherGlyphDataFormat);
        await Assert.That(Create(tables, 1).GetWidth(0)).IsEqualTo(BoundedWidth);
    }

    /// <summary>Checks missing tables and truncated location entries return zero.</summary>
    /// <param name="shortLocations">Whether locations are encoded as half offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task MissingOrTruncatedTablesReturnZero(bool shortLocations)
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(shortLocations, BoundedGlyph);
        var locations = tables[LocaTag];
        _ = tables.Remove(LocaTag);
        await Assert.That(Create(tables, 1).GetWidth(0)).IsEqualTo(0);
        tables[LocaTag] = locations;
        _ = tables.Remove(GlyfTag);
        await Assert.That(Create(tables, 1).GetWidth(0)).IsEqualTo(0);
        tables[GlyfTag] = Convert.FromHexString(BoundedGlyph);
        tables[LocaTag] = locations[..^1];
        await Assert.That(Create(tables, 1).GetWidth(0)).IsEqualTo(0);
    }

    /// <summary>Checks descending, out-of-range and short glyph intervals.</summary>
    /// <param name="start">The long location start.</param>
    /// <param name="end">The long location end.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8U, 4U)]
    [Arguments(0U, 11U)]
    [Arguments(0U, 9U)]
    [Arguments(0xFFFFFFFFU, 0xFFFFFFFFU)]
    public async Task InvalidGlyphIntervalsReturnZero(uint start, uint end)
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(false, BoundedGlyph);
        BinaryPrimitives.WriteUInt32BigEndian(tables[LocaTag], start);
        BinaryPrimitives.WriteUInt32BigEndian(tables[LocaTag].AsSpan(LongLocationSize), end);
        await Assert.That(Create(tables, 1).GetWidth(0)).IsEqualTo(0);
    }

    /// <summary>Checks CFF outlines fail explicitly instead of returning fabricated widths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CffFontsAreUnsupported()
    {
        var tables = OpenTypeGlyphGraphTests.CreateTables(false, BoundedGlyph);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x4F54544F);
        await Assert.That(() => OpenTypeFontGlyphBounds.Create(bytes, 1)).Throws<NotSupportedException>();
    }

    /// <summary>Creates a reader for a synthetic font.</summary>
    /// <param name="tables">The independent table contents.</param>
    /// <param name="glyphCount">The glyph count.</param>
    /// <returns>The bounds reader.</returns>
    private static OpenTypeFontGlyphBounds Create(Dictionary<uint, byte[]> tables, int glyphCount) =>
        OpenTypeFontGlyphBounds.Create(OpenTypeFontMetricsTests.CreateFont(tables), glyphCount);
}
