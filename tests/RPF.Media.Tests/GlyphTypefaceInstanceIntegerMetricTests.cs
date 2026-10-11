// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>
/// Checks that an instance of a variable font reports integer design metrics, as DirectWrite does, in its italic simulation and in its subsets too, that a
/// subset carries no table of exact values, that the side bearings of a CFF2 instance come from its charstring, and that the control values of the instance
/// follow its 'cvar' table.
/// </summary>
public sealed class GlyphTypefaceInstanceIntegerMetricTests
{
    /// <summary>The design units per em as a double.</summary>
    private const double Em = FractionalVariableFont.UnitsPerEm;

    /// <summary>The tolerance of a result.</summary>
    private const double Precision = 1e-9;

    /// <summary>The glyph of the square.</summary>
    private const ushort Square = FractionalVariableFont.SquareGlyph;

    /// <summary>The tag of the private table of exact values, 'RPFI'.</summary>
    private const uint ExactValueTag = 0x52504649;

    /// <summary>The advance of the square at the Semi instance: the phantom points give 602 - 0.5 = 601.5, reported as 602.</summary>
    private const double SemiAdvance = 602;

    /// <summary>The left side bearing of the square at the Semi instance: 0.5, reported as 1.</summary>
    private const double SemiBearing = 1;

    /// <summary>The right side bearing of the square at the Semi instance: the rounded box is 1 to 502, so 602 - 1 - 501.</summary>
    private const double SemiRightBearing = 100;

    /// <summary>The left of the outline of the subset: the glyph data of the subset is the rounded glyph data of the instance, from 1 to 502.</summary>
    private const double SubsetLeft = 1;

    /// <summary>The width of the outline of the subset: 502 - 1.</summary>
    private const double SubsetWidth = 501;

    /// <summary>The height of the outline of the subset: the top 700.5 rounded to 701.</summary>
    private const double SubsetHeight = 701;

    /// <summary>The y delta of the top corners at the heaviest weight that puts the top of the Semi instance at 700 + 17.5 = 717.5.</summary>
    private const int ItalicTopDelta = 35;

    /// <summary>
    /// The italic right side bearing at the Semi instance: the top 717.5 is reported as 718, whose native shear is floor(718 * 87 / 256) = floor(244.01) = 244,
    /// taken from the right side bearing 100, so 100 - 244 = -144. The unrounded top would give floor(243.83) = 243.
    /// </summary>
    private const double ItalicRightBearing = -144;

    /// <summary>The control value of the font at the default instance.</summary>
    private const short ControlValue = -7;

    /// <summary>The control value at the Semi instance: -7 + 5 * 0.5 = -4.5, rounded away from zero.</summary>
    private const short SemiControlValue = -5;

    /// <summary>The design units per em of the CFF2 font.</summary>
    private const int Cff2UnitsPerEm = 1000;

    /// <summary>The advance of the CFF2 glyph at the default instance.</summary>
    private const int Cff2Advance = 600;

    /// <summary>The first coordinate of the CFF2 square at the default instance.</summary>
    private const int Cff2Start = 100;

    /// <summary>The side of the CFF2 square.</summary>
    private const int Cff2Side = 200;

    /// <summary>The move of the first coordinate of the CFF2 square at the heaviest weight; half of it is 10.5.</summary>
    private const int Cff2StartDelta = 21;

    /// <summary>The change of the advance at the heaviest weight; half of it is 50.5.</summary>
    private const int Cff2AdvanceDelta = 101;

    /// <summary>The index of the CFF2 instance halfway to the heaviest weight.</summary>
    private const int Cff2Semi = 2;

    /// <summary>The advance of the CFF2 glyph at the middle instance: 600 + 50.5 = 650.5, reported as 651.</summary>
    private const double Cff2SemiAdvance = 651;

    /// <summary>The left side bearing of the CFF2 glyph at the middle instance: the left edge of the charstring, 100 + 10.5, reported by its floor, 110.</summary>
    private const double Cff2SemiBearing = 110;

    /// <summary>The right side bearing of the CFF2 glyph at the middle instance: the right edge 310.5 is reported by its ceiling, so 651 - 311 = 340.</summary>
    private const double Cff2SemiRightBearing = 340;

    /// <summary>The italic left side bearing of the CFF2 glyph: 110 + floor(100 * 87 / 256) = 110 + 33.</summary>
    private const double Cff2ItalicBearing = 143;

    /// <summary>The weight of the default CFF2 instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight of the heaviest CFF2 instance.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The lightest weight of the CFF2 axis.</summary>
    private const int LightWeight = 100;

