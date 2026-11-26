// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using RPF.FontOracle;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.Media.Tests;

/// <summary>Checks CFF1 faces whose uniform FontMatrix is the reciprocal of the units per em written with a limited number of decimal digits, as font tools write it.</summary>
public sealed class GlyphTypefaceCffRoundedMatrixTests
{
    /// <summary>The glyph with the fixture outline.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The size of the outline used for the comparison of fractional sizes.</summary>
    private const double FractionalSize = 37.25;

    /// <summary>The size of the outline used for the comparison of subpixel sizes.</summary>
    private const double SubpixelSize = .125;

    /// <summary>The number of significant digits that is too coarse to be read as the reciprocal.</summary>
    private const int CoarseDigits = 3;

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double MatrixTolerance = 0.02;

    /// <summary>A matrix written with fewer digits than the exact reciprocal gives the outlines, metrics and ink of the exact reciprocal.</summary>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <param name="digits">The number of significant digits the matrix is written with.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2048, 5)]
    [Arguments(2048, 6)]
    [Arguments(2048, 7)]
    [Arguments(777, 7)]
    [Arguments(1024, 5)]
    [Arguments(13_107, 4)]
    [Arguments(17, 6)]
    public async Task RoundedReciprocalMatrixScalesLikeTheExactReciprocal(int unitsPerEm, int digits)
    {
        var exact = 1D / unitsPerEm;
        var rounded = RoundToDigits(exact, digits);
        await Assert.That(rounded).IsNotEqualTo(exact);

        var actual = Open(unitsPerEm, rounded, rounded);
        var expected = Open(unitsPerEm, exact, exact);
        await AssertSame(actual, expected, unitsPerEm);
    }

    /// <summary>A rounded matrix above 13107 units per em takes the table metrics, as the exact reciprocal does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedReciprocalMatrixAtHighDesignUnitsFallsBackLikeTheExactReciprocal()
    {
        const int unitsPerEm = 16_384;
        const int digits = 5;
        const double exact = 1D / unitsPerEm;
        var rounded = RoundToDigits(exact, digits);
        await AssertSame(Open(unitsPerEm, rounded, rounded), Open(unitsPerEm, exact, exact), unitsPerEm);
    }

    /// <summary>A rounded matrix that is not uniform, or is too coarse to be the reciprocal, is applied as written.</summary>
    /// <param name="coarse">Whether both operands are too coarse; otherwise only the horizontal one is rounded.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RoundedMatrixThatIsNotAUniformReciprocalIsApplied(bool coarse)
    {
        const int unitsPerEm = 2048;
        const int digits = 6;
        const double reciprocal = 1D / unitsPerEm;
        var horizontal = RoundToDigits(reciprocal, coarse ? CoarseDigits : digits);
        var vertical = coarse ? horizontal : reciprocal;
        var face = Open(unitsPerEm, horizontal, vertical);
        var reference = Open(unitsPerEm, reciprocal, reciprocal).GetGlyphOutline(TestGlyph, unitsPerEm, 0).Bounds;

        var bounds = face.GetGlyphOutline(TestGlyph, unitsPerEm, 0).Bounds;
        await Assert.That(face.GlyphCount).IsGreaterThan(TestGlyph);
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsGreaterThan(0);
        await Assert.That(bounds.Width).IsEqualTo(reference.Width * horizontal / reciprocal).Within(MatrixTolerance);
        await Assert.That(bounds.Height).IsEqualTo(reference.Height * vertical / reciprocal).Within(MatrixTolerance);
    }

    /// <summary>Opens a face with the fixture outline and a diagonal matrix.</summary>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <param name="horizontal">The horizontal scale of the matrix.</param>
    /// <param name="vertical">The vertical scale of the matrix.</param>
    /// <returns>The face.</returns>
    private static GlyphTypeface Open(int unitsPerEm, double horizontal, double vertical) =>
        GlyphTypefaceCffContractTests.CreateFace(CreateCff(
            GlyphTypefaceCffContractTests.MixedOutline(),
            verticalMetrics: true,
            topDictionary: CffFontMatrix(horizontal, vertical),
            unitsPerEm: unitsPerEm));

    /// <summary>Rounds a value to a number of significant digits through its decimal text.</summary>
    /// <param name="value">The value.</param>
    /// <param name="digits">The number of significant digits.</param>
    /// <returns>The nearest double to the rounded decimal.</returns>
    private static double RoundToDigits(double value, int digits) =>
        double.Parse(value.ToString($"G{digits}", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

    /// <summary>Compares the metrics and outlines of two faces.</summary>
    /// <param name="actual">The face under test.</param>
    /// <param name="expected">The face with the exact reciprocal matrix.</param>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSame(GlyphTypeface actual, GlyphTypeface expected, int unitsPerEm)
    {
        await Assert.That(actual.AdvanceWidths[TestGlyph]).IsEqualTo(expected.AdvanceWidths[TestGlyph]);
        await Assert.That(actual.LeftSideBearings[TestGlyph]).IsEqualTo(expected.LeftSideBearings[TestGlyph]);
        await Assert.That(actual.RightSideBearings[TestGlyph]).IsEqualTo(expected.RightSideBearings[TestGlyph]);
        await Assert.That(actual.TopSideBearings[TestGlyph]).IsEqualTo(expected.TopSideBearings[TestGlyph]);
        await Assert.That(actual.BottomSideBearings[TestGlyph]).IsEqualTo(expected.BottomSideBearings[TestGlyph]);
        foreach (var size in new[] { unitsPerEm, FractionalSize, SubpixelSize })
        {
            var actualPath = actual.GetGlyphOutline(TestGlyph, size, 0);
            var expectedPath = expected.GetGlyphOutline(TestGlyph, size, 0);
            await Assert.That(actualPath.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expectedPath.ToString(CultureInfo.InvariantCulture));
        }
    }
}
