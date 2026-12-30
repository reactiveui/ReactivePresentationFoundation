// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;
using static RPF.Media.Tests.SyntheticCff2;

namespace RPF.Media.Tests;

/// <summary>Checks that the blend operators of a CFF2 charstring are evaluated at a named instance, and that 'HVAR' changes the advances.</summary>
public sealed class GlyphTypefaceCff2InstanceTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The advance width of the glyphs at the default instance.</summary>
    private const int Advance = 600;

    /// <summary>The first coordinate of the square at the default instance.</summary>
    private const int Start = 100;

    /// <summary>The side of the square.</summary>
    private const int Side = 200;

    /// <summary>The move of the first coordinate at the heaviest weight.</summary>
    private const int StartDelta = 20;

    /// <summary>The change of the advance at the heaviest weight.</summary>
    private const int AdvanceDelta = 100;

    /// <summary>The weight of the default instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight of the heaviest instance.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The weight of the lightest value of the axis.</summary>
    private const int LightWeight = 100;

    /// <summary>The weight of the instance halfway to the heaviest weight.</summary>
    private const int SemiWeight = 650;

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The name identifier of the second instance.</summary>
    private const int HeavyName = 257;

    /// <summary>The name identifier of the third instance.</summary>
    private const int SemiName = 258;

    /// <summary>The name identifier of the first instance.</summary>
    private const int RegularName = 256;

    /// <summary>The index of the instance at the middle weight.</summary>
    private const int SemiInstance = 2;

    /// <summary>The move of the first coordinate at the middle weight.</summary>
    private const int SemiStartDelta = 10;

    /// <summary>The change of the advance at the middle weight.</summary>
    private const int SemiAdvanceDelta = 50;

    /// <summary>The name identifier of the axis.</summary>
    private const int AxisName = 300;

    /// <summary>The first coordinate of the square moves by the deltas of the blend operator weighted with the scalar of the instance.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <param name="expectedStart">The expected first coordinate of the square.</param>
    /// <param name="expectedAdvance">The expected advance of the glyph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, Start, Advance)]
    [Arguments(1, Start + StartDelta, Advance + AdvanceDelta)]
    [Arguments(SemiInstance, Start + SemiStartDelta, Advance + SemiAdvanceDelta)]
    public async Task BlendFollowsTheInstance(int instance, int expectedStart, int expectedAdvance)
    {
        var face = Open(instance);

        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(expectedStart).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo((double)expectedAdvance / UnitsPerEm).Within(Tolerance / UnitsPerEm);
    }

    /// <summary>The URI of the font without an instance opens the default instance, where every blend yields its default values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UriOpensTheDefaultInstance()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(CreateVariableFont()).Uri);

        await Assert.That(face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo((double)Advance / UnitsPerEm);
    }

    /// <summary>Invalid CFF2 instructions cannot expose a partially drawn contour or discard the advance.</summary>
    /// <param name="program">The malformed Type 2 byte sequence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B158C8C050F")] // Missing variation index after a line.
    [Arguments("8B0F10")] // No blend count.
    [Arguments("8B8B158C8C050C22")] // Horizontal flex with no arguments.
    [Arguments("8B8B158C8C051C")] // Truncated short after a move and a line.
    public async Task MalformedProgramKeepsAdvanceAndDiscardsOutline(string program)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont(Convert.FromHexString(program)));
        var face = new GlyphTypeface(fixture.Uri);
        const double advance = (double)Advance / UnitsPerEm;
        await Assert.That(face.AdvanceWidths[0]).IsEqualTo(advance);
        await Assert.That(face.LeftSideBearings[0]).IsEqualTo(0);
        await Assert.That(face.RightSideBearings[0]).IsEqualTo(advance);
        await Assert.That(face.GetGlyphOutline(0, UnitsPerEm, 0).IsEmpty()).IsTrue();
        var control = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(control.X).IsEqualTo(Start).Within(Tolerance);
        await Assert.That(control.Width).IsEqualTo(Side).Within(Tolerance);
    }

    /// <summary>Reserved CFF2 instructions clear pending arguments and preserve the current path.</summary>
    /// <param name="instruction">The reserved opcode, including the escape byte where applicable.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("00")]
    [Arguments("02")]
    [Arguments("09")]
    [Arguments("0B")]
    [Arguments("0D")]
    [Arguments("0E")]
    [Arguments("11")]
    [Arguments("0C00")]
    [Arguments("0C0A")]
    [Arguments("0CFF")]
    public async Task ReservedInstructionsClearOperandsAndContinue(string instruction)
    {
        const int width = 2;
        const string prefix = "8B8B158C8C058D8C"; // Move to zero, draw to (1,1), then leave (2,1) on the stack.
        const string suffix = "8C8B05"; // Draw one more unit horizontally.
        var bytes = Convert.FromHexString(prefix + instruction + suffix);
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont(bytes));
        var face = new GlyphTypeface(fixture.Uri);
        var bounds = face.GetGlyphOutline(0, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(width);
        await Assert.That(bounds.Height).IsEqualTo(1);
        await Assert.That(face.RightSideBearings[0]).IsEqualTo((double)(Advance - width) / UnitsPerEm);
    }

    /// <summary>Family selection applies the same CFF2 blend and HVAR advance as DirectWrite.</summary>
    /// <param name="weight">The requested design weight.</param>
    /// <param name="start">The blended left edge.</param>
    /// <param name="advance">The advance from HVAR.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RegularWeight, Start, Advance)]
    [Arguments(SemiWeight, Start + SemiStartDelta, Advance + SemiAdvanceDelta)]
    [Arguments(HeavyWeight, Start + StartDelta, Advance + AdvanceDelta)]
    public async Task FamilySelectsBlendedOutline(int weight, int start, int advance)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont());
        var selected = SyntheticVariations.SelectFace(fixture.Uri, weight);
        await Assert.That(selected.TryGetGlyphTypeface(out var face)).IsTrue();
        var bounds = face.GetGlyphOutline(1, UnitsPerEm, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(start).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(Side).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[1] * UnitsPerEm).IsEqualTo(advance).Within(Tolerance);
        await Assert.That(face.RightSideBearings[1] * UnitsPerEm).IsEqualTo(advance - start - Side).Within(Tolerance);
    }

    /// <summary>Opens a named instance of the font.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(int instance)
    {
        var uri = new GlyphTypefaceContractTests.FontFixture(CreateVariableFont()).Uri;
        return new(new Uri($"{uri.AbsoluteUri}#{VariableFontFixture.InstanceFaceIndex(instance)}"));
    }

    /// <summary>Creates a font whose square has a blended first coordinate, with a weight axis and three named instances.</summary>
    /// <param name="missingGlyph">An optional replacement program for glyph zero.</param>
    /// <returns>The font bytes.</returns>
    private static byte[] CreateVariableFont(byte[]? missingGlyph = null)
    {
        var program = CharString(Start, StartDelta, 1, Blend, Start, RelativeMove, Side, 0, 0, Side, -Side, 0, RelativeLine);
        var font = CreateFont(new Spec([missingGlyph ?? [], program], RegionCounts: [1], Regions: [(0.0, 1.0, 1.0)]), UnitsPerEm, Advance, Advance);
        var tables = SyntheticSfnt.ReadTables(font);
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)LightWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[]
        {
            (RegularName, [RegularWeight]),
            (HeavyName, [HeavyWeight]),
            (SemiName, [SemiWeight]),
        };
        const int normalWidth = 5;
        const int lowercaseHeight = 500;
        const int capHeight = 700;
        const int underlinePosition = -100;
        const int underlineThickness = 50;
        const int subfamily = 2;
        const int fullName = 4;
        const int postScriptName = 6;
        tables.Add((SyntheticVariations.NameTag, SyntheticVariations.Name(
            (1, "Rpf Cff Probe"),
            (subfamily, "Regular"),
            (fullName, "Rpf Cff Probe Regular"),
            (postScriptName, "RpfCffProbe"),
            (RegularName, "Regular"),
            (HeavyName, "Heavy"),
            (SemiName, "Semi"),
            (AxisName, "Weight"))));
        tables.Add((SyntheticVariations.Os2Tag, SyntheticVariations.Os2(RegularWeight, normalWidth, lowercaseHeight, capHeight)));
        tables.Add((SyntheticVariations.PostTag, SyntheticVariations.Post(underlinePosition, underlineThickness)));
        tables.Add((SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, 1, SyntheticSfnt.CmapFormat6('A', 1)))));
        tables.Add((SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)));
        tables.Add((SyntheticVariations.HvarTag, SyntheticVariations.Hvar([(0.0, 1.0, 1.0)], [[0], [AdvanceDelta]])));
        return SyntheticSfnt.Build(SyntheticSfnt.PostScriptVersion, tables);
    }
}
