// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using static System.Windows.Media.OpenTypeGlyphGraph;

namespace RPF.Presentation.Tests;

/// <summary>Checks raw glyph decoding against independently specified binary fixtures.</summary>
public sealed partial class OpenTypeGlyphGraphTests
{
    /// <summary>A three-point on-curve triangle using positive, negative and unchanged byte deltas.</summary>
    private const string Triangle = "0001000000000064006400020000313327646464";

    /// <summary>A two-point glyph using signed word deltas on both axes.</summary>
    private const string WordCoordinates = "0001FED4000000000190000100000101FED4012C0190FE70";

    /// <summary>A three-point glyph with zero deltas stored as one repeated flag.</summary>
    private const string RepeatedFlags = "00010000000000000000000200003902";

    /// <summary>A zero-contour header with no instruction-length field.</summary>
    private const string ZeroContourHeader = "00000000000000000000";

    /// <summary>The declared composite header, without its component records.</summary>
    private const string CompositeHeader = "FFFF0000000000640064";

    /// <summary>A composite referencing glyph zero at signed byte XY offsets.</summary>
    private const string ComponentZero = $"{CompositeHeader}00020000FF02";

    /// <summary>A composite referencing glyph one.</summary>
    private const string ComponentOne = $"{CompositeHeader}000200010000";

    /// <summary>The head table identifier.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The maximum-profile table identifier.</summary>
    private const uint MaxpTag = 0x6D617870;

    /// <summary>The glyph-location table identifier.</summary>
    private const uint LocaTag = 0x6C6F6361;

    /// <summary>The glyph-data table identifier.</summary>
    private const uint GlyfTag = 0x676C7966;

    /// <summary>The head location-format field offset.</summary>
    private const int LocationFormatOffset = 50;

    /// <summary>The maximum-profile glyph-count field offset.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The byte length of a loca short entry.</summary>
    private const int WordSize = 2;

    /// <summary>The byte length of a loca long entry.</summary>
    private const int DoubleWordSize = 4;

    /// <summary>The fixture unique-node budget.</summary>
    private const int FixtureNodes = 100;

    /// <summary>The fixture decoded-point budget.</summary>
    private const int FixturePoints = 100_000;

    /// <summary>The fixture component-record budget.</summary>
    private const int FixtureComponents = 100;

    /// <summary>The fixture instruction-byte budget.</summary>
    private const int FixtureInstructions = 1024;

    /// <summary>The fixture maximum graph path length.</summary>
    private const int FixtureDepth = 100;

    /// <summary>The triangle's declared maximum coordinate.</summary>
    private const short TriangleExtent = 100;

    /// <summary>Gets independent generous budgets for small binary fixtures.</summary>
    private static ReadLimits Limits => new(FixtureNodes, FixturePoints, FixtureComponents, FixtureInstructions, FixtureDepth);

    /// <summary>Checks both location formats and all byte-delta flag meanings.</summary>
    /// <param name="shortLocations">Whether to use divided-by-two short loca entries.</param>
    /// <param name="point">The point index.</param>
    /// <param name="x">The expected design-unit x coordinate.</param>
    /// <param name="y">The expected design-unit y coordinate.</param>
    /// <param name="flags">The expected logical flag byte.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0, 0, 0, 0x31)]
    [Arguments(false, 1, 100, 0, 0x33)]
    [Arguments(false, 2, 0, 100, 0x27)]
    [Arguments(true, 0, 0, 0, 0x31)]
    [Arguments(true, 1, 100, 0, 0x33)]
    [Arguments(true, 2, 0, 100, 0x27)]
    public async Task ReadsShortAndLongLocationsWithByteDeltas(bool shortLocations, int point, int x, int y, int flags)
    {
        var graph = Read(0, shortLocations, Triangle);
        var glyph = graph.Glyphs[0];
        await Assert.That(graph.RootGlyphId).IsEqualTo((ushort)0);
        await Assert.That(glyph.ContourCount).IsEqualTo((short?)1);
        await Assert.That(glyph.Bounds).IsEqualTo(new GlyphBounds(0, 0, TriangleExtent, TriangleExtent));
        await Assert.That(glyph.ContourEnds[0]).IsEqualTo((ushort)0x02);
        await Assert.That(glyph.Points[point]).IsEqualTo(new(x, y, (byte)flags));
    }

    /// <summary>Checks signed word delta accumulation without wrapping coordinates.</summary>
    /// <param name="point">The point index.</param>
    /// <param name="x">The expected x coordinate.</param>
    /// <param name="y">The expected y coordinate.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, -300, 400)]
    [Arguments(1, 0, 0)]
    public async Task AccumulatesSignedWordDeltas(int point, int x, int y)
    {
        var glyph = Read(0, false, WordCoordinates).Glyphs[0];
        await Assert.That(glyph.Points[point]).IsEqualTo(new(x, y, 1));
    }

    /// <summary>Checks exact additional-repeat semantics and off-curve state preservation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExpandsRepeatedFlagsAndRetainsOffCurvePoints()
    {
        var repeated = Read(0, false, RepeatedFlags).Glyphs[0];
        await Assert.That(repeated.Points.Count).IsEqualTo(0x03);
        await Assert.That(repeated.Points[0]).IsEqualTo(new(0, 0, 0x31));
        await Assert.That(repeated.Points[0]).IsEqualTo(repeated.Points[0x02]);
        var offCurve = Read(0, false, "0001000000000064006400020000313227646464").Glyphs[0];
        await Assert.That(offCurve.Points[1].Flags).IsEqualTo((byte)0x32);
        await Assert.That(offCurve.Points.Count).IsEqualTo(0x03);
        var noAdditional = Read(0, false, "00010000000000000000000000003900").Glyphs[0];
        await Assert.That(noAdditional.Points.Count).IsEqualTo(1);
    }

