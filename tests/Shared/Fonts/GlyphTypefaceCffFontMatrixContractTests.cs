// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;
using static RPF.FontOracle.GlyphTypefaceCffContractTests;

namespace RPF.FontOracle;

/// <summary>Exercises uniform CFF1 FontMatrix scaling through public glyph APIs.</summary>
public sealed class GlyphTypefaceCffFontMatrixContractTests
{
    /// <summary>The independently selected fixture glyph.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The number of ticks in a Type 2 signed 16.16 design unit.</summary>
    private const int TicksPerUnit = 65_536;

    /// <summary>The smallest positive Type 2 signed 16.16 design coordinate.</summary>
    private const double Tick = 1D / TicksPerUnit;

    /// <summary>The Private DICT default width operator.</summary>
    private const byte DefaultWidthX = 20;

    /// <summary>The Private DICT nominal width operator.</summary>
    private const byte NominalWidthX = 21;

    /// <summary>Scales signed absolute line and cubic points before rounding and calculating glyph metrics.</summary>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <param name="factor">The uniform matrix's multiplier of the reciprocal design units.</param>
    /// <param name="verticalMetrics">Whether the face supplies independent vertical metrics.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(16, .25, true)]
    [Arguments(17, .75, true)]
    [Arguments(47, 1.5, true)]
    [Arguments(49, .25, true)]
    [Arguments(49, .5, true)]
    [Arguments(49, 2, true)]
    [Arguments(49, 4, true)]
    [Arguments(777, .5, false)]
    [Arguments(1000, .75, true)]
    [Arguments(1024, 1, false)]
    [Arguments(1001, 1.5, true)]
    [Arguments(2048, 2, false)]
    [Arguments(13_107, 1.5, false)]
    [Arguments(13_107, 2, true)]
    [Arguments(13_107, 4, true)]
    public async Task UniformFontMatrixMatchesPretransformedCharString(int unitsPerEm, double factor, bool verticalMetrics)
    {
        const double explicitWidth = 200 - Tick;
        const double nominalWidth = 1 - Tick;
        const double quarter = .25;
        const double controlY = 20;
        const double curveEndX = 30;
        const double firstLineEndX = 2;
        const double secondLineEndX = -3;
        Point[] points =
        [
            new(-quarter - Tick, quarter + Tick),
            new(-quarter - Tick, controlY - Tick),
            new(curveEndX - Tick, controlY + Tick),
            new(curveEndX + Tick, quarter + Tick),
            new(firstLineEndX + Tick, -quarter - Tick),
            new(secondLineEndX - Tick, 0),
        ];

        var diagonal = factor / unitsPerEm;
        var actualFont = CreateCff(
            Outline(points, explicitWidth),
            [.. CffReal(nominalWidth), NominalWidthX],
            verticalMetrics: verticalMetrics,
            topDictionary: CffFontMatrix(diagonal, diagonal),
            unitsPerEm: unitsPerEm);

        // Encode a separate Type 2 path in head-table units. Subtract the already-rounded points to form its deltas.
        var transformed = new Point[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            transformed[index] = new(Fixed(points[index].X * factor), Fixed(points[index].Y * factor));
        }

        var expectedFont = CreateCff(
            Outline(transformed, Fixed((explicitWidth + nominalWidth) * factor)),
            verticalMetrics: verticalMetrics,
            unitsPerEm: unitsPerEm);

        foreach (var collection in new[] { false, true })
        {
            var actual = collection ? CreateFace(WrapCffInCollection(actualFont), "1") : CreateFace(actualFont);
            var expected = collection ? CreateFace(WrapCffInCollection(expectedFont), "1") : CreateFace(expectedFont);
            await AssertOutlines(actual, expected, unitsPerEm);
            await AssertMetrics(actual, expected);
        }
    }

