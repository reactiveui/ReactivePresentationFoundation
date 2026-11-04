// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using static System.Windows.Media.OpenTypeGlyphGraph;
using static System.Windows.Media.OpenTypeGlyphOutline;

namespace RPF.Presentation.Tests;

/// <summary>Checks exact unhinted line/quadratic contour construction.</summary>
public sealed partial class OpenTypeGlyphOutlineTests
{
    /// <summary>The decoded graph node/path capacity for deep finite-arithmetic fixtures.</summary>
    private const int GraphCapacity = 2048;

    /// <summary>The total decoded/assembled point budget for test fixtures.</summary>
    private const int PointCapacity = 100_000;

    /// <summary>The processed component-record capacity.</summary>
    private const int ComponentCapacity = 4096;

    /// <summary>The instruction-byte capacity.</summary>
    private const int InstructionCapacity = 1024;

    /// <summary>The total cached contour capacity.</summary>
    private const int ContourCapacity = 10_000;

    /// <summary>The byte size of a word.</summary>
    private const int WordSize = 2;

    /// <summary>The continuation flag used by the independent component fixture encoder.</summary>
    private const ushort MoreComponentsFlag = 0x0020;

    /// <summary>The triangle coordinate extent.</summary>
    private const int TriangleExtent = 100;

    /// <summary>Gets independent raw graph parsing limits.</summary>
    private static ReadLimits RawLimits => new(GraphCapacity, PointCapacity, ComponentCapacity, InstructionCapacity, GraphCapacity);

    /// <summary>Gets generous but explicit intermediate storage/output budgets.</summary>
    private static ExpansionLimits Limits => new(PointCapacity, ContourCapacity, PointCapacity, ComponentCapacity, GraphCapacity);

    /// <summary>Gets the exact raw identity transform.</summary>
    private static ComponentTransform Identity => new(0x4000, 0, 0, 0x4000);

