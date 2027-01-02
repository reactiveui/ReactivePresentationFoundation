// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;
using static RPF.FontOracle.GlyphTypefaceCffContractTests;

namespace RPF.FontOracle;

/// <summary>Checks CID-keyed CFF1 private context selection through public glyph APIs.</summary>
public sealed class GlyphTypefaceCffCidContractTests
{
    /// <summary>The outline drawn by the first local subroutine.</summary>
    private const string FirstOutline = "F1M20,-30L70,-30 70,-90z";

    /// <summary>The outline drawn by the second local subroutine.</summary>
    private const string SecondOutline = "F1M20,-30L120,-30 120,-140z";

    /// <summary>The native design-unit snapshots, ordered by glyph index.</summary>
    private static readonly (string Path, string Bounds, int Advance, int Left, int Right, int Bottom, int BaselineToBottom)[] Glyphs =
    [
        (SecondOutline, "20,-140,100,110", 700, 20, 580, 790, -30),
        (FirstOutline, "20,-90,50,60", 500, 20, 430, 840, -30),
        (SecondOutline, "20,-140,100,110", 700, 20, 580, 790, -30),
        (FirstOutline, "20,-90,50,60", 440, 20, 370, 840, -30),
        (SecondOutline, "20,-140,100,110", 640, 20, 520, 790, -30),
        ("F1", "Empty", 906, 0, 906, 900, 0),
        ("F1", "Empty", 553, 0, 553, 900, 0),
    ];

    /// <summary>The first three native glyph snapshots when the Top DICT scales the design by one half.</summary>
    private static readonly (string Path, string Bounds, int Advance, int Left, int Right, int Bottom, int BaselineToBottom)[] ScaledGlyphs =
    [
        ("F1M10,-15L60,-15 60,-70z", "10,-70,50,55", 350, 10, 290, 845, -15),
        ("F1M10,-15L35,-15 35,-45z", "10,-45,25,30", 250, 10, 215, 870, -15),
        ("F1M10,-15L60,-15 60,-70z", "10,-70,50,55", 350, 10, 290, 845, -15),
    ];

    /// <summary>Chooses private widths, local subroutines, and seeds by glyph index, including glyph zero.</summary>
    /// <param name="useRanges">Whether FDSelect uses ranges.</param>
    /// <param name="collection">Whether to select the second face of a mixed TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FontDictionarySelectionFollowsGlyphIndex(bool useRanges, bool collection)
    {
        var font = CreateCffCid(useRanges);
        var face = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo((ushort)1);
        for (ushort glyph = 0; glyph < Glyphs.Length; glyph++)
        {
            await AssertGlyph(face, glyph, Glyphs[glyph]);
        }

        await Assert.That(face.GetGlyphOutline(ushort.MaxValue, UnitsPerEm, 0).ToString(CultureInfo.InvariantCulture))
            .IsEqualTo(Glyphs[0].Path);
    }

    /// <summary>Applies a supported uniform Top DICT matrix to both selected private contexts.</summary>
    /// <param name="collection">Whether to select the second face of a mixed TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TopDictionaryMatrixScalesBothFontDictionaries(bool collection)
    {
        const double halfScale = .5 / UnitsPerEm;
        var matrix = CffFontMatrix(halfScale, halfScale);
        var font = CreateCffCid(useRanges: true, options: new(Matrices: (matrix, null, null)));
        var face = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);