    /// <summary>Rounds the selected charstring width after applying the uniform matrix to its fixed-point value.</summary>
    /// <param name="factor">The uniform matrix's multiplier of the reciprocal design units.</param>
    /// <param name="explicitWidth">The optional charstring width operand.</param>
    /// <param name="nominalWidth">The Private DICT width added to an explicit operand.</param>
    /// <param name="defaultWidth">The Private DICT width used in the absence of an operand.</param>
    /// <param name="expectedAdvance">The observed integer advance in design units.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(.5, 201 - Tick, 0, 0, 101)]
    [Arguments(.5, 200 - Tick, 1 - Tick, 0, 100)]
    [Arguments(.5, 201, -Tick, 0, 101)]
    [Arguments(.5, 200.5, .5 - (Tick / 2), 0, 101)]
    [Arguments(.5, 200.5, .5 - (Tick * .75), 0, 101)]
    [Arguments(.5, null, 0, 201 - Tick, 101)]
    [Arguments(.5, null, 0, 201 - (2 * Tick), 100)]
    [Arguments(.25, 402 - (2 * Tick), 0, 0, 101)]
    [Arguments(.25, 402 - (3 * Tick), 0, 0, 100)]
    [Arguments(1.5, 200 - Tick, 1, 0, 301)]
    [Arguments(2, 200.25 - Tick, 0, 0, 400)]
    public async Task UniformFontMatrixRoundsDefaultAndExplicitWidths(double factor, double? explicitWidth, double nominalWidth, double defaultWidth, int expectedAdvance)
    {
        // Move to (0, 0), then draw a line to (100, 50).
        var drawing = Convert.FromHexString("8B8B15EFBD050E");
        byte[] program = [.. (explicitWidth is double operand ? CffFixed(operand) : []), .. drawing];
        var diagonal = factor / UnitsPerEm;
        var face = CreateFace(CreateCff(
            program,
            [.. CffReal(defaultWidth), DefaultWidthX, .. CffReal(nominalWidth), NominalWidthX],
            topDictionary: CffFontMatrix(diagonal, diagonal)));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)expectedAdvance / UnitsPerEm);
    }

    /// <summary>Compares the complete path at design size, fractional size and subpixel sizes.</summary>
    /// <param name="actual">The face with an explicit uniform matrix.</param>
    /// <param name="expected">The face with pretransformed points and width.</param>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertOutlines(GlyphTypeface actual, GlyphTypeface expected, int unitsPerEm)
    {
        const double fractionalSize = 37.25;
        const double subpixelSize = .125;
        const double tinySize = .0001;
        foreach (var size in new[] { unitsPerEm, fractionalSize, subpixelSize, tinySize })
        {
            var actualPath = actual.GetGlyphOutline(TestGlyph, size, 0);
            var expectedPath = expected.GetGlyphOutline(TestGlyph, size, 0);
            await Assert.That(expectedPath.IsEmpty()).IsFalse();
            await Assert.That(actualPath.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expectedPath.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Rounds a control fixture coordinate to the closest signed Type 2 fixed-point tick.</summary>
    /// <param name="value">The transformed absolute design value.</param>
    /// <returns>The quantized control fixture coordinate.</returns>
    private static double Fixed(double value) => Math.Round(value * TicksPerUnit, MidpointRounding.AwayFromZero) / TicksPerUnit;

    /// <summary>Encodes one cubic and two lines from six absolute Type 2 points.</summary>
    /// <param name="points">The move point, cubic controls, cubic endpoint, and line endpoints.</param>
    /// <param name="width">The optional explicit advance width operand.</param>
    /// <returns>The complete Type 2 charstring.</returns>
    private static byte[] Outline(Point[] points, double? width)
    {
        const byte move = 21;
        const byte curve = 8;
        const byte line = 5;
        const byte end = 14;
        const int firstControl = 1;
        const int secondControl = 2;
        const int curveEnd = 3;
        const int firstLineEnd = 4;
        const int secondLineEnd = 5;
        byte[] Delta(int index) => [.. CffFixed(points[index].X - points[index - 1].X), .. CffFixed(points[index].Y - points[index - 1].Y)];

        return [.. (width is double operand ? CffFixed(operand) : []), .. CffFixed(points[0].X), .. CffFixed(points[0].Y), move,
            .. Delta(firstControl), .. Delta(secondControl), .. Delta(curveEnd), curve, .. Delta(firstLineEnd), .. Delta(secondLineEnd), line, end];
    }

    /// <summary>Compares all per-glyph metric dictionaries.</summary>
    /// <param name="actual">The face with an explicit uniform matrix.</param>
    /// <param name="expected">The face with pretransformed points and width.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertMetrics(GlyphTypeface actual, GlyphTypeface expected)
    {
        await Assert.That(actual.AdvanceWidths[TestGlyph]).IsEqualTo(expected.AdvanceWidths[TestGlyph]);
        await Assert.That(actual.LeftSideBearings[TestGlyph]).IsEqualTo(expected.LeftSideBearings[TestGlyph]);
        await Assert.That(actual.RightSideBearings[TestGlyph]).IsEqualTo(expected.RightSideBearings[TestGlyph]);
        await Assert.That(actual.AdvanceHeights[TestGlyph]).IsEqualTo(expected.AdvanceHeights[TestGlyph]);
        await Assert.That(actual.TopSideBearings[TestGlyph]).IsEqualTo(expected.TopSideBearings[TestGlyph]);
        await Assert.That(actual.BottomSideBearings[TestGlyph]).IsEqualTo(expected.BottomSideBearings[TestGlyph]);
        await Assert.That(actual.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph])
            .IsEqualTo(expected.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]);
    }
}
