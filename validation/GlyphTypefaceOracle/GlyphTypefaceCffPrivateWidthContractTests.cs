// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;
using static RPF.FontOracle.GlyphTypefaceCffContractTests;

namespace RPF.FontOracle;

/// <summary>Checks conversion of encoded CFF1 Private DICT widths through public glyph APIs.</summary>
public sealed class GlyphTypefaceCffPrivateWidthContractTests
{
    /// <summary>One tick of a signed 16.16 number.</summary>
    private const double Tick = 1D / 65_536;

    /// <summary>The glyph with a selectable width operand.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The neighboring glyph that always uses the default width.</summary>
    private const ushort ControlGlyph = 2;

    /// <summary>A long integer wraps when converted to signed 16.16.</summary>
    /// <param name="width">The encoded DICT integer.</param>
    /// <param name="defaultAdvance">The observed advance when used as the default.</param>
    /// <param name="nominalAdvance">The observed advance with a charstring delta of 100.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(32_767, 16_384, 49_202)]
    [Arguments(32_768, 49_152, 49_202)]
    [Arguments(32_769, 49_153, 49_203)]
    [Arguments(40_000, 52_768, 52_818)]
    [Arguments(65_536, 0, 50)]
    [Arguments(100_000, 50_000, 50_050)]
    [Arguments(int.MaxValue, 0, 50)]
    [Arguments(-32_768, 49_152, 49_202)]
    [Arguments(-32_769, 16_384, 49_202)]
    [Arguments(-40_000, 12_768, 12_818)]
    [Arguments(-65_536, 0, 50)]
    [Arguments(-100_000, 15_536, 15_586)]
    [Arguments(int.MinValue, 0, 50)]
    public async Task IntegerWidthsWrapAtTheFixedPointBoundary(int width, int defaultAdvance, int nominalAdvance)
    {
        const byte longInteger = 29;
        byte[] token = [longInteger, 0, 0, 0, 0];
        BinaryPrimitives.WriteInt32BigEndian(token.AsSpan(1), width);
        await AssertWidths(token, defaultAdvance, nominalAdvance);
    }

    /// <summary>A real passes through single precision before rounding or overflowing to the fixed-point minimum.</summary>
    /// <param name="width">The encoded DICT real.</param>
    /// <param name="defaultAdvance">The observed advance when used as the default.</param>
    /// <param name="nominalAdvance">The observed advance with a charstring delta of 100.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1 - (7 * Tick / 4), 0, 50)]
    [Arguments(1 - (3 * Tick / 2), 1, 51)]
    [Arguments(-1 - (Tick / 4), 0, 50)]
    [Arguments(-1 - (Tick / 2), 65_535, 50)]
    [Arguments(-1 - (5 * Tick / 4), 65_535, 50)]
    [Arguments(-1 - (3 * Tick / 2), 65_535, 49)]
    [Arguments(32_767D, 16_384, 49_202)]
    [Arguments(32_767.999, 16_384, 49_202)]
    [Arguments(32_767.9999, 49_152, 49_202)]
    [Arguments(32_768D, 49_152, 49_202)]
    [Arguments(32_769D, 49_152, 49_202)]
    [Arguments(40_000D, 49_152, 49_202)]
    [Arguments(65_536D, 49_152, 49_202)]
    [Arguments(100_000D, 49_152, 49_202)]
    [Arguments((double)int.MaxValue, 49_152, 49_202)]
    [Arguments(-32_768D, 49_152, 49_202)]
    [Arguments(-32_769D, 49_152, 49_202)]
    [Arguments(-40_000D, 49_152, 49_202)]
    [Arguments(-65_536D, 49_152, 49_202)]
    [Arguments(-100_000D, 49_152, 49_202)]
    [Arguments((double)int.MinValue, 49_152, 49_202)]
    public Task RealWidthsRoundOrUseTheFixedPointMinimum(double width, int defaultAdvance, int nominalAdvance) =>
        AssertWidths(CffReal(width), defaultAdvance, nominalAdvance);

    /// <summary>Checks the same encoded width as default and nominal in OTF and TTC faces.</summary>
    /// <param name="token">The original encoded DICT number.</param>
    /// <param name="defaultAdvance">The observed default advance.</param>
    /// <param name="nominalAdvance">The observed nominal advance.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertWidths(byte[] token, int defaultAdvance, int nominalAdvance)
    {
        const byte defaultWidthX = 20;
        const byte nominalWidthX = 21;
        const byte widthDelta = 239;
        const int controlWidth = 400;
        const double matrixFactor = .5;
        const double matrixDiagonal = matrixFactor / UnitsPerEm;

        // Move to (1, 2), draw a line to (3, 5), and end the charstring.
        byte[] drawing = [140, 141, 21, 141, 142, 5, 14];
        var matrix = CffFontMatrix(matrixDiagonal, matrixDiagonal);
        var defaultFont = CreateCff(drawing, [.. token, defaultWidthX], verticalMetrics: true, topDictionary: matrix);
        var nominalFont = CreateCff(
            [widthDelta, .. drawing],
            [.. CffReal(controlWidth), defaultWidthX, .. token, nominalWidthX],
            verticalMetrics: true,
            topDictionary: matrix);

        await AssertFont(defaultFont, defaultAdvance, defaultAdvance);
        await AssertFont(nominalFont, nominalAdvance, (int)(controlWidth * matrixFactor));
    }

    /// <summary>Checks that glyph-derived advances and outlines survive the DICT conversion.</summary>
    /// <param name="font">The standalone CFF1 font.</param>
    /// <param name="advance">The expected advance of the first drawn glyph.</param>
    /// <param name="controlAdvance">The expected advance of the neighboring glyph.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFont(byte[] font, int advance, int controlAdvance)
    {
        const int testRight = 2;
        const int testTop = 3;
        const int controlLeft = 25;
        const int controlRight = 75;
        const int controlTop = 50;
        foreach (var face in new[] { CreateFace(font), CreateFace(WrapCffInCollection(font), "1") })
        {
            await AssertGlyph(face, TestGlyph, "F1M0.5,-1L1.5,-2.5z", advance, (0, 1, testRight, testTop));
            await AssertGlyph(face, ControlGlyph, "F1M25,0L75,0 75,-50z", controlAdvance, (controlLeft, 0, controlRight, controlTop));
        }
    }

    /// <summary>Checks the outline and all public metrics against the fixture's design bounds.</summary>
    /// <param name="face">The selected font face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="outline">The expected outline at the font's design size.</param>
    /// <param name="advance">The expected horizontal advance.</param>
    /// <param name="bounds">The rounded control bounds in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertGlyph(GlyphTypeface face, ushort glyph, string outline, int advance, (int Left, int Bottom, int Right, int Top) bounds)
    {
        const int topBearing = 100;
        const double em = UnitsPerEm;
        var actual = face.GetGlyphOutline(glyph, em, 0).ToString(CultureInfo.InvariantCulture);
        await Assert.That(actual).IsEqualTo(outline);
        await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / em);
        await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(bounds.Left / em);
        await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(unchecked((short)(advance - bounds.Right)) / em);
        await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
        await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(topBearing / em);
        await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((UnitsPerEm - topBearing - (bounds.Top - bounds.Bottom)) / em);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(-bounds.Bottom / em);
    }
}