    /// <summary>The weight of the middle CFF2 instance.</summary>
    private const int SemiWeight = 650;

    /// <summary>The name identifier of the first CFF2 instance.</summary>
    private const int RegularName = 256;

    /// <summary>The name identifier of the second CFF2 instance.</summary>
    private const int HeavyName = 257;

    /// <summary>The name identifier of the third CFF2 instance.</summary>
    private const int SemiName = 258;

    /// <summary>The name identifier of the CFF2 axis.</summary>
    private const int AxisName = 300;

    /// <summary>The metrics of a TrueType instance are integers: the rounded advance and left side bearing and the rounded box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrueTypeInstanceMetricsAreIntegers()
    {
        var face = OpenSemi(FractionalVariableFont.Create("Rpf Integer Metrics"), StyleSimulations.None);

        await Assert.That(face.AdvanceWidths[Square] * Em).IsEqualTo(SemiAdvance).Within(Precision);
        await Assert.That(face.LeftSideBearings[Square] * Em).IsEqualTo(SemiBearing).Within(Precision);
        await Assert.That(face.RightSideBearings[Square] * Em).IsEqualTo(SemiRightBearing).Within(Precision);
    }

    /// <summary>
    /// The subset of a TrueType instance has the rounded glyph data and the integer metrics of the instance and carries no table of exact values: a subset
    /// that WPF writes holds standard tables only.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfTrueTypeInstanceHasTheIntegerMetrics()
    {
        var bytes = OpenSemi(FractionalVariableFont.Create("Rpf Integer Subset"), StyleSimulations.None).ComputeSubset([Square]);
        var subset = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        var bounds = subset.GetGlyphOutline(Square, Em, 0).Bounds;
        await Assert.That(HasExactValueTable(bytes)).IsFalse();
        await Assert.That(bounds.X).IsEqualTo(SubsetLeft).Within(Precision);
        await Assert.That(bounds.Width).IsEqualTo(SubsetWidth).Within(Precision);
        await Assert.That(bounds.Height).IsEqualTo(SubsetHeight).Within(Precision);
        await Assert.That(subset.AdvanceWidths[Square] * Em).IsEqualTo(SemiAdvance).Within(Precision);
        await Assert.That(subset.LeftSideBearings[Square] * Em).IsEqualTo(SemiBearing).Within(Precision);
        await Assert.That(subset.RightSideBearings[Square] * Em).IsEqualTo(SemiRightBearing).Within(Precision);
    }

    /// <summary>The italic simulation of a TrueType instance shears the reported, rounded top of the glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItalicTrueTypeInstanceShearsTheReportedBounds()
    {
        var face = OpenSemi(FractionalVariableFont.CreateWithTopDelta("Rpf Integer Italic", ItalicTopDelta), StyleSimulations.ItalicSimulation);

        await Assert.That(face.AdvanceWidths[Square] * Em).IsEqualTo(SemiAdvance).Within(Precision);
        await Assert.That(face.LeftSideBearings[Square] * Em).IsEqualTo(SemiBearing).Within(Precision);
        await Assert.That(face.RightSideBearings[Square] * Em).IsEqualTo(ItalicRightBearing).Within(Precision);
    }

    /// <summary>The control values of an instance are varied by the 'cvar' table and rounded, and the subset of the instance keeps them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfInstanceHasVariedControlValues()
    {
        var font = WithControlValue(FractionalVariableFont.Create("Rpf Integer Cvar", cvar: FractionalVariableFont.CvarKind.Valid));
        var subset = OpenSemi(font, StyleSimulations.None).ComputeSubset([Square]);

        await Assert.That(ReadControlValue(subset)).IsEqualTo(SemiControlValue);
    }

    /// <summary>A malformed 'cvar' table leaves the control values of an instance as they are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedCvarKeepsTheControlValues()
    {
        var font = WithControlValue(FractionalVariableFont.Create("Rpf Integer Bad Cvar", cvar: FractionalVariableFont.CvarKind.Malformed));
        var subset = OpenSemi(font, StyleSimulations.None).ComputeSubset([Square]);

        await Assert.That(ReadControlValue(subset)).IsEqualTo(ControlValue);
    }

