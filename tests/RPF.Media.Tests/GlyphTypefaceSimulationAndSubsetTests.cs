// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>Checks the vertical origins of CFF fonts, the emboldened outlines of bold simulation, and subsets of CFF fonts.</summary>
public sealed class GlyphTypefaceSimulationAndSubsetTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The first coordinate of the square.</summary>
    private const int Start = 100;

    /// <summary>The side of the square.</summary>
    private const int Side = 200;

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The one-em widening that bold simulation applies to advances and to the stems of outlines.</summary>
    private const double BoldGrowth = UnitsPerEm / 50D;

    /// <summary>The advance width of the glyphs, in design units.</summary>
    private const int Advance = 600;

    /// <summary>The index of the second glyph.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The divisor that gives the growth of one side of a stem.</summary>
    private const double HalfGrowth = 2;

    /// <summary>The vertical origin of glyphs without a VORG record.</summary>
    private const int DefaultOrigin = 900;

    /// <summary>The vertical origin of the square glyph in the VORG table.</summary>
    private const int SquareOrigin = 950;

    /// <summary>The top side bearing of a glyph follows its vertical origin in the VORG table of a CFF font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalOriginComesFromTheVorgTable()
    {
        var spec = new Spec([[], Square(), Square()]);
        var font = CreateFont(spec, UnitsPerEm, 0, Advance, Advance);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(SyntheticSfnt.WithTable(font, SyntheticSfnt.VorgTag, SyntheticSfnt.Vorg(DefaultOrigin, (1, SquareOrigin)))).Uri);

        await Assert.That(face.TopSideBearings[1]).IsEqualTo((double)(SquareOrigin - Start - Side) / UnitsPerEm);
        await Assert.That(face.TopSideBearings[SecondGlyph]).IsEqualTo((double)(DefaultOrigin - Start - Side) / UnitsPerEm);
    }

    /// <summary>A VORG table in a font with TrueType outlines is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VorgTableOfATrueTypeFontIsIgnored()
    {
        var bytes = ControlledTrueTypeFont.Create();
        var expected = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri).TopSideBearings[1];
        var withVorg = SyntheticSfnt.WithTable(bytes, SyntheticSfnt.VorgTag, SyntheticSfnt.Vorg(DefaultOrigin));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(withVorg).Uri);

        await Assert.That(face.TopSideBearings[1]).IsEqualTo(expected);
    }

    /// <summary>Bold simulation grows the outline by the widening of the advance, keeping its left edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldSimulationEmboldensTheOutline()
    {
        var uri = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri;
        var regular = new GlyphTypeface(uri).GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        var bold = new GlyphTypeface(uri, StyleSimulations.BoldSimulation).GetGlyphOutline(1, UnitsPerEm, 0).Bounds;

        await Assert.That(bold.X).IsEqualTo(regular.X).Within(Tolerance);
        await Assert.That(bold.Width).IsGreaterThanOrEqualTo(regular.Width + BoldGrowth - Tolerance);
        await Assert.That(bold.Height).IsGreaterThanOrEqualTo(regular.Height + BoldGrowth - Tolerance);
        await Assert.That(bold.Bottom).IsGreaterThanOrEqualTo(regular.Bottom + (BoldGrowth / HalfGrowth) - Tolerance);
    }

    /// <summary>Bold simulation of a rectangle moves every edge by half the growth and shifts the outline to keep the left edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldSimulationOfARectangleGrowsExactly()
    {
        var spec = new Spec([[], CharString(Start, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine)]);
        var uri = new GlyphTypefaceContractTests.FontFixture(CreateFont(spec, UnitsPerEm, 0, Advance)).Uri;
        var bold = new GlyphTypeface(uri, StyleSimulations.BoldSimulation).GetGlyphOutline(1, UnitsPerEm, 0).Bounds;

        await Assert.That(bold.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(bold.Width).IsEqualTo(Side + BoldGrowth).Within(Tolerance);
        await Assert.That(bold.Height).IsEqualTo(Side + BoldGrowth).Within(Tolerance);
        await Assert.That(bold.Y).IsEqualTo(-(Start + Side) - (BoldGrowth / HalfGrowth)).Within(Tolerance);
    }

    /// <summary>A sideways run of an italic-simulated face rotates the sheared outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SidewaysRunUsesTheShearedOutline()
    {
        var spec = new Spec([[], Square()]);
        var uri = new GlyphTypefaceContractTests.FontFixture(CreateFont(spec, UnitsPerEm, 0, Advance)).Uri;
        var upright = new GlyphTypeface(uri);
        var italic = new GlyphTypeface(uri, StyleSimulations.ItalicSimulation);

        var uprightBounds = BuildSideways(upright).Bounds;
        var italicBounds = BuildSideways(italic).Bounds;

        await Assert.That(italicBounds.Height).IsGreaterThan(uprightBounds.Height + 1);
        await Assert.That(italicBounds.Width).IsEqualTo(uprightBounds.Width).Within(Tolerance);
    }

    /// <summary>A subset of a CFF1 face is a CFF font that draws the requested glyphs like the source and leaves the others empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfACffFaceKeepsTheRequestedGlyphs()
    {
        const ushort kept = 2;
        var source = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateCff(GlyphTypefaceCffContractTests.MixedOutline())).Uri);

        var subset = source.ComputeSubset([kept]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(subset).Uri);

        var expected = source.GetGlyphOutline(kept, UnitsPerEm, 0).Bounds;
        var bounds = face.GetGlyphOutline(kept, UnitsPerEm, 0).Bounds;
        await Assert.That(face.GlyphCount).IsEqualTo(kept + 1);
        await Assert.That(bounds.X).IsEqualTo(expected.X).Within(Tolerance);
        await Assert.That(bounds.Y).IsEqualTo(expected.Y).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(expected.Width).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(expected.Height).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[kept]).IsEqualTo(source.AdvanceWidths[kept]);
        await Assert.That(face.GetGlyphOutline(1, UnitsPerEm, 0).IsEmpty()).IsTrue();
    }

    /// <summary>A glyph index outside a CFF face is rejected by the subset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetRejectsAGlyphOutsideTheCffFace()
    {
        var source = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateCff(GlyphTypefaceCffContractTests.MixedOutline())).Uri);

        await Assert.That(() => source.ComputeSubset([ushort.MaxValue])).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Draws the square of the tests.</summary>
    /// <returns>The charstring.</returns>
    private static byte[] Square() => CharString(Start, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);

    /// <summary>Builds the geometry of a sideways run of glyph one.</summary>
    /// <param name="face">The face of the run.</param>
    /// <returns>The geometry.</returns>
    private static Geometry BuildSideways(GlyphTypeface face)
    {
        const double size = 100;
        var run = new GlyphRun(face, 0, true, size, 1, [1], default(Point), [size], null!, null!, null!, null!, null!, null!);
        return run.BuildGeometry();
    }
}
