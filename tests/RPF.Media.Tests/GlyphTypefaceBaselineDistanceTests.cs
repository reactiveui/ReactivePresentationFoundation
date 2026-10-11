// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>Checks the distance from the horizontal baseline to the bottom of the black box of each glyph.</summary>
public sealed class GlyphTypefaceBaselineDistanceTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The first coordinate of the square, which is also its lowest y coordinate.</summary>
    private const int Start = 100;

    /// <summary>The side of the square.</summary>
    private const int Side = 200;

    /// <summary>The advance of the glyphs, in design units.</summary>
    private const int Advance = 600;

    /// <summary>The index of the square glyph.</summary>
    private const int SquareGlyph = 1;

    /// <summary>The vertical origin of glyphs without a VORG record.</summary>
    private const int DefaultOrigin = 900;

    /// <summary>The vertical origin of the square glyph in the VORG table.</summary>
    private const int SquareOrigin = 950;

    /// <summary>The distance below the baseline of the lowest point of the TrueType fixture glyph.</summary>
    private const int BelowBaseline = 50;

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The distance is the negated lowest y coordinate of the glyph in em units, and zero for a glyph without an outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistanceIsTheNegatedLowestCoordinateInEmUnits()
    {
        var face = OpenCff([]);

        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[SquareGlyph]).IsEqualTo(-(double)Start / UnitsPerEm);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[0]).IsEqualTo(0);
    }

    /// <summary>A vertical origin from the VORG table moves the side bearings but not the distance from the baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalOriginDoesNotChangeTheDistance()
    {
        var face = OpenCff([(SquareGlyph, SquareOrigin)]);

        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[SquareGlyph]).IsEqualTo(-(double)Start / UnitsPerEm);
        await Assert.That(face.TopSideBearings[SquareGlyph]).IsEqualTo((double)(SquareOrigin - Start - Side) / UnitsPerEm);
    }

    /// <summary>The distance is the bottom of the outline measured from the baseline, whatever the outline format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistanceMatchesTheBottomOfTheOutline()
    {
        var cff = OpenCff([]);
        var trueType = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create(verticalOffset: -BelowBaseline)).Uri);

        await Assert.That(cff.GetGlyphOutline(SquareGlyph, UnitsPerEm, UnitsPerEm).Bounds.Bottom)
            .IsEqualTo(cff.DistancesFromHorizontalBaselineToBlackBoxBottom[SquareGlyph] * UnitsPerEm).Within(Tolerance);
        await Assert.That(trueType.DistancesFromHorizontalBaselineToBlackBoxBottom[SquareGlyph]).IsEqualTo((double)BelowBaseline / ControlledTrueTypeFont.UnitsPerEm);
        await Assert.That(trueType.GetGlyphOutline(SquareGlyph, UnitsPerEm, UnitsPerEm).Bounds.Bottom)
            .IsEqualTo(trueType.DistancesFromHorizontalBaselineToBlackBoxBottom[SquareGlyph] * UnitsPerEm).Within(Tolerance);
    }

    /// <summary>The dictionary lists every glyph of the face and has no entry beyond them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionaryCoversExactlyTheGlyphsOfTheFace()
    {
        var face = OpenCff([]);
        var distances = face.DistancesFromHorizontalBaselineToBlackBoxBottom;

        await Assert.That(distances.Count).IsEqualTo(face.GlyphCount);
        await Assert.That(distances.ContainsKey((ushort)face.GlyphCount)).IsFalse();
        await Assert.That(distances.TryGetValue((ushort)face.GlyphCount, out _)).IsFalse();
    }

    /// <summary>Opens a CFF face with an empty glyph and a square glyph.</summary>
    /// <param name="origins">The vertical origins of the VORG table, by glyph.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface OpenCff((int Glyph, int Origin)[] origins)
    {
        var square = CharString(Start, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var font = CreateFont(new Spec([[], square]), UnitsPerEm, 0, Advance);
        var vorg = SyntheticSfnt.Vorg(DefaultOrigin, origins);

        return new(new GlyphTypefaceContractTests.FontFixture(SyntheticSfnt.WithTable(font, SyntheticSfnt.VorgTag, vorg)).Uri);
    }
}
