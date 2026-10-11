// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>Checks the outlines and metrics of fonts with a CFF2 table at the default instance.</summary>
public sealed class GlyphTypefaceCff2Tests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The advance width of the square glyph.</summary>
    private const int Advance = 600;

    /// <summary>The first coordinate of the square.</summary>
    private const int Start = 100;

    /// <summary>The side of the square.</summary>
    private const int Side = 200;

    /// <summary>The index of the second glyph, which is also the number of glyphs a subset keeps up to it.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>A charstring without width, endchar or return draws its contours, which end with the data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharStringEndsWithItsData()
    {
        var face = Open(new([[], Square()]));

        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(bounds.Y).IsEqualTo(-(Start + Side)).Within(Tolerance);
        await Assert.That(face.GetGlyphOutline(0, UnitsPerEm, 0).IsEmpty()).IsTrue();
    }

    /// <summary>The advance of a glyph is the one of the hmtx table, and the bearings follow from the outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdvanceComesFromTheHorizontalMetricsTable()
    {
        var face = Open(new([[], Square()]));

        await Assert.That(face.AdvanceWidths[1]).IsEqualTo((double)Advance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[1]).IsEqualTo((double)Start / UnitsPerEm);
        await Assert.That(face.RightSideBearings[1]).IsEqualTo((double)(Advance - Start - Side) / UnitsPerEm);
    }

    /// <summary>The blend operator yields the default values of the operands it covers, at the default instance.</summary>
    /// <param name="regions">The number of regions of the item variation data of the glyph.</param>
    /// <param name="index">The item variation data that the charstring selects, or minus one to select none.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, -1)]
    [Arguments(2, 1)]
    public async Task BlendKeepsTheDefaultValues(int regions, int index)
    {
        const int delta = 7;
        var program = new List<object>();
        if (index >= 0)
        {
            program.AddRange([index, VariationIndex]);
        }

        program.Add(Start);
        for (var region = 0; region < regions; region++)
        {
            program.Add(delta);
        }

        program.AddRange([1, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine]);
        var counts = index >= 0 ? new[] { 1, regions } : new[] { regions };
        var face = Open(new([[], CharString([.. program])], RegionCounts: counts));

        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(Side).Within(Tolerance);
    }

    /// <summary>The variation index of the Private DICT selects the item variation data of its charstrings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrivateDictionarySelectsTheVariationData()
    {
        const int regions = 3;
        const int delta = 5;
        var program = CharString(Start, delta, delta, delta, 1, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var face = Open(new([[], program], RegionCounts: [1, regions], VariationIndex: 1));

        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(bounds.Y).IsEqualTo(-(Start + Side)).Within(Tolerance);
    }

    /// <summary>A local subroutine without a return ends with its data and hands control back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalSubroutineReturnsAtTheEndOfItsData()
    {
        const int bias = -107;
        byte[][] subroutines = [CharString(Side, 0, 0, Side, -Side, 0, RelativeLine)];
        var program = CharString(Start, Start, RelativeMove, bias, CallSubroutine);
        var face = Open(new([[], program], LocalSubroutines: subroutines));

        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(Side).Within(Tolerance);
    }

    /// <summary>The Top DICT matrix scales the charstring units, and a font without one uses a thousandth of an em.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontMatrixScalesTheCharStringUnits()
    {
        const int doubleUnitsPerEm = 2000;
        const double doubleScale = 2;
        const double halfThousandth = 0.0005;
        var explicitMatrix = CreateFace(new([[], Square()], FontMatrix: halfThousandth), doubleUnitsPerEm);
        var defaultMatrix = CreateFace(new([[], Square()]), doubleUnitsPerEm);

        await Assert.That(explicitMatrix.GetGlyphOutline(1, doubleUnitsPerEm, 0).Bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(defaultMatrix.GetGlyphOutline(1, doubleUnitsPerEm, 0).Bounds.Width).IsEqualTo(Side * doubleScale).Within(Tolerance);
    }

    /// <summary>An FDSelect table of format 4 gives each glyph the Font DICT it names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontDictionarySelectOfFormatFourAssignsDictionaries()
    {
        const int bias = -107;
        byte[][] subroutines = [CharString(Side, 0, 0, Side, -Side, 0, RelativeLine)];
        var viaSubroutine = CharString(Start, Start, RelativeMove, bias, CallSubroutine);
        var face = Open(new([[], Square(), viaSubroutine, []], LocalSubroutines: subroutines, SecondDictionary: true), advances: [0, Advance, Advance, 0]);

        await Assert.That(face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(face.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0).Bounds.Width).IsEqualTo(Side).Within(Tolerance);
    }

    /// <summary>A subset of a CFF2 face is an OpenType font with CFF outlines that keeps the requested glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfACff2FaceIsACffFont()
    {
        var source = Open(new([[], Square(), Square(), Square()]), advances: [0, Advance, Advance, Advance]);

        var subset = source.ComputeSubset([1]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(subset).Uri);

        await Assert.That(face.GlyphCount).IsEqualTo(SecondGlyph);
        var expected = source.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(expected.X).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(expected.Width).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(expected.Height).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(source.AdvanceWidths[1]);
    }

    /// <summary>Draws the square of the tests: a move and three lines, the last contour edge implied.</summary>
    /// <returns>The charstring.</returns>
    private static byte[] Square() => CharString(Start, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);

    /// <summary>Opens a font with the given parts.</summary>
    /// <param name="spec">The parts of the CFF2 table.</param>
    /// <param name="advances">The advance widths, or the default for two glyphs.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(Spec spec, int[]? advances = null) => CreateFace(spec, UnitsPerEm, advances);

    /// <summary>Opens a font with the given parts and design units.</summary>
    /// <param name="spec">The parts of the CFF2 table.</param>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <param name="advances">The advance widths, or the default for the glyphs of the specification.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface CreateFace(Spec spec, int unitsPerEm, int[]? advances = null)
    {
        var widths = advances ?? new int[spec.CharStrings.Length];
        if (advances is null)
        {
            Array.Fill(widths, Advance);
        }

        return new(new GlyphTypefaceContractTests.FontFixture(CreateFont(spec, unitsPerEm, widths)).Uri);
    }
}