        for (ushort glyph = 0; glyph < ScaledGlyphs.Length; glyph++)
        {
            await AssertGlyph(face, glyph, ScaledGlyphs[glyph]);
        }
    }

    /// <summary>Scales each selected Font DICT's widths and drawing commands before rounding.</summary>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <param name="firstFactor">The first Font DICT multiplier, or null to omit its matrix.</param>
    /// <param name="secondFactor">The second Font DICT multiplier, or null to omit its matrix.</param>
    /// <param name="useRanges">Whether FDSelect uses ranges.</param>
    /// <param name="collection">Whether to select the second face of a mixed TTC.</param>
    /// <param name="sharePrivate">Whether the two actual Font DICTs use the same Private DICT and local subroutine.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, .25, null, false, false, false)]
    [Arguments(777, null, .5, true, true, false)]
    [Arguments(1000, .75, 1.5, false, true, false)]
    [Arguments(1000, 1, 4, true, false, false)]
    [Arguments(2048, 2, .5, true, true, true)]
    [Arguments(4096, .25, 1.5, false, false, true)]
    [Arguments(4097, .25, null, false, false, false)]
    [Arguments(5000, null, .5, true, true, false)]
    [Arguments(6000, .75, 1, false, true, true)]
    [Arguments(6553, .25, null, true, true, false)]
    [Arguments(6553, null, 2, false, false, true)]
    [Arguments(6553, 4, 1.5, true, false, false)]
    public async Task FontDictionaryMatricesMatchPretransformedGlyphs(
        int unitsPerEm,
        double? firstFactor,
        double? secondFactor,
        bool useRanges,
        bool collection,
        bool sharePrivate)
    {
        var actualFont = CreateCffCid(
            useRanges,
            options: new(
                Matrices: (null, Matrix(firstFactor), Matrix(secondFactor)),
                SharePrivate: sharePrivate,
                DesignUnits: unitsPerEm,
                CoordinateFactors: (1, 1)));
        var expectedFont = CreateCffCid(
            useRanges,
            options: new(
                SharePrivate: sharePrivate,
                SeparatePrivate: true,
                DesignUnits: unitsPerEm,
                CoordinateFactors: (firstFactor ?? 1, secondFactor ?? 1)));
        var actual = collection ? CreateFace(WrapCffInCollection(actualFont), "1") : CreateFace(actualFont);
        var expected = collection ? CreateFace(WrapCffInCollection(expectedFont), "1") : CreateFace(expectedFont);
        const ushort visibleGlyph = 1;
        await Assert.That(expected.GetGlyphOutline(visibleGlyph, unitsPerEm, 0).IsEmpty()).IsFalse();

        for (ushort glyph = 0; glyph < GlyphCount; glyph++)
        {
            await AssertFontDictionaryMatrixGlyph(actual, expected, glyph, unitsPerEm);
        }

        byte[]? Matrix(double? factor) =>
            factor is double value ? CffFontMatrix(value / unitsPerEm, value / unitsPerEm) : null;
    }

    /// <summary>Two Font DICTs can share a complete Private DICT or share only their local subroutines.</summary>
    /// <param name="sharePrivate">Whether to share the Private DICT along with its Local Subrs INDEX.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SharedPrivateDataPreservesSelectedWidthsAndSubroutines(bool sharePrivate)
    {
        const ushort first = 1;
        const ushort second = 2;
        const int firstAdvance = 500;
        const int firstRight = 380;
        var font = CreateCffCid(useRanges: true, options: new(SharePrivate: sharePrivate, ShareLocal: !sharePrivate));
        var face = CreateFace(font);

        if (sharePrivate)
        {
            await AssertGlyph(face, first, Glyphs[first]);
            await AssertGlyph(face, second, Glyphs[first]);
            return;
        }

        await AssertGlyph(face, first, Glyphs[second] with { Advance = firstAdvance, Right = firstRight });
        await AssertGlyph(face, second, Glyphs[second]);
    }

    /// <summary>A CID-keyed endchar composite uses fallback metrics even when its component codes match CID values.</summary>
    /// <param name="collection">Whether to select the second face of a mixed TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndCharCompositeUsesGlyphFallback(bool collection)
    {
        const ushort compositeGlyph = 3;
        const ushort controlGlyph = 4;
        const int advance = 600;
        const int left = 25;
        const int bottom = 900;
        var fallback = ("F1", "Empty", advance, left, advance - left, bottom, 0);
        var font = CreateCffCid(useRanges: true, composite: true);
        var face = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);

        await AssertGlyph(face, compositeGlyph, fallback);
        await AssertGlyph(face, controlGlyph, Glyphs[controlGlyph]);
    }

    /// <summary>Uses table metrics and an empty outline for a drawn CID glyph at the high-design-scale boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixFreeCidUsesHighDesignScaleFallback()
    {
        const int unitsPerEm = 13_108;
        const ushort glyph = 2;
        const double advance = 600;
        const double left = 50;
        const double verticalAdvance = UnitsPerEm;
        const double top = 100;
        var face = CreateFace(CreateCffCid(useRanges: true, options: new(DesignUnits: unitsPerEm)));

        await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / unitsPerEm);
        await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(left / unitsPerEm);
        await Assert.That(face.RightSideBearings[glyph]).IsEqualTo((advance - left) / unitsPerEm);
        await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(verticalAdvance / unitsPerEm);
        await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / unitsPerEm);
        await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((verticalAdvance - top) / unitsPerEm);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(0D);
        await Assert.That(face.GetGlyphOutline(glyph, unitsPerEm, 0).IsEmpty()).IsTrue();
        await Assert.That(face.GetGlyphOutline(glyph, double.PositiveInfinity, 0).IsEmpty()).IsTrue();
    }

    /// <summary>Compares outlines and all public per-glyph metrics against a matrix-free control face.</summary>
    /// <param name="actual">The face with Font DICT matrices.</param>
    /// <param name="expected">The face with pretransformed glyph data.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="unitsPerEm">The faces' head-table design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFontDictionaryMatrixGlyph(GlyphTypeface actual, GlyphTypeface expected, ushort glyph, int unitsPerEm)
    {
        const double fractionalSize = 37.25;
        const double subpixelSize = .125;
        const double tinySize = .0001;
        double[] sizes = [unitsPerEm, fractionalSize, subpixelSize, tinySize];
        using (Assert.Multiple())
        {
            foreach (var size in sizes)
            {
                var actualPath = actual.GetGlyphOutline(glyph, size, 0);
                var expectedPath = expected.GetGlyphOutline(glyph, size, 0);
                await Assert.That(actualPath.ToString(CultureInfo.InvariantCulture))
                    .IsEqualTo(expectedPath.ToString(CultureInfo.InvariantCulture)).Because($"Glyph {glyph} at em size {size}");
            }

            await Assert.That(actual.AdvanceWidths[glyph]).IsEqualTo(expected.AdvanceWidths[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.AdvanceHeights[glyph]).IsEqualTo(expected.AdvanceHeights[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.LeftSideBearings[glyph]).IsEqualTo(expected.LeftSideBearings[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.RightSideBearings[glyph]).IsEqualTo(expected.RightSideBearings[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.TopSideBearings[glyph]).IsEqualTo(expected.TopSideBearings[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.BottomSideBearings[glyph]).IsEqualTo(expected.BottomSideBearings[glyph]).Because($"Glyph {glyph}");
            await Assert.That(actual.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph])
                .IsEqualTo(expected.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).Because($"Glyph {glyph}");
        }
    }

    /// <summary>Checks the exact path and all seven public metrics in design units.</summary>
    /// <param name="face">The selected font face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="expected">The expected invariant outline and design-unit metrics.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertGlyph(
        GlyphTypeface face,
        ushort glyph,
        (string Path, string Bounds, int Advance, int Left, int Right, int Bottom, int BaselineToBottom) expected)
    {
        const double em = UnitsPerEm;
        const int top = 100;
        var outline = face.GetGlyphOutline(glyph, em, 0);
        using (Assert.Multiple())
        {
            await Assert.That(outline.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.Path).Because($"Glyph {glyph}");
            await Assert.That(outline.Bounds).IsEqualTo(Rect.Parse(expected.Bounds)).Because($"Glyph {glyph}");
            await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(expected.Advance / em).Because($"Glyph {glyph}");
            await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(expected.Left / em).Because($"Glyph {glyph}");
            await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(expected.Right / em).Because($"Glyph {glyph}");
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D).Because($"Glyph {glyph}");
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / em).Because($"Glyph {glyph}");
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(expected.Bottom / em).Because($"Glyph {glyph}");
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(expected.BaselineToBottom / em).Because($"Glyph {glyph}");
        }
    }
}