    /// <summary>A CFF2 instance reports its advance as the rounded 'HVAR' result and its side bearings from the edges of its charstring.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Cff2InstanceMetricsAreIntegers()
    {
        var face = OpenCff2(StyleSimulations.None);

        await Assert.That(face.AdvanceWidths[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiAdvance).Within(Precision);
        await Assert.That(face.LeftSideBearings[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiBearing).Within(Precision);
        await Assert.That(face.RightSideBearings[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiRightBearing).Within(Precision);
    }

    /// <summary>The italic simulation of a CFF2 instance adds the native shear to the reported left edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItalicCff2InstanceShearsTheReportedLeftEdge()
    {
        var face = OpenCff2(StyleSimulations.ItalicSimulation);

        await Assert.That(face.LeftSideBearings[1] * Cff2UnitsPerEm).IsEqualTo(Cff2ItalicBearing).Within(Precision);
    }

    /// <summary>The subset of a CFF2 instance has the integer metrics of the instance and no table of exact values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfCff2InstanceHasTheIntegerMetrics()
    {
        var bytes = OpenCff2(StyleSimulations.None).ComputeSubset([1]);
        var subset = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(HasExactValueTable(bytes)).IsFalse();
        await Assert.That(subset.AdvanceWidths[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiAdvance).Within(Precision);
        await Assert.That(subset.LeftSideBearings[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiBearing).Within(Precision);
        await Assert.That(subset.RightSideBearings[1] * Cff2UnitsPerEm).IsEqualTo(Cff2SemiRightBearing).Within(Precision);
    }

    /// <summary>The subset of a static font has no table of exact values either.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfStaticFontHasNoExactValueTable()
    {
        var tables = SyntheticSfnt.ReadTables(FractionalVariableFont.Create("Rpf Integer Static"));
        _ = tables.RemoveAll(static table => table.Tag is SyntheticVariations.FvarTag or SyntheticVariations.GvarTag);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables)).Uri);

        await Assert.That(HasExactValueTable(face.ComputeSubset([Square]))).IsFalse();
    }

    /// <summary>Opens the Semi instance of a TrueType variable font.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="simulations">The style simulations.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface OpenSemi(byte[] font, StyleSimulations simulations)
    {
        var uri = new GlyphTypefaceContractTests.FontFixture(font).Uri;
        return new(new Uri($"{uri.AbsoluteUri}#{FractionalVariableFont.InstanceFaceIndex(FractionalVariableFont.Semi)}"), simulations);
    }

    /// <summary>Adds a 'cvt ' table with one control value to a font.</summary>
    /// <param name="font">The font bytes.</param>
    /// <returns>The new font bytes.</returns>
    private static byte[] WithControlValue(byte[] font) =>
        SyntheticSfnt.WithTable(font, FractionalVariableFont.ControlValueTag, FractionalVariableFont.ControlValues(ControlValue));

    /// <summary>Reads the first control value of a font.</summary>
    /// <param name="font">The font bytes.</param>
    /// <returns>The value.</returns>
    private static short ReadControlValue(byte[] font)
    {
        foreach (var (tag, data) in SyntheticSfnt.ReadTables(font))
        {
            if (tag == FractionalVariableFont.ControlValueTag)
            {
                return BinaryPrimitives.ReadInt16BigEndian(data);
            }
        }

        throw new InvalidOperationException("The font has no control value table.");
    }

    /// <summary>Gets whether a font has the private table of exact values.</summary>
    /// <param name="font">The font bytes.</param>
    /// <returns>Whether the font has the table.</returns>
    private static bool HasExactValueTable(byte[] font)
    {
        foreach (var (tag, _) in SyntheticSfnt.ReadTables(font))
        {
            if (tag == ExactValueTag)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Opens the middle instance of a CFF2 font whose square has a blended first coordinate and whose 'HVAR' table changes the advance.</summary>
    /// <param name="simulations">The style simulations.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface OpenCff2(StyleSimulations simulations)
    {
        var program = CharString(Cff2Start, Cff2StartDelta, 1, Blend, Cff2Start, RelativeMove, Cff2Side, 0, 0, Cff2Side, -Cff2Side, 0, RelativeLine);
        var font = CreateFont(new Spec([[], program], RegionCounts: [1], Regions: [(0.0, 1.0, 1.0)]), Cff2UnitsPerEm, Cff2Advance, Cff2Advance);
        var tables = SyntheticSfnt.ReadTables(font);
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)LightWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[] { (RegularName, [RegularWeight]), (HeavyName, [HeavyWeight]), (SemiName, [SemiWeight]) };
        tables.Add((SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)));
        tables.Add((SyntheticVariations.HvarTag, SyntheticVariations.Hvar([(0.0, 1.0, 1.0)], [[0], [Cff2AdvanceDelta]])));
        var uri = new GlyphTypefaceContractTests.FontFixture(SyntheticSfnt.Build(SyntheticSfnt.PostScriptVersion, tables)).Uri;
        return new(new Uri($"{uri.AbsoluteUri}#{VariableFontFixture.InstanceFaceIndex(Cff2Semi)}"), simulations);
    }
}
