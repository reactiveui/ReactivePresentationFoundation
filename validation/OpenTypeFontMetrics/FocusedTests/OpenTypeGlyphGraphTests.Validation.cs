// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using static System.Windows.Media.OpenTypeGlyphGraph;

namespace RPF.Presentation.Tests;

/// <summary>Checks malformed records, resource boundaries and supported container layouts.</summary>
public sealed partial class OpenTypeGlyphGraphTests
{
    /// <summary>A triangle retaining two uninterpreted instruction bytes.</summary>
    private const string InstructedTriangle = "0001000000000064006400020002B0FF313327646464";

    /// <summary>Checks every caller-specified allocation/work budget independently.</summary>
    /// <param name="nodes">The unique-node limit.</param>
    /// <param name="points">The decoded-point limit.</param>
    /// <param name="components">The component-record limit.</param>
    /// <param name="instructions">The copied-instruction-byte limit.</param>
    /// <param name="depth">The component-edge path limit.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(1, 3, 1, 2, 1)]
    [Arguments(2, 2, 1, 2, 1)]
    [Arguments(2, 3, 0, 2, 1)]
    [Arguments(2, 3, 1, 1, 1)]
    [Arguments(2, 3, 1, 2, 0)]
    public async Task RejectsExhaustedResourceBudgets(int nodes, int points, int components, int instructions, int depth)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, InstructedTriangle, ComponentZero));
        var limits = new ReadLimits(nodes, points, components, instructions, depth);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 1, limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks exact budgets, including memoized nodes with multiple incoming edges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsExactResourceBudgetsAndChargesSharedDataOnce()
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, InstructedTriangle, ComponentZero));
        var exact = new ReadLimits(0x02, 0x03, 1, 0x02, 1);
        await Assert.That(OpenTypeGlyphGraph.Read(bytes, 1, exact).Glyphs.Count).IsEqualTo(0x02);
        var shared = CreateTables(false, Triangle, ComponentZero, ComponentZero, $"{CompositeHeader}002200010000000200020000");
        var sharedLimits = new ReadLimits(0x04, 0x03, 0x04, 0, 0x02);
        await Assert.That(OpenTypeGlyphGraph.Read(OpenTypeFontMetricsTests.CreateFont(shared), 0x03, sharedLimits).Glyphs.Count).IsEqualTo(0x04);
        var empty = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, string.Empty));
        await Assert.That(OpenTypeGlyphGraph.Read(empty, 0, new(1, 0, 0, 0, 0)).Glyphs.Count).IsEqualTo(1);
    }

    /// <summary>Checks invalid limit values before any traversal starts.</summary>
    /// <param name="nodes">The unique-node limit.</param>
    /// <param name="points">The point limit.</param>
    /// <param name="components">The component limit.</param>
    /// <param name="instructions">The instruction limit.</param>
    /// <param name="depth">The depth limit.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 0, 0, 0, 0)]
    [Arguments(1, -1, 0, 0, 0)]
    [Arguments(1, 0, -1, 0, 0)]
    [Arguments(1, 0, 0, -1, 0)]
    [Arguments(1, 0, 0, 0, -1)]
    public async Task RejectsInvalidLimitArguments(int nodes, int points, int components, int instructions, int depth)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, string.Empty));
        var limits = new ReadLimits(nodes, points, components, instructions, depth);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks root glyph indexing independently of the raw payload.</summary>
    /// <param name="root">The invalid root.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(1)]
    public async Task RejectsInvalidRootGlyph(int root)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, Triangle));
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, root, Limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks malformed simple/composite records without unbounded reads or allocations.</summary>
    /// <param name="glyph">The malformed raw glyph.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("00")]
    [Arguments("00010000000000640064")]
    [Arguments("00010000000000640064000200003903")]
    [Arguments("000100000000006400640002000039")]
    [Arguments("00010000000000640064000200003133276464")]
    [Arguments("0001000000000000000000000000B1")]
    [Arguments("00020000000000000000000000000000")]
    [Arguments("00000000000000000000FFFF")]
    [Arguments("00010001000000000000")]
    [Arguments(CompositeHeader)]
    [Arguments($"{CompositeHeader}001200000000")]
    [Arguments($"{CompositeHeader}004A00000000200030004000")]
    [Arguments($"{CompositeHeader}000000000000")]
    [Arguments($"{CompositeHeader}0002FFFF0000")]
    [Arguments($"{CompositeHeader}002200000000")]
    [Arguments($"{CompositeHeader}00820000000040002000E000")]
    [Arguments($"{CompositeHeader}010200000000FFFF")]
    public async Task RejectsMalformedGlyphRecords(string glyph)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, Triangle, glyph));
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 1, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks all nonempty truncations of complete simple and composite glyphs.</summary>
    /// <param name="composite">Whether to truncate the composite fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsEveryNonemptyTruncatedGlyph(bool composite)
    {
        var complete = Convert.FromHexString(composite ? $"{CompositeHeader}0122000000000002000000000002AABB" : Triangle);
        for (var length = 1; length < complete.Length; length++)
        {
            var glyph = Convert.ToHexString(complete.AsSpan(0, length));
            var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, Triangle, glyph));
            await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 1, Limits)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Checks required outline table companions.</summary>
    /// <param name="tag">The omitted table.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(HeadTag)]
    [Arguments(MaxpTag)]
    [Arguments(LocaTag)]
    [Arguments(GlyfTag)]
    public async Task RejectsMissingOutlineTables(uint tag)
    {
        var tables = CreateTables(false, Triangle);
        _ = tables.Remove(tag);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks long loca overflow/order and required profile/header identity.</summary>
    /// <param name="tag">The table to corrupt.</param>
    /// <param name="offset">The corruption byte offset.</param>
    /// <param name="replacement">The replacement bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(HeadTag, 0, "00020000")]
    [Arguments(HeadTag, 12, "00000000")]
    [Arguments(MaxpTag, 0, "00005000")]
    [Arguments(MaxpTag, 4, "0000")]
    [Arguments(LocaTag, 0, "00000015")]
    [Arguments(LocaTag, 4, "FFFFFFFF")]
    public async Task RejectsMalformedOutlineIndexOrProfile(uint tag, int offset, string replacement)
    {
        var tables = CreateTables(false, Triangle, ComponentZero);
        Convert.FromHexString(replacement).CopyTo(tables[tag], offset);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks the required trailing loca entry and divided-by-two short range validation.</summary>
    /// <param name="shortLocations">Whether the corrupted index is short.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RequiresCompleteBoundedLocationArray(bool shortLocations)
    {
        var tables = CreateTables(shortLocations, Triangle);
        tables[LocaTag] = tables[LocaTag][..^1];
        var truncated = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeGlyphGraph.Read(truncated, 0, Limits)).Throws<InvalidDataException>();
        if (!shortLocations)
        {
            return;
        }

        tables = CreateTables(true, Triangle);
        BinaryPrimitives.WriteUInt16BigEndian(tables[LocaTag], ushort.MaxValue);
        var overflow = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeGlyphGraph.Read(overflow, 0, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks unsupported location and glyph-data formats explicitly.</summary>
    /// <param name="offset">The format field offset.</param>
    /// <param name="value">The unsupported value.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(50, 2)]
    [Arguments(50, -1)]
    [Arguments(52, 1)]
    public async Task RejectsUnsupportedGlyphFormats(int offset, short value)
    {
        var tables = CreateTables(false, Triangle);
        BinaryPrimitives.WriteInt16BigEndian(tables[HeadTag].AsSpan(offset), value);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, Limits)).Throws<NotSupportedException>();
    }

    /// <summary>Checks that alternate outline containers never become fake empty glyphs.</summary>
    /// <param name="signature">The unsupported container signature.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x4F54544FU)]
    [Arguments(0x74746366U)]
    [Arguments(0x774F4646U)]
    public async Task RejectsUnsupportedOutlineContainers(uint signature)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(CreateTables(false, Triangle));
        BinaryPrimitives.WriteUInt32BigEndian(bytes, signature);
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, Limits)).Throws<NotSupportedException>();
    }
}
