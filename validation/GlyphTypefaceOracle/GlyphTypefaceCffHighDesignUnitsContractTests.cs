// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Exercises the native empty-outline fallback for high-design-scale CFF1 faces.</summary>
public sealed class GlyphTypefaceCffHighDesignUnitsContractTests
{
    /// <summary>The empty .notdef glyph.</summary>
    private const ushort EmptyGlyph = 0;

    /// <summary>The glyph with signed-boundary horizontal metrics.</summary>
    private const ushort CapGlyph = 1;

    /// <summary>The glyph with ordinary horizontal metrics.</summary>
    private const ushort XGlyph = 2;

    /// <summary>Uses table metrics for both drawn and empty Type 2 programs.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="explicitMatrix">Whether to include the reciprocal FontMatrix.</param>
    /// <param name="verticalMetrics">Whether the font has explicit vertical metrics.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, false, false, false)]
    [Arguments(13_108, true, true, false)]
    [Arguments(16_384, true, false, false)]
    [Arguments(16_384, false, true, false)]
    [Arguments(13_108, false, true, true)]
    [Arguments(16_384, false, false, true)]
    public async Task GlyphMetricsUseTablesAndZeroBounds(int unitsPerEm, bool explicitMatrix, bool verticalMetrics, bool collection)
    {
        const double advanceHeight = 1000;
        const double explicitTop = 100;
        const double synthesizedTop = 800;
        const double emptyAdvanceWidth = 600;
        const double ordinaryAdvanceWidth = 789;
        const double ordinaryLeftBearing = -123;
        const double ordinaryRightBearing = ordinaryAdvanceWidth - ordinaryLeftBearing;
        var font = CreateCffHighDesignUnits(unitsPerEm, explicitMatrix, verticalMetrics, collection, (0, 0));
        var face = GlyphTypefaceCffContractTests.CreateFace(font, collection ? "#1" : string.Empty);
        var top = verticalMetrics ? explicitTop : synthesizedTop;

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['H']).IsEqualTo(CapGlyph);
        await Assert.That(face.CharacterToGlyphMap['x']).IsEqualTo(XGlyph);
        await Assert.That(face.GetGlyphOutline(CapGlyph, unitsPerEm, 0).Bounds.IsEmpty).IsTrue();
        await Assert.That(face.AdvanceWidths[EmptyGlyph]).IsEqualTo(emptyAdvanceWidth / unitsPerEm);
        await Assert.That(face.LeftSideBearings[EmptyGlyph]).IsEqualTo(0D);
        await Assert.That(face.RightSideBearings[EmptyGlyph]).IsEqualTo(emptyAdvanceWidth / unitsPerEm);
        await Assert.That(face.AdvanceWidths[CapGlyph]).IsEqualTo((double)ushort.MaxValue / unitsPerEm);
        await Assert.That(face.LeftSideBearings[CapGlyph]).IsEqualTo((double)short.MinValue / unitsPerEm);
        await Assert.That(face.RightSideBearings[CapGlyph]).IsEqualTo((double)short.MaxValue / unitsPerEm);
        await Assert.That(face.AdvanceWidths[XGlyph]).IsEqualTo(ordinaryAdvanceWidth / unitsPerEm);
        await Assert.That(face.LeftSideBearings[XGlyph]).IsEqualTo(ordinaryLeftBearing / unitsPerEm);
        await Assert.That(face.RightSideBearings[XGlyph]).IsEqualTo(ordinaryRightBearing / unitsPerEm);

