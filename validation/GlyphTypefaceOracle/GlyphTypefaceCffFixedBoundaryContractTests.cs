// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;
using static RPF.FontOracle.GlyphTypefaceCffContractTests;

namespace RPF.FontOracle;

/// <summary>Exercises the signed Type 2 coordinate and width boundaries through public glyph APIs.</summary>
public sealed class GlyphTypefaceCffFixedBoundaryContractTests
{
    /// <summary>The number of ticks per Type 2 design unit.</summary>
    private const int TicksPerUnit = 65_536;

    /// <summary>The smallest positive signed 16.16 value.</summary>
    private const double Tick = 1D / TicksPerUnit;

    /// <summary>The largest signed 16.16 value.</summary>
    private const double Maximum = short.MaxValue + 1 - Tick;

    /// <summary>Relative coordinates and selected widths wrap, then a uniform matrix scales them with saturation.</summary>
    /// <param name="unitsPerEm">The head table's design units per em.</param>
    /// <param name="factor">The explicit uniform matrix multiplier, or null for the implicit matrix.</param>
    /// <param name="startX">The initial horizontal coordinate.</param>
    /// <param name="startY">The initial vertical coordinate.</param>
    /// <param name="width">The optional explicit charstring width.</param>
    /// <param name="dictionaryWidth">The Private DICT nominal or default width.</param>
    /// <param name="advance">The native horizontal advance in unsigned design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000, null, short.MaxValue + Tick, short.MinValue, 300, 0, 300)]
    [Arguments(1000, null, short.MinValue + Tick, short.MaxValue + Tick, 30_000, 20_000, 50_000)]
    [Arguments(1000, null, Maximum, Maximum, -30_000, -20_000, 15_536)]
    [Arguments(1000, null, 0, 0, -.5 - Tick, 0, 65_535)]
    [Arguments(1000, .25, Maximum, short.MinValue, 30_000, 20_000, 61_652)]
    [Arguments(1000, .5, short.MinValue + Tick, short.MaxValue + Tick, 20_000, 20_000, 52_768)]
    [Arguments(1000, .5, 0, 0, -30_000, -20_000, 7_768)]
    [Arguments(16, .75, Maximum, short.MinValue, 30_000, 20_000, 53_884)]
    [Arguments(1000, 1, short.MaxValue + Tick, short.MinValue, Maximum, 0, 32_768)]
    [Arguments(1000, 1.5, Maximum, short.MinValue, -30_000, -20_000, 23_304)]
    [Arguments(1000, 2, short.MinValue + Tick, Maximum, -16_384, 0, 32_768)]
    [Arguments(1000, 2, -8192, 8192, 16_384, 0, 32_768)]
    [Arguments(1000, 4, 8192, -8192, 8192, 0, 32_768)]
    [Arguments(1000, 4, -8192, 8192, -8192, 0, 32_768)]
    [Arguments(13_107, 4, 8192 - Tick, -8192 - Tick, Maximum, 0, 32_768)]
    [Arguments(1000, 4, -8192, 8192, null, -8192, 32_768)]
    [Arguments(1000, 4, 8192, -8192, null, 8192, 32_768)]
    public async Task FixedBoundariesPreserveOutlineAndMetrics(int unitsPerEm, double? factor, double startX, double startY, double? width, double dictionaryWidth, int advance)
    {
        const byte defaultWidth = 20;
        const byte nominalWidth = 21;
        const byte move = 21;
        const double fractionalSize = 37.25;
        const int controlLeft = 50;
        const ushort controlGlyph = 2;
        const ushort testGlyph = 1;

        // Draw a cubic by (4, 4), (-4, -4), (0, 10), then lines by (0, -10), (10, 0), (-10, 0).
        var drawing = Convert.FromHexString("8F8F87878B95088B81958B818B050E");
        byte[] program = [.. (width is double operand ? CffFixed(operand) : []), .. CffFixed(startX), .. CffFixed(startY), move, .. drawing];
        var multiplier = factor ?? 1D;
        var diagonal = multiplier / unitsPerEm;
        var font = CreateCff(
            program,
            [.. CffReal(dictionaryWidth), width is null ? defaultWidth : nominalWidth],
            verticalMetrics: true,
            topDictionary: factor is null ? null : CffFontMatrix(diagonal, diagonal),
            unitsPerEm: unitsPerEm);

        var points = ExpectedPoints(startX, startY, multiplier);
        foreach (var face in new[] { CreateFace(font), CreateFace(WrapCffInCollection(font), "1") })
        {
            foreach (var size in new[] { unitsPerEm, fractionalSize })
            {
                var actual = face.GetGlyphOutline(testGlyph, size, 0);
                var expected = BuildPath(points, unitsPerEm, size);
                await Assert.That(actual.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture));
            }

            await AssertMetrics(face, testGlyph, points, unitsPerEm, advance);
            await Assert.That(face.GetGlyphOutline(controlGlyph, unitsPerEm, 0).IsEmpty()).IsFalse();
            await Assert.That(face.LeftSideBearings[controlGlyph]).IsEqualTo(Math.Floor(controlLeft * multiplier) / unitsPerEm);
        }
    }

    /// <summary>Builds the control envelope by wrapping each relative step before applying the matrix.</summary>
    /// <param name="startX">The initial horizontal coordinate.</param>
    /// <param name="startY">The initial vertical coordinate.</param>
    /// <param name="multiplier">The uniform matrix's scale.</param>
    /// <returns>The expected points in design units.</returns>
    private static Point[] ExpectedPoints(double startX, double startY, double multiplier)
    {
        const int controlStep = 4;
        const int axisStep = 10;
        (int X, int Y)[] deltas = [(controlStep, controlStep), (-controlStep, -controlStep), (0, axisStep), (0, -axisStep), (axisStep, 0), (-axisStep, 0)];
        var x = (int)(startX * TicksPerUnit);
        var y = (int)(startY * TicksPerUnit);
        var points = new Point[deltas.Length + 1];
        points[0] = new(Scale(x, multiplier), Scale(y, multiplier));
        for (var index = 0; index < deltas.Length; index++)
        {
            x = unchecked(x + (deltas[index].X * TicksPerUnit));
            y = unchecked(y + (deltas[index].Y * TicksPerUnit));
            points[index + 1] = new(Scale(x, multiplier), Scale(y, multiplier));
        }

        return points;
    }

    /// <summary>Scales an absolute design coordinate within the signed 16.16 range.</summary>
    /// <param name="ticks">The unscaled signed fixed-point ticks.</param>
    /// <param name="multiplier">The uniform matrix's scale.</param>
    /// <returns>The saturated absolute coordinate in design units.</returns>
    private static double Scale(int ticks, double multiplier) =>
        Math.Clamp(Math.Round(ticks * multiplier, MidpointRounding.AwayFromZero), int.MinValue, int.MaxValue) / TicksPerUnit;

    /// <summary>Builds the expected move, cubic and line commands using the native rendering precision.</summary>
    /// <param name="points">The scaled absolute design points.</param>
    /// <param name="unitsPerEm">The head table's design units per em.</param>
    /// <param name="size">The requested rendering em size.</param>
    /// <returns>The expected geometry.</returns>
    private static StreamGeometry BuildPath(Point[] points, int unitsPerEm, double size)
    {
        const int firstLinePoint = 4;
        var scale = (float)size / unitsPerEm;
        Point Render(Point point) => new((float)point.X * scale, (-(float)point.Y * scale) + 0F);

        var path = new StreamGeometry { FillRule = FillRule.Nonzero };
        using var context = path.Open();
        context.BeginFigure(Render(points[0]), true, true);
        context.BezierTo(Render(points[1]), Render(points[2]), Render(points[3]), true, false);
        for (var index = firstLinePoint; index < points.Length; index++)
        {
            context.LineTo(Render(points[index]), true, false);
        }

        return path;
    }

    /// <summary>Checks all per-glyph metrics against the control envelope and fixture's vertical tables.</summary>
    /// <param name="face">The face containing the fixed-point glyph.</param>
    /// <param name="glyph">The index of the glyph.</param>
    /// <param name="points">The scaled design points before single-precision rendering.</param>
    /// <param name="unitsPerEm">The head table's design units per em.</param>
    /// <param name="advance">The native horizontal advance in unsigned design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMetrics(GlyphTypeface face, ushort glyph, Point[] points, int unitsPerEm, int advance)
    {
        const int top = 100;
        const int verticalAdvance = UnitsPerEm;
        var em = (double)unitsPerEm;
        var minimum = points[0];
        var maximum = points[0];
        foreach (var point in points)
        {
            minimum = new(Math.Min(minimum.X, point.X), Math.Min(minimum.Y, point.Y));
            maximum = new(Math.Max(maximum.X, point.X), Math.Max(maximum.Y, point.Y));
        }

        var xmin = (int)Math.Floor(minimum.X);
        var xmax = (int)Math.Ceiling(maximum.X);
        var ymin = (int)Math.Floor(minimum.Y);
        var ymax = (int)Math.Ceiling(maximum.Y);
        var origin = unchecked((short)(top + ymax));
        var bottom = unchecked((short)(verticalAdvance - top - (ymax - ymin)));

        await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / em);
        await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(xmin / em);
        await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(unchecked((short)(advance - xmax)) / em);
        await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(verticalAdvance * (1D / em));
        await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / em);
        await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottom / em);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo((verticalAdvance - origin - bottom) / em);
    }
}