    /// <summary>Distinguishes missing glyph data from zero-contour headers with optional instructions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesEmptyAndZeroContourGlyphDistinction()
    {
        var empty = Read(0, false, string.Empty).Glyphs[0];
        var header = Read(0, false, ZeroContourHeader).Glyphs[0];
        var instructed = Read(0, false, $"{ZeroContourHeader}0002AABB").Glyphs[0];
        var padded = Read(0, false, $"{ZeroContourHeader}00").Glyphs[0];
        await Assert.That(empty.ContourCount).IsNull();
        await Assert.That(empty.Bounds).IsNull();
        await Assert.That(header.ContourCount).IsEqualTo((short?)0);
        await Assert.That(header.Instructions.Count).IsEqualTo(0);
        await Assert.That(instructed.Instructions[0]).IsEqualTo((byte)0xAA);
        await Assert.That(instructed.Instructions[1]).IsEqualTo((byte)0xBB);
        await Assert.That(padded.Instructions.Count).IsEqualTo(0);
    }

    /// <summary>Checks copied simple instruction bytes and instruction-length validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsSimpleInstructionsWithoutExecution()
    {
        var glyph = Read(0, false, "0001000000000064006400020002B0FF313327646464").Glyphs[0];
        await Assert.That(glyph.Instructions.Count).IsEqualTo(0x02);
        await Assert.That(glyph.Instructions[0]).IsEqualTo((byte)0xB0);
        await Assert.That(glyph.Instructions[1]).IsEqualTo((byte)0xFF);
        await Assert.That(glyph.Points[1].X).IsEqualTo((int)TriangleExtent);
    }

    /// <summary>Checks graph ownership and read-only collection surfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnsRawGraphDataAndExposesImmutableCollections()
    {
        var tables = CreateTables(false, Triangle, ComponentZero, string.Empty, string.Empty);
        foreach (var pair in OpenTypeFontMetricsTests.CreateTables("bmp"))
        {
            _ = tables.TryAdd(pair.Key, pair.Value);
        }

        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var source = new OpenTypeFontData(new("file:///snapshot.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        var graph = source.ReadGlyphGraph(1, Limits);
        Array.Clear(bytes);
        await Assert.That(graph.Glyphs[0].Points[1].X).IsEqualTo((int)TriangleExtent);
        await Assert.That(() => ((IDictionary<ushort, Glyph>)graph.Glyphs).Clear()).Throws<NotSupportedException>();
        await Assert.That(() => ((IList<GlyphPoint>)graph.Glyphs[0].Points).Clear()).Throws<NotSupportedException>();
        await Assert.That(() => ((IList<Component>)graph.Glyphs[1].Components).Clear()).Throws<NotSupportedException>();
    }

    /// <summary>Wraps raw glyphs in independently encoded location entries and required headers.</summary>
    /// <param name="shortLocations">Whether offsets are word-sized and divided by two.</param>
    /// <param name="glyphs">The raw glyph hexadecimal fixtures.</param>
    /// <returns>The four required TrueType outline tables.</returns>
    internal static Dictionary<uint, byte[]> CreateTables(bool shortLocations, params string[] glyphs)
    {
        var original = OpenTypeFontMetricsTests.CreateTables("bmp");
        var head = original[HeadTag];
        var maxp = original[MaxpTag];
        BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(LocationFormatOffset), shortLocations ? (ushort)0 : (ushort)1);
        BinaryPrimitives.WriteUInt16BigEndian(maxp.AsSpan(GlyphCountOffset), checked((ushort)glyphs.Length));
        using var data = new MemoryStream();
        var offsets = new int[glyphs.Length + 1];
        for (var i = 0; i < glyphs.Length; i++)
        {
            data.Write(Convert.FromHexString(glyphs[i]));
            if (shortLocations && (data.Length & 1) != 0)
            {
                data.WriteByte(0);
            }

            offsets[i + 1] = checked((int)data.Length);
        }

        var width = shortLocations ? WordSize : DoubleWordSize;
        var loca = new byte[offsets.Length * width];
        for (var i = 0; i < offsets.Length; i++)
        {
            if (shortLocations)
            {
                BinaryPrimitives.WriteUInt16BigEndian(loca.AsSpan(i * width), checked((ushort)(offsets[i] / WordSize)));
            }
            else
            {
                BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(i * width), (uint)offsets[i]);
            }
        }

        return new() { [HeadTag] = head, [MaxpTag] = maxp, [LocaTag] = loca, [GlyfTag] = data.ToArray() };
    }

    /// <summary>Reads independent raw glyph fixtures.</summary>
    /// <param name="root">The requested glyph.</param>
    /// <param name="shortLocations">Whether to use short loca offsets.</param>
    /// <param name="glyphs">The raw glyph bodies.</param>
    /// <returns>The bounded raw graph.</returns>
    private static OpenTypeGlyphGraph Read(int root, bool shortLocations, params string[] glyphs) =>
        OpenTypeGlyphGraph.Read(OpenTypeFontMetricsTests.CreateFont(CreateTables(shortLocations, glyphs)), root, Limits);
}
