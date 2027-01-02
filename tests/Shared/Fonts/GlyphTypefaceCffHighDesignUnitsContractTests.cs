// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Exercises CFF1 outlines and metrics for faces with high design scales.</summary>
public sealed class GlyphTypefaceCffHighDesignUnitsContractTests
{
    /// <summary>The empty .notdef glyph.</summary>
    private const ushort EmptyGlyph = 0;

    /// <summary>The glyph with signed-boundary horizontal metrics.</summary>
    private const ushort CapGlyph = 1;

    /// <summary>The glyph with ordinary horizontal metrics.</summary>
    private const ushort XGlyph = 2;

    /// <summary>A glyph with an empty program in the uniform matrix fixture.</summary>
    private const ushort EmptyProgramGlyph = 3;

    /// <summary>A lower power-of-two design scale that exposes the control outline without changing its fixed coordinates.</summary>
    private const int ControlUnitsPerEm = 4096;

    /// <summary>Checks that exact uniform shrink matrices render the pretransformed glyphs at high design scales.</summary>
    /// <param name="unitsPerEm">The selected face's design units per em.</param>
    /// <param name="factor">The multiplier of the reciprocal design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, .25)]
    [Arguments(13_108, .5)]
    [Arguments(13_108, .75)]
    [Arguments(14_000, .25)]
    [Arguments(14_000, .5)]
    [Arguments(14_000, .75)]
    [Arguments(16_384, .25)]
    [Arguments(16_384, .5)]
    [Arguments(16_384, .75)]
    public async Task UniformShrinkMatrixMatchesPretransformedCharStrings(int unitsPerEm, double factor)
    {
        var font = CreateCffUniformMatrixFace(unitsPerEm, factor, 1);
        var pretransformed = CreateCffUniformMatrixFace(ControlUnitsPerEm, 1, factor);

        foreach (var collection in new[] { false, true })
        {
            var face = GlyphTypefaceCffContractTests.CreateFace(collection ? WrapCffInCollection(font) : font, collection ? "#1" : string.Empty);
            var control = GlyphTypefaceCffContractTests.CreateFace(collection ? WrapCffInCollection(pretransformed) : pretransformed, collection ? "#1" : string.Empty);
            await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);

            foreach (var glyph in new ushort[] { 0, CapGlyph, XGlyph, EmptyProgramGlyph })
            {
                await AssertShrinkMetrics(face, control, glyph, unitsPerEm);
            }

            foreach (var glyph in new ushort[] { 0, CapGlyph, XGlyph, EmptyProgramGlyph, GlyphCount, ushort.MaxValue })
            {
                await AssertShrinkOutlines(face, control, glyph, unitsPerEm);
            }
        }
    }

    /// <summary>Uses table metrics for both drawn and empty Type 2 programs.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale, or null to omit FontMatrix.</param>
    /// <param name="verticalMetrics">Whether the font has explicit vertical metrics.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, null, false, false)]
    [Arguments(13_108, 1D, true, false)]
    [Arguments(16_384, 1D, false, false)]
    [Arguments(16_384, null, true, false)]
    [Arguments(13_108, null, true, true)]
    [Arguments(16_384, null, false, true)]
    [Arguments(13_108, 1.5, false, false)]
    [Arguments(13_108, 2D, true, true)]
    [Arguments(13_108, 4D, false, true)]
    [Arguments(14_000, 1.5, true, false)]
    [Arguments(14_000, 2D, false, true)]
    [Arguments(14_000, 4D, true, true)]
    [Arguments(16_384, 1.5, false, true)]
    [Arguments(16_384, 2D, true, false)]
    [Arguments(16_384, 4D, true, true)]
    public async Task GlyphMetricsUseTablesAndZeroBounds(int unitsPerEm, double? matrixFactor, bool verticalMetrics, bool collection)
    {
        const double advanceHeight = 1000;
        const double explicitTop = 100;
        const double synthesizedTop = 800;
        const double emptyAdvanceWidth = 600;
        const double ordinaryAdvanceWidth = 789;
        const double ordinaryLeftBearing = -123;
        const double ordinaryRightBearing = ordinaryAdvanceWidth - ordinaryLeftBearing;
        var font = CreateCffHighDesignUnits(unitsPerEm, matrixFactor, verticalMetrics, collection, (0, 0));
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
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(advanceHeight * (1D / unitsPerEm));
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / unitsPerEm);
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((advanceHeight - top) / unitsPerEm);
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(0D);
        }
    }

    /// <summary>Returns fresh mutable empty paths for every tested size that converts to a positive float.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale, or null to omit FontMatrix.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, null, false)]
    [Arguments(13_108, null, true)]
    [Arguments(13_108, 1D, false)]
    [Arguments(13_108, 1D, true)]
    [Arguments(13_108, 1.5, false)]
    [Arguments(13_108, 1.5, true)]
    [Arguments(13_108, 2D, false)]
    [Arguments(13_108, 2D, true)]
    [Arguments(13_108, 4D, false)]
    [Arguments(13_108, 4D, true)]
    [Arguments(16_384, null, false)]
    [Arguments(16_384, null, true)]
    [Arguments(16_384, 1D, false)]
    [Arguments(16_384, 1D, true)]
    [Arguments(16_384, 1.5, false)]
    [Arguments(16_384, 1.5, true)]
    [Arguments(16_384, 2D, false)]
    [Arguments(16_384, 2D, true)]
    [Arguments(16_384, 4D, false)]
    [Arguments(16_384, 4D, true)]
    public async Task GetGlyphOutlineReturnsFreshEmptyPaths(int unitsPerEm, double? matrixFactor, bool collection)
    {
        const double halfwayToSmallestFloat = (double)float.Epsilon / 2;
        const float minimumNormalFloat = 1.17549435E-38F;
        double[] sizes =
        [
            double.BitIncrement(halfwayToSmallestFloat),
            float.Epsilon,
            float.BitDecrement(minimumNormalFloat),
            minimumNormalFloat,
            1E-20D,
            37.253D,
            float.MaxValue,
            double.MaxValue,
            double.PositiveInfinity,
        ];
        var font = CreateCffHighDesignUnits(unitsPerEm, matrixFactor, false, collection, (0, 0));
        var face = GlyphTypefaceCffContractTests.CreateFace(font, collection ? "#1" : string.Empty);

        foreach (var size in sizes)
        {
            foreach (var glyph in new[] { EmptyGlyph, CapGlyph, ushort.MaxValue })
            {
                var path = (await Assert.That(face.GetGlyphOutline(glyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
                await Assert.That(path.Figures.Count).IsEqualTo(0);
                await Assert.That(path.Bounds.IsEmpty).IsTrue();
                await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
                await Assert.That(path.IsFrozen).IsFalse();

                path.FillRule = FillRule.EvenOdd;
                path.Figures.Add(new());
                var fresh = (await Assert.That(face.GetGlyphOutline(glyph, size, double.PositiveInfinity)).IsTypeOf<PathGeometry>())!;
                await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
                await Assert.That(fresh.FillRule).IsEqualTo(FillRule.Nonzero);
                await Assert.That(fresh.Figures.Count).IsEqualTo(0);
            }
        }
    }

    /// <summary>Rejects rendering sizes that convert to zero, a negative float or NaN.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale, or null to omit FontMatrix.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, null, false)]
    [Arguments(13_108, null, true)]
    [Arguments(13_108, 1D, false)]
    [Arguments(13_108, 1D, true)]
    [Arguments(13_108, 1.5, false)]
    [Arguments(13_108, 1.5, true)]
    [Arguments(13_108, 2D, false)]
    [Arguments(13_108, 2D, true)]
    [Arguments(13_108, 4D, false)]
    [Arguments(13_108, 4D, true)]
    [Arguments(16_384, null, false)]
    [Arguments(16_384, null, true)]
    [Arguments(16_384, 1D, false)]
    [Arguments(16_384, 1D, true)]
    [Arguments(16_384, 1.5, false)]
    [Arguments(16_384, 1.5, true)]
    [Arguments(16_384, 2D, false)]
    [Arguments(16_384, 2D, true)]
    [Arguments(16_384, 4D, false)]
    [Arguments(16_384, 4D, true)]
    public async Task GetGlyphOutlineRejectsInvalidRenderingSizes(int unitsPerEm, double? matrixFactor, bool collection)
    {
        const double halfwayToSmallestFloat = (double)float.Epsilon / 2;
        double[] sizes = [0D, -0D, double.Epsilon, halfwayToSmallestFloat, -(double)float.Epsilon, -1D, double.NegativeInfinity, double.NaN];
        var font = CreateCffHighDesignUnits(unitsPerEm, matrixFactor, false, collection, (0, 0));
        var face = GlyphTypefaceCffContractTests.CreateFace(font, collection ? "#1" : string.Empty);

        foreach (var size in sizes)
        {
            foreach (var glyph in new[] { EmptyGlyph, CapGlyph, ushort.MaxValue })
            {
                var error = await Assert.That(() => face.GetGlyphOutline(glyph, size, double.NaN)).ThrowsExactly<ArgumentException>();
                await Assert.That(error!.ParamName).IsNull();
                await Assert.That(error.Message).IsEqualTo("Value does not fall within the expected range.");
            }
        }
    }

    /// <summary>Preserves the empty fallback outline and table bearings when italic simulation is requested.</summary>
    /// <param name="unitsPerEm">The selected face's design scale.</param>
    /// <param name="matrixFactor">The multiplier of the reciprocal design scale.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13_108, 1.5, false)]
    [Arguments(16_384, 4D, true)]
    public async Task ItalicSimulationPreservesExpansionFallback(int unitsPerEm, double matrixFactor, bool collection)
    {
        var font = CreateCffHighDesignUnits(unitsPerEm, matrixFactor, true, collection, (0, 0));
        var face = GlyphTypefaceCffContractTests.CreateFace(font, collection ? "#1" : string.Empty);
        var simulated = new GlyphTypeface(face.FontUri, StyleSimulations.ItalicSimulation);

        await Assert.That(simulated.GetGlyphOutline(XGlyph, unitsPerEm, 0).Bounds.IsEmpty).IsTrue();
        await Assert.That(simulated.AdvanceWidths[XGlyph]).IsEqualTo(face.AdvanceWidths[XGlyph]);
        await Assert.That(simulated.LeftSideBearings[XGlyph]).IsEqualTo(face.LeftSideBearings[XGlyph]);
        await Assert.That(simulated.RightSideBearings[XGlyph]).IsEqualTo(face.RightSideBearings[XGlyph]);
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
        var font = CreateCffHighDesignUnits(unitsPerEm, null, false, false, (rawCap, rawX));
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
        var font = CreateCffHighDesignUnits(unitsPerEm, null, false, false, null);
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

    /// <summary>Compares all seven metric dictionaries after normalizing the control to the selected design scale.</summary>
    /// <param name="actual">The high-design-scale face with an explicit shrink matrix.</param>
    /// <param name="control">The lower-design-scale face with pretransformed charstrings.</param>
    /// <param name="glyph">The in-range glyph index.</param>
    /// <param name="unitsPerEm">The selected face's design units per em.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertShrinkMetrics(GlyphTypeface actual, GlyphTypeface control, ushort glyph, int unitsPerEm)
    {
        // Undo normalization to compare design metrics without the rounding error of the em conversion.
        const int designMetricDecimalPlaces = 8;
        double DesignMetric(double metric) => Math.Round(metric * unitsPerEm, designMetricDecimalPlaces);

        await Assert.That(DesignMetric(actual.AdvanceWidths[glyph])).IsEqualTo(control.AdvanceWidths[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.LeftSideBearings[glyph])).IsEqualTo(control.LeftSideBearings[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.RightSideBearings[glyph])).IsEqualTo(control.RightSideBearings[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.AdvanceHeights[glyph])).IsEqualTo(control.AdvanceHeights[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.TopSideBearings[glyph])).IsEqualTo(control.TopSideBearings[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.BottomSideBearings[glyph])).IsEqualTo(control.BottomSideBearings[glyph] * ControlUnitsPerEm);
        await Assert.That(DesignMetric(actual.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]))
            .IsEqualTo(control.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph] * ControlUnitsPerEm);
    }

    /// <summary>Compares the exact projected path of a drawn, empty or out-of-range glyph.</summary>
    /// <param name="actual">The high-design-scale face with an explicit shrink matrix.</param>
    /// <param name="control">The lower-design-scale face with pretransformed charstrings.</param>
    /// <param name="glyph">The requested glyph index.</param>
    /// <param name="unitsPerEm">The selected face's design units per em.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertShrinkOutlines(GlyphTypeface actual, GlyphTypeface control, ushort glyph, int unitsPerEm)
    {
        const double fractionalSize = 37.253;
        const double subpixelSize = .125;
        const double tinySize = .0001;
        var controlGlyph = glyph < GlyphCount ? glyph : (ushort)0;
        var designOutline = PathGeometry.CreateFromGeometry(control.GetGlyphOutline(controlGlyph, ControlUnitsPerEm, 0));
        await Assert.That(designOutline.IsEmpty()).IsEqualTo(glyph == EmptyProgramGlyph);

        foreach (var size in new[] { unitsPerEm, fractionalSize, subpixelSize, tinySize, float.Epsilon, float.MaxValue })
        {
            var expected = ProjectControlOutline(designOutline, size, unitsPerEm);
            var outline = actual.GetGlyphOutline(glyph, size, double.NaN);
            await Assert.That(outline.IsEmpty()).IsEqualTo(glyph == EmptyProgramGlyph);
            await Assert.That(outline.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Projects the pretransformed design outline using the native single-precision fixed-coordinate scale.</summary>
    /// <param name="control">The pretransformed outline at its design size.</param>
    /// <param name="renderingSize">The requested rendering size in device-independent pixels.</param>
    /// <param name="unitsPerEm">The selected face's design units per em.</param>
    /// <returns>The expected path in rendering coordinates.</returns>
    private static PathGeometry ProjectControlOutline(PathGeometry control, double renderingSize, int unitsPerEm)
    {
        const int ticksPerUnit = 65_536;
        var scale = (float)renderingSize / ticksPerUnit / unitsPerEm;
        Point Project(Point point)
        {
            var x = (float)(point.X * ticksPerUnit) * scale;
            var y = (float)(point.Y * ticksPerUnit) * scale;
            return new(x == 0 ? 0 : x, y == 0 ? 0 : y);
        }

        var expected = new PathGeometry { FillRule = control.FillRule };
        foreach (var figure in control.Figures)
        {
            var projected = new PathFigure { StartPoint = Project(figure.StartPoint), IsClosed = figure.IsClosed, IsFilled = figure.IsFilled };
            foreach (var segment in figure.Segments)
            {
                projected.Segments.Add(segment switch
                {
                    LineSegment line => new LineSegment(Project(line.Point), line.IsStroked),
                    BezierSegment cubic => new BezierSegment(Project(cubic.Point1), Project(cubic.Point2), Project(cubic.Point3), cubic.IsStroked),
                    _ => throw new InvalidOperationException($"Unexpected control segment type {segment.GetType()}."),
                });
            }

            expected.Figures.Add(projected);
        }

        return expected;
    }
}
