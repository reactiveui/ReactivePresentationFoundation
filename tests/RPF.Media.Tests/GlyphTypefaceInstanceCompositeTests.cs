// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>
/// Checks that the bounds of a composite glyph of an instance of a variable font are those of its placed points: a component with a shearing
/// transform and a component attached by point numbers. The component is a triangle whose second point moves by 3 at the heaviest weight, so by
/// 1.5 at the Semi instance.
/// </summary>
public sealed class GlyphTypefaceInstanceCompositeTests
{
    /// <summary>The design units per em.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The tolerance of a result; the expected values are exact in binary floating point.</summary>
    private const double Precision = 1e-9;

    /// <summary>The glyph of the triangle.</summary>
    private const ushort Triangle = 1;

    /// <summary>The composite glyph that shears the triangle.</summary>
    private const ushort Sheared = 2;

    /// <summary>The composite glyph that attaches a second triangle to the second point of the first.</summary>
    private const ushort Attached = 3;

    /// <summary>The side of the triangle.</summary>
    private const int Side = 100;

    /// <summary>The index of the last point of the triangle.</summary>
    private const int LastTrianglePoint = 2;

    /// <summary>The width of the box of the attached composite glyph at the default instance: two triangles side by side.</summary>
    private const int AttachedSide = Side * 2;

    /// <summary>The x delta of the second point of the triangle at the heaviest weight.</summary>
    private const int PointDelta = 3;

    /// <summary>The advance of the composite glyphs.</summary>
    private const int CompositeAdvance = 300;

    /// <summary>The advance of the triangle.</summary>
    private const int TriangleAdvance = 200;

    /// <summary>The width of the sheared triangle at the Semi instance: its points are (0, 0), (101.5, 0) and (50, 100).</summary>
    private const double ShearedWidth = 101.5;

    /// <summary>
    /// The right side bearing of the sheared triangle: 300 - 0 - 102, from the width 101.5 rounded as DirectWrite reports integer design units. The union
    /// of the transformed box of the triangle would give 300 - 152.
    /// </summary>
    private const double ShearedRightBearing = 198;

    /// <summary>The width of the two attached triangles at the Semi instance: the second one starts at the second point of the first, 101.5, and ends at 203.</summary>
    private const double AttachedWidth = 203;

    /// <summary>The right side bearing of the attached triangles: 300 - 0 - 203. An attachment taken as a zero offset would give 300 - 101.5.</summary>
    private const double AttachedRightBearing = 97;

    /// <summary>The component flags of word arguments that are offsets.</summary>
    private const int WordOffsets = 0x0003;

    /// <summary>The component flag of word arguments that are point numbers.</summary>
    private const int WordPoints = 0x0001;

    /// <summary>The component flag of another component.</summary>
    private const int MoreComponents = 0x0020;

    /// <summary>The component flag of a two by two transform.</summary>
    private const int TwoByTwo = 0x0080;

    /// <summary>The 2.14 value of one.</summary>
    private const int FixedOne = 0x4000;

    /// <summary>The 2.14 value of one half.</summary>
    private const int FixedHalf = 0x2000;

    /// <summary>The weight of the lightest value of the axis.</summary>
    private const int MinimumWeight = 100;

    /// <summary>The weight of the default instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight of the middle instance.</summary>
    private const int SemiWeight = 650;

    /// <summary>The weight of the heaviest value of the axis.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The name identifier of the first instance.</summary>
    private const int RegularName = 256;

    /// <summary>The name identifier of the second instance.</summary>
    private const int SemiName = 257;

    /// <summary>The name identifier of the axis.</summary>
    private const int AxisName = 300;

    /// <summary>The index of the Semi instance.</summary>
    private const int Semi = 1;

    /// <summary>The number of glyphs.</summary>
    private const int GlyphCount = 4;

    /// <summary>The typographic ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The typographic descent.</summary>
    private const int Descent = -200;

    /// <summary>The width class of normal text.</summary>
    private const int NormalWidth = 5;

    /// <summary>The underline position.</summary>
    private const int UnderlinePosition = -100;

    /// <summary>The underline thickness.</summary>
    private const int UnderlineThickness = 50;

    /// <summary>The number of points of the triangle plus its four phantom points.</summary>
    private const int PointsWithPhantoms = 7;

    /// <summary>The mask of the bits that make a count a multiple of four.</summary>
    private const int FourByteMask = 3;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>A component with a shearing transform: the bounds follow its points, not its transformed bounding box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShearedComponentBoundsFollowThePoints()
    {
        var face = Open();

        await Assert.That(face.LeftSideBearings[Sheared] * UnitsPerEm).IsEqualTo(0).Within(Precision);
        await Assert.That(face.RightSideBearings[Sheared] * UnitsPerEm).IsEqualTo(ShearedRightBearing).Within(Precision);
        await Assert.That(face.GetGlyphOutline(Sheared, UnitsPerEm, 0).Bounds.Width).IsEqualTo(ShearedWidth).Within(Precision);
    }