        foreach (var glyph in new[] { EmptyGlyph, CapGlyph, XGlyph })
        {
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(advanceHeight / unitsPerEm);
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / unitsPerEm);
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((advanceHeight - top) / unitsPerEm);
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(0D);
        }
    }

    /// <summary>Returns fresh mutable empty paths for ordinary, empty and out-of-range glyph indices.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="size">The rendering size supported by both runtimes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, 37.253D)]
    [Arguments(13_108, 1E-20D)]
    [Arguments(16_384, 37.253D)]
    [Arguments(16_384, (double)float.MaxValue)]
    public async Task GetGlyphOutlineReturnsFreshEmptyPaths(int unitsPerEm, double size)
    {
        const double hintingSize = 11;
        var font = CreateCffHighDesignUnits(unitsPerEm, false, false, false, (0, 0));
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        foreach (var glyph in new[] { EmptyGlyph, CapGlyph, ushort.MaxValue })
        {
            var path = (await Assert.That(face.GetGlyphOutline(glyph, size, hintingSize)).IsTypeOf<PathGeometry>())!;
            var fresh = face.GetGlyphOutline(glyph, size, hintingSize);

            await Assert.That(path.Figures.Count).IsEqualTo(0);
            await Assert.That(path.Bounds.IsEmpty).IsTrue();
            await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
            await Assert.That(path.IsFrozen).IsFalse();
            await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
        }
    }

    /// <summary>Uses OS/2 letter heights when supplied and design-scale defaults when they are zero.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="rawCap">The cap height in the OS/2 table.</param>
    /// <param name="rawX">The x height in the OS/2 table.</param>
    /// <param name="expectedCap">The expected cap height in design units.</param>
    /// <param name="expectedX">The expected x height in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, 0, 0, 9175, 6554)]
    [Arguments(16_384, 0, 0, 11_468, 8192)]
    [Arguments(13_108, 4300, 3800, 4300, 3800)]
    public async Task LetterHeightsUseTableOrDesignScaleFallback(int unitsPerEm, int rawCap, int rawX, int expectedCap, int expectedX)
    {
        var font = CreateCffHighDesignUnits(unitsPerEm, false, false, false, (rawCap, rawX));
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.CapsHeight).IsEqualTo((double)expectedCap / unitsPerEm);
        await Assert.That(face.XHeight).IsEqualTo((double)expectedX / unitsPerEm);
    }

    /// <summary>Uses the horizontal ascender to synthesize vertical metrics when OS/2 is absent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SynthesizedVerticalMetricsUseHorizontalAscenderWithoutOs2()
    {
        const int unitsPerEm = 13_108;
        const double ascender = 800;
        var font = CreateCffHighDesignUnits(unitsPerEm, false, false, false, null);
        var face = GlyphTypefaceCffContractTests.CreateFace(font);

        await Assert.That(face.AdvanceHeights[CapGlyph]).IsEqualTo(ascender / unitsPerEm);
        await Assert.That(face.TopSideBearings[CapGlyph]).IsEqualTo(ascender / unitsPerEm);
        await Assert.That(face.BottomSideBearings[CapGlyph]).IsEqualTo(0D);
    }

    /// <summary>The fallback can read table metrics and empty outlines without interpreting glyph commands.</summary>
    /// <param name="hex">The Type 2 program with a valid INDEX entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0200FF")] // Invalid operator.
    [Arguments("200A0E")] // Call to an absent local subroutine.
    [Arguments("8B0C0A0E")] // Escaped add with only one operand.
    [Arguments("EFFF000F80000C0AA9B315EF8B8BEF050E")] // Width computed by escaped add and a visible contour.
    [Arguments("0C030E")] // Escaped and without operands.
    [Arguments("EFB38B8B0C16A9B315EF8B8BEF050E")] // Width selected by ifelse and a visible contour.
    [Arguments("EFAB0C140E")] // put at invalid index 32.
    [Arguments("FFFFFFFFFF0C150E")] // get at invalid index -1 tick.
    public async Task HighDesignUnitsFallbackDoesNotInterpretCharStrings(string hex)
    {
        const int unitsPerEm = 13_108;
        const double advanceWidth = 600;
        const double leftBearing = 120;
        var face = GlyphTypefaceCffContractTests.CreateFace(CreateCff(Convert.FromHexString(hex), unitsPerEm: unitsPerEm));

        await Assert.That(face.AdvanceWidths[CapGlyph]).IsEqualTo(advanceWidth / unitsPerEm);
        await Assert.That(face.LeftSideBearings[CapGlyph]).IsEqualTo(leftBearing / unitsPerEm);
        await Assert.That(face.GetGlyphOutline(CapGlyph, unitsPerEm, 0).Bounds.IsEmpty).IsTrue();
    }
}
