// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the CFF2 blend operator with two regions, the variation store selection by the 'vsindex' operator, and the vertical metrics of an
/// instance of a CFF2 font whose 'VVAR' table has advance height, top side bearing and vertical origin mappings.
/// </summary>
public sealed class GlyphTypefaceCff2BlendTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The advance width of the glyphs.</summary>
    private const int Advance = 600;

    /// <summary>The first coordinate of the square at the default instance, and its y coordinate.</summary>
    private const int Start = 100;

    /// <summary>The side of the square.</summary>
    private const int Side = 200;

    /// <summary>The delta of the first coordinate in the first region, the positive side of the axis.</summary>
    private const int PositiveDelta = 20;

    /// <summary>The delta of the first coordinate in the second region, the negative side of the axis.</summary>
    private const int NegativeDelta = -12;

    /// <summary>The weight of the default instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight of the heaviest value of the axis.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The weight of the lightest value of the axis.</summary>
    private const int LightWeight = 100;

    /// <summary>The weight of the instance halfway to the heaviest weight, which normalizes to 0.5.</summary>
    private const int SemiWeight = 650;

    /// <summary>The weight of the instance halfway to the lightest weight, which normalizes to -0.5.</summary>
    private const int HalfLightWeight = 250;

    /// <summary>The index of the instance at the default weight.</summary>
    private const int RegularInstance = 0;

    /// <summary>The index of the instance at the middle of the upper half.</summary>
    private const int SemiInstance = 1;

    /// <summary>The index of the instance at the heaviest weight.</summary>
    private const int HeavyInstance = 2;

    /// <summary>The index of the instance at the lightest weight.</summary>
    private const int LightInstance = 3;

    /// <summary>The index of the instance at the middle of the lower half.</summary>
    private const int HalfLightInstance = 4;

    /// <summary>The first coordinate at the default instance.</summary>
    private const double RegularStart = Start;

    /// <summary>The first coordinate at the Semi instance: the first region has the scalar 0.5 and the second 0, so 100 + 0.5 * 20 = 110.</summary>
    private const double SemiStart = 110;

    /// <summary>The first coordinate at the heaviest weight: the first region has the scalar 1, so 100 + 20 = 120.</summary>
    private const double HeavyStart = 120;

    /// <summary>The first coordinate at the lightest weight: the second region has the scalar 1, so 100 - 12 = 88.</summary>
    private const double LightStart = 88;

    /// <summary>The first coordinate halfway to the lightest weight: the first region has the scalar 0 and the second 0.5, so 100 - 0.5 * 12 = 94.</summary>
    private const double HalfLightStart = 94;

    /// <summary>The tolerance of an outline coordinate.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>The tolerance of a vertical metric, in design units; the expected values are sums of multiples of 0.5.</summary>
    private const double Precision = 1e-9;

    /// <summary>The name identifier of the axis.</summary>
    private const int AxisName = 300;

    /// <summary>The name identifier of the first instance.</summary>
    private const int FirstName = 256;

    /// <summary>The default vertical origin of the VORG table.</summary>
    private const int DefaultOrigin = 880;

    /// <summary>The vertical origin of the square in the VORG table.</summary>
    private const int SquareOrigin = 900;

    /// <summary>The advance height of the glyphs.</summary>
    private const int AdvanceHeight = 1000;

    /// <summary>The VVAR advance height delta of the square at the heaviest weight.</summary>
    private const int AdvanceHeightDelta = 25;

    /// <summary>The VVAR top side bearing delta of the square at the heaviest weight; the 'VORG' table takes precedence over it.</summary>
    private const int TopBearingDelta = 3;

    /// <summary>The VVAR vertical origin delta of the square at the heaviest weight.</summary>
    private const int OriginDelta = 5;

    /// <summary>The vertical origin at the Semi instance: 900 + 5 * 0.5 = 902.5.</summary>
    private const double SemiOrigin = 902.5;

    /// <summary>The top of the square: its y coordinate is 100 and its side 200.</summary>
    private const double SquareTop = Start + Side;

    /// <summary>The top side bearing at the Semi instance: the origin 902.5 minus the top of the square, 300, is 602.5.</summary>
    private const double SemiTopBearing = SemiOrigin - SquareTop;

    /// <summary>The advance height at the Semi instance: 1000 + 25 * 0.5 = 1012.5.</summary>
    private const double SemiAdvanceHeight = 1012.5;

    /// <summary>The bottom side bearing at the Semi instance: 1012.5 - 602.5 - 200 = 210.</summary>
    private const double SemiBottomBearing = 210;

    /// <summary>The top side bearing at the default instance: 900 - 300 = 600.</summary>
    private const double RegularTopBearing = SquareOrigin - SquareTop;

    /// <summary>The bottom side bearing at the default instance: 1000 - 600 - 200 = 200.</summary>
    private const double RegularBottomBearing = AdvanceHeight - RegularTopBearing - Side;

    /// <summary>The first VVAR item of the top side bearing deltas.</summary>
    private const int TopItem = 2;

    /// <summary>The first VVAR item of the vertical origin deltas.</summary>
    private const int OriginItem = 4;

    /// <summary>The ascent and descent of the 'vhea' table.</summary>
    private const int VerticalExtent = 500;

    /// <summary>The number of regions of the first variation data table.</summary>
    private const int OneRegion = 1;

    /// <summary>The number of regions of the second variation data table.</summary>
    private const int TwoRegions = 2;

    /// <summary>The number of glyphs of the test fonts.</summary>
    private const int GlyphCount = 2;

    /// <summary>The index of the variation data table with one region.</summary>
    private const int OneRegionData = 0;

    /// <summary>The number of values a blend operator of two regions blends.</summary>
    private const int BlendedValues = 1;

    /// <summary>Gets the regions of the first axis: the positive side and the negative side.</summary>
    private static (double Start, double Peak, double End)[] Regions { get; } = [(0.0, 1.0, 1.0), (-1.0, -1.0, 0.0)];

    /// <summary>A blend of one value with two regions takes its default, one delta per region and the count: the Private DICT selects the data with two regions.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <param name="expected">The expected first coordinate of the square.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RegularInstance, RegularStart)]
    [Arguments(SemiInstance, SemiStart)]
    [Arguments(HeavyInstance, HeavyStart)]
    [Arguments(LightInstance, LightStart)]
    [Arguments(HalfLightInstance, HalfLightStart)]
    public async Task BlendWithTwoRegionsSumsTheScaledDeltas(int instance, double expected)
    {
        var program = CharString(Start, PositiveDelta, NegativeDelta, BlendedValues, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont(new([[], program], RegionCounts: [OneRegion, TwoRegions], VariationIndex: 1, Regions: Regions)));
        var face = Open(fixture, instance);

        await Assert.That(face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds.X).IsEqualTo(expected).Within(Tolerance);
    }

    /// <summary>The 'vsindex' operator of a charstring replaces the variation data of the Private DICT, so the blend has one region and ignores the second.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <param name="expected">The expected first coordinate of the square.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SemiInstance, SemiStart)]
    [Arguments(LightInstance, RegularStart)]
    [Arguments(HalfLightInstance, RegularStart)]
    public async Task VariationIndexOperatorSelectsTheVariationData(int instance, double expected)
    {
        var program = CharString(OneRegionData, VariationIndex, Start, PositiveDelta, BlendedValues, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont(new([[], program], RegionCounts: [OneRegion, TwoRegions], VariationIndex: 1, Regions: Regions)));
        var face = Open(fixture, instance);

        await Assert.That(face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds.X).IsEqualTo(expected).Within(Tolerance);
    }

    /// <summary>
    /// The advance height, the top side bearing and the vertical origin of an instance come from 'VVAR', with the origin through its own mapping on top of 'VORG',
    /// and the results are not rounded.
    /// </summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <param name="advanceHeight">The expected advance height, in design units.</param>
    /// <param name="top">The expected top side bearing.</param>
    /// <param name="bottom">The expected bottom side bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RegularInstance, (double)AdvanceHeight, RegularTopBearing, RegularBottomBearing)]
    [Arguments(SemiInstance, SemiAdvanceHeight, SemiTopBearing, SemiBottomBearing)]
    public async Task VvarMapsTheVerticalOriginOfACff2Instance(int instance, double advanceHeight, double top, double bottom)
    {
        var program = CharString(Start, PositiveDelta, BlendedValues, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var font = CreateVariableFont(new([[], program], RegionCounts: [OneRegion], Regions: [Regions[0]]), withVertical: true);
        var face = Open(new(font), instance);

        await Assert.That(face.AdvanceHeights[1] * UnitsPerEm).IsEqualTo(advanceHeight).Within(Precision);
        await Assert.That(face.TopSideBearings[1] * UnitsPerEm).IsEqualTo(top).Within(Precision);
        await Assert.That(face.BottomSideBearings[1] * UnitsPerEm).IsEqualTo(bottom).Within(Precision);
    }

    /// <summary>Opens a named instance of a font.</summary>
    /// <param name="fixture">The fixture that owns the font file.</param>
    /// <param name="instance">The index of the named instance.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(GlyphTypefaceContractTests.FontFixture fixture, int instance) =>
        new(new Uri($"{fixture.Uri.AbsoluteUri}#{VariableFontFixture.InstanceFaceIndex(instance)}"));

    /// <summary>Creates a font with a weight axis and five named instances around a CFF2 table.</summary>
    /// <param name="spec">The CFF2 table.</param>
    /// <param name="withVertical">Whether to add 'vhea', 'vmtx', 'VORG' and 'VVAR' tables.</param>
    /// <returns>The font bytes.</returns>
    private static byte[] CreateVariableFont(Spec spec, bool withVertical = false)
    {
        var tables = SyntheticSfnt.ReadTables(CreateFont(spec, UnitsPerEm, Advance, Advance));
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)LightWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[]
        {
            (FirstName, [RegularWeight]),
            (FirstName + SemiInstance, [SemiWeight]),
            (FirstName + HeavyInstance, [HeavyWeight]),
            (FirstName + LightInstance, [LightWeight]),
            (FirstName + HalfLightInstance, [HalfLightWeight]),
        };
        tables.Add((SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)));
        if (withVertical)
        {
            tables.Add((SyntheticVerticalTables.VheaTag, SyntheticVerticalTables.Vhea(VerticalExtent, -VerticalExtent, GlyphCount)));
            tables.Add((SyntheticVerticalTables.VmtxTag, SyntheticVerticalTables.Vmtx((AdvanceHeight, 0), (AdvanceHeight, (int)RegularTopBearing))));
            tables.Add((SyntheticSfnt.VorgTag, SyntheticSfnt.Vorg(DefaultOrigin, (1, SquareOrigin))));
            int[][] rows = [[0], [AdvanceHeightDelta], [0], [TopBearingDelta], [0], [OriginDelta]];
            tables.Add((SyntheticVerticalTables.VvarTag, SyntheticVerticalTables.Vvar([Regions[0]], rows, [TopItem, TopItem + 1], [OriginItem, OriginItem + 1])));
        }

        return SyntheticSfnt.Build(SyntheticSfnt.PostScriptVersion, tables);
    }
}