    /// <summary>A component attached by point numbers is placed by its points at the instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedComponentBoundsFollowThePoints()
    {
        var face = Open();

        await Assert.That(face.LeftSideBearings[Attached] * UnitsPerEm).IsEqualTo(0).Within(Precision);
        await Assert.That(face.RightSideBearings[Attached] * UnitsPerEm).IsEqualTo(AttachedRightBearing).Within(Precision);
        await Assert.That(face.GetGlyphOutline(Attached, UnitsPerEm, 0).Bounds.Width).IsEqualTo(AttachedWidth).Within(Precision);
    }

    /// <summary>Native family selection rounds the triangle before shearing or attaching it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyRoundsComponentBeforeAttachment()
    {
        const double width = 102;
        const double attachedWidth = 204;
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateFont());
        var selected = SyntheticVariations.SelectFace(fixture.Uri, SemiWeight);
        await Assert.That(selected.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.GetGlyphOutline(Triangle, UnitsPerEm, 0).Bounds.Width).IsEqualTo(width);
        await Assert.That(face.GetGlyphOutline(Sheared, UnitsPerEm, 0).Bounds.Width).IsEqualTo(width);
        await Assert.That(face.GetGlyphOutline(Attached, UnitsPerEm, 0).Bounds.Width).IsEqualTo(attachedWidth);
        await Assert.That(face.RightSideBearings[Attached] * UnitsPerEm).IsEqualTo(CompositeAdvance - attachedWidth).Within(Precision);
    }

    /// <summary>Opens the Semi instance of the font.</summary>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open()
    {
        var uri = new GlyphTypefaceContractTests.FontFixture(CreateFont()).Uri;
        return new(new Uri($"{uri.AbsoluteUri}#{FractionalVariableFont.InstanceFaceIndex(Semi)}"));
    }

    /// <summary>Creates the font: an empty glyph, the triangle and the two composite glyphs.</summary>
    /// <returns>The font bytes.</returns>
    private static byte[] CreateFont()
    {
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)MinimumWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[] { (RegularName, [RegularWeight]), (SemiName, [SemiWeight]) };
        var sheared = Composite([0, 0, Side, Side], [WordOffsets | TwoByTwo, Triangle, 0, 0, FixedOne, 0, FixedHalf, FixedOne]);
        var attached = Composite([0, 0, AttachedSide, Side], [WordOffsets | MoreComponents, Triangle, 0, 0], [WordPoints, Triangle, 1, 0]);
        byte[][] glyphs = [[], SyntheticVariations.SimpleGlyph([(0, 0), (Side, 0), (0, Side)], LastTrianglePoint), sheared, attached];
        var (glyf, loca) = SyntheticVariations.GlyfAndLoca(glyphs);
        var dx = new int[PointsWithPhantoms];
        dx[1] = PointDelta;
        var triangle = new SyntheticVariations.TupleVariation([1.0], null, dx, new int[PointsWithPhantoms]);
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticVariations.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(Ascent, Descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticVariations.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(TriangleAdvance, TriangleAdvance, CompositeAdvance, CompositeAdvance)),
            (SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, 1, SyntheticSfnt.CmapFormat6('A', Triangle)))),
            (SyntheticVariations.GlyfTag, glyf),
            (SyntheticVariations.LocaTag, loca),
            (SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)),
            (SyntheticVariations.GvarTag, SyntheticVariations.Gvar(1, [[], [triangle], [], []])),
            (SyntheticVariations.Os2Tag, SyntheticVariations.Os2(RegularWeight, NormalWidth, Side, Side)),
            (SyntheticVariations.PostTag, SyntheticVariations.Post(UnderlinePosition, UnderlineThickness)),
            (SyntheticVariations.NameTag, SyntheticVariations.Name((1, "Rpf Composite Instance"), (RegularName, "Regular"), (SemiName, "Semi"), (AxisName, "Weight"))),
        };
        return SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
    }

    /// <summary>Creates a composite glyph record from components given as 16-bit words: flags, glyph, two arguments and the transform.</summary>
    /// <param name="bounds">The bounding box of the header.</param>
    /// <param name="components">The words of each component.</param>
    /// <returns>The glyph record.</returns>
    private static byte[] Composite(int[] bounds, params int[][] components)
    {
        var bytes = new List<byte>();
        AddWord(bytes, -1);
        foreach (var value in bounds)
        {
            AddWord(bytes, value);
        }

        foreach (var component in components)
        {
            foreach (var word in component)
            {
                AddWord(bytes, word);
            }
        }

        while ((bytes.Count & FourByteMask) != 0)
        {
            bytes.Add(0);
        }

        return [.. bytes];
    }

    /// <summary>Adds a big-endian 16-bit value.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The value.</param>
    private static void AddWord(List<byte> bytes, int value)
    {
        bytes.Add((byte)(value >> ByteBits));
        bytes.Add((byte)value);
    }
}