    /// <summary>Checks closed ordinary on-curve contour commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertsOnCurveTriangleToClosedLineCommands()
    {
        var outline = Outline(0, Triangle());
        await Assert.That(outline.Contours.Count).IsEqualTo(1);
        var contour = outline.Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(0, 0));
        await Assert.That(contour.Segments.Count).IsEqualTo(0x02);
        await Assert.That(contour.Segments[0].Kind).IsEqualTo(SegmentKind.Line);
        await Assert.That(contour.Segments[0].End).IsEqualTo(new(TriangleExtent, 0));
        await Assert.That(contour.Segments[1].End).IsEqualTo(new(0, TriangleExtent));
    }

    /// <summary>Checks ordinary off-curve controls without converting quadratics to approximated lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertsOnOffOnPointsToOneQuadratic()
    {
        var outline = Outline(0, Simple([P(0, 0), P(0x32, TriangleExtent, false), P(TriangleExtent, 0)]));
        var contour = outline.Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(0, 0));
        await Assert.That(contour.Segments.Count).IsEqualTo(1);
        await Assert.That(contour.Segments[0]).IsEqualTo(new(SegmentKind.Quadratic, new(0x32, TriangleExtent), new(TriangleExtent, 0)));
    }

    /// <summary>Checks an off-curve start using the final on-curve point as its start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartsAtFinalOnCurvePointAndAddsImpliedMidpoint()
    {
        var contour = Outline(0, Simple([P(0, TriangleExtent, false), P(TriangleExtent, TriangleExtent, false), P(TriangleExtent, 0)])).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(TriangleExtent, 0));
        await Assert.That(contour.Segments.Count).IsEqualTo(0x02);
        await Assert.That(contour.Segments[0]).IsEqualTo(new(SegmentKind.Quadratic, new(0, TriangleExtent), new(0x32, TriangleExtent)));
        await Assert.That(contour.Segments[1]).IsEqualTo(new(SegmentKind.Quadratic, new(TriangleExtent, TriangleExtent), contour.Start));
    }

    /// <summary>Checks an all-off-curve closed contour and midpoint closure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertsAllOffCurvePointsWithImpliedStartAndClosure()
    {
        var contour = Outline(0, Simple([P(0, 0, false), P(TriangleExtent, 0, false), P(0, TriangleExtent, false)])).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(0, 0x32));
        await Assert.That(contour.Segments.Count).IsEqualTo(0x03);
        await Assert.That(contour.Segments[0]).IsEqualTo(new(SegmentKind.Quadratic, new(0, 0), new(0x32, 0)));
        await Assert.That(contour.Segments[1]).IsEqualTo(new(SegmentKind.Quadratic, new(TriangleExtent, 0), new(0x32, 0x32)));
        await Assert.That(contour.Segments[0x02]).IsEqualTo(new(SegmentKind.Quadratic, new(0, TriangleExtent), contour.Start));
    }

    /// <summary>Checks singleton degeneracies without inventing visible geometry.</summary>
    /// <param name="onCurve">Whether the sole point is on-curve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreservesSingletonContourMathematics(bool onCurve)
    {
        var contour = Outline(0, Simple([P(TriangleExtent, TriangleExtent, onCurve)])).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(TriangleExtent, TriangleExtent));
        await Assert.That(contour.Segments.Count).IsEqualTo(onCurve ? 0 : 1);
    }

    /// <summary>Checks final off-curve closure and empty glyph data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosesFinalOffCurveControlAndPreservesEmptyOutlines()
    {
        var contour = Outline(0, Simple([P(0, 0), P(TriangleExtent, TriangleExtent, false)])).Contours[0];
        await Assert.That(contour.Segments.Count).IsEqualTo(1);
        await Assert.That(contour.Segments[0]).IsEqualTo(new(SegmentKind.Quadratic, new(TriangleExtent, TriangleExtent), contour.Start));
        await Assert.That(Outline(0, string.Empty).Contours.Count).IsEqualTo(0);
        await Assert.That(Outline(0, "00000000000000000000").Contours.Count).IsEqualTo(0);
    }

    /// <summary>Preserves independent contour order and opposing winding directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsMultipleContourBoundariesAndWindingOrder()
    {
        var glyph = Simple(
            [P(0, 0), P(0, TriangleExtent), P(TriangleExtent, TriangleExtent), P(TriangleExtent, 0), P(0x19, 0x19), P(0x4B, 0x19), P(0x4B, 0x4B), P(0x19, 0x4B)],
            0x03,
            0x07);
        var outline = Outline(0, glyph);
        await Assert.That(outline.Contours.Count).IsEqualTo(0x02);
        await Assert.That(outline.Contours[0].Segments[0].End).IsEqualTo(new(0, TriangleExtent));
        await Assert.That(outline.Contours[1].Start).IsEqualTo(new(0x19, 0x19));
        await Assert.That(outline.Contours[1].Segments[0].End).IsEqualTo(new(0x4B, 0x19));
    }

    /// <summary>Reads and assembles independent binary glyph fixtures.</summary>
    /// <param name="root">The root glyph.</param>
    /// <param name="glyphs">The encoded glyph bodies.</param>
    /// <returns>The immutable contour output.</returns>
    private static OpenTypeGlyphOutline Outline(int root, params string[] glyphs) => OpenTypeGlyphOutline.Create(Graph(root, glyphs), Limits);

    /// <summary>Reads a raw graph using separate graph-decoding budgets.</summary>
    /// <param name="root">The root glyph.</param>
    /// <param name="glyphs">The independently encoded glyph bodies.</param>
    /// <returns>The validated raw graph.</returns>
    private static OpenTypeGlyphGraph Graph(int root, params string[] glyphs) =>
        OpenTypeGlyphGraph.Read(OpenTypeFontMetricsTests.CreateFont(OpenTypeGlyphGraphTests.CreateTables(false, glyphs)), root, RawLimits);

    /// <summary>Creates one independently specified raw point.</summary>
    /// <param name="x">The design-unit x coordinate.</param>
    /// <param name="y">The design-unit y coordinate.</param>
    /// <param name="onCurve">Whether the point is on the curve.</param>
    /// <returns>The raw point.</returns>
    private static GlyphPoint P(int x, int y, bool onCurve = true) => new(x, y, onCurve ? (byte)1 : (byte)0);

    /// <summary>Creates the ordinary on-curve triangle.</summary>
    /// <returns>The independently encoded simple glyph.</returns>
    private static string Triangle() => Simple([P(0, 0), P(TriangleExtent, 0), P(0, TriangleExtent)]);

    /// <summary>Encodes fixture coordinates using only full signed-word deltas.</summary>
    /// <param name="points">The independent expected raw coordinates.</param>
    /// <param name="ends">The contour endpoint indices, or one complete contour by default.</param>
    /// <returns>The binary glyph in hexadecimal.</returns>
    private static string Simple(GlyphPoint[] points, params ushort[] ends)
    {
        if (ends.Length == 0)
        {
            ends = [checked((ushort)(points.Length - 1))];
        }

        var xmin = points[0].X;
        var ymin = points[0].Y;
        var xmax = xmin;
        var ymax = ymin;
        foreach (var point in points)
        {
            xmin = Math.Min(xmin, point.X);
            ymin = Math.Min(ymin, point.Y);
            xmax = Math.Max(xmax, point.X);
            ymax = Math.Max(ymax, point.Y);
        }

        using var bytes = new MemoryStream();
        WriteWord(bytes, ends.Length);
        WriteWord(bytes, xmin);
        WriteWord(bytes, ymin);
        WriteWord(bytes, xmax);
        WriteWord(bytes, ymax);
        foreach (var end in ends)
        {
            WriteWord(bytes, end);
        }

        WriteWord(bytes, 0);
        foreach (var point in points)
        {
            bytes.WriteByte(point.Flags);
        }

        var previous = 0;
        foreach (var point in points)
        {
            WriteWord(bytes, point.X - previous);
            previous = point.X;
        }

        previous = 0;
        foreach (var point in points)
        {
            WriteWord(bytes, point.Y - previous);
            previous = point.Y;
        }

        return Convert.ToHexString(bytes.ToArray());
    }

    /// <summary>Writes one fixture word in network byte order.</summary>
    /// <param name="stream">The fixture output.</param>
    /// <param name="value">The signed coordinate or unsigned field value.</param>
    private static void WriteWord(Stream stream, int value)
    {
        Span<byte> word = stackalloc byte[WordSize];
        BinaryPrimitives.WriteUInt16BigEndian(word, unchecked((ushort)value));
        stream.Write(word);
    }

    /// <summary>Creates a component with explicit signed-XY placement and optional raw matrix.</summary>
    /// <param name="glyph">The child glyph.</param>
    /// <param name="x">The x offset.</param>
    /// <param name="y">The y offset.</param>
    /// <param name="flags">The caller-selected transform and placement flags.</param>
    /// <param name="transform">The raw fixed-point matrix, or identity.</param>
    /// <returns>The fixture component.</returns>
    private static Component Xy(ushort glyph, int x, int y, ushort flags = 0x0003, ComponentTransform? transform = null) => new(flags, glyph, x, y, transform ?? Identity);

    /// <summary>Serializes component records without computing expected outline coordinates.</summary>
    /// <param name="components">The independent raw component definitions.</param>
    /// <returns>The encoded composite glyph.</returns>
    private static string Composite(params Component[] components)
    {
        using var bytes = new MemoryStream();
        bytes.Write(Convert.FromHexString("FFFF0000000000640064"));
        for (var i = 0; i < components.Length; i++)
        {
            var component = components[i];
            var flags = (ushort)((component.Flags & ~MoreComponentsFlag) | (i < components.Length - 1 ? MoreComponentsFlag : 0));
            WriteWord(bytes, flags);
            WriteWord(bytes, component.GlyphId);
            if ((flags & 1) != 0)
            {
                WriteWord(bytes, component.Argument1);
                WriteWord(bytes, component.Argument2);
            }
            else
            {
                bytes.WriteByte(unchecked((byte)component.Argument1));
                bytes.WriteByte(unchecked((byte)component.Argument2));
            }

            WriteMatrix(bytes, flags, component.Transform);
        }

        return Convert.ToHexString(bytes.ToArray());
    }

    /// <summary>Writes one selected raw transform layout.</summary>
    /// <param name="stream">The fixture output.</param>
    /// <param name="flags">The component layout flags.</param>
    /// <param name="matrix">The independently defined raw matrix.</param>
    private static void WriteMatrix(Stream stream, ushort flags, ComponentTransform matrix)
    {
        if ((flags & 0x0008) != 0)
        {
            WriteWord(stream, matrix.XScale);
            return;
        }

        if ((flags & 0x0040) != 0)
        {
            WriteWord(stream, matrix.XScale);
            WriteWord(stream, matrix.YScale);
            return;
        }

        if ((flags & 0x0080) == 0)
        {
            return;
        }

        WriteWord(stream, matrix.XScale);
        WriteWord(stream, matrix.Scale01);
        WriteWord(stream, matrix.Scale10);
        WriteWord(stream, matrix.YScale);
    }
}
