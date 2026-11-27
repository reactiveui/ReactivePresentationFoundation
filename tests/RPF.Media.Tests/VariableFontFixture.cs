// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Tests;

/// <summary>Builds a small TrueType variable font with a weight axis: a square, a hexagon-like shape, a composite and named instances.</summary>
internal static class VariableFontFixture
{
    /// <summary>The design units per em.</summary>
    internal const int UnitsPerEm = 1000;

    /// <summary>The glyph of the square.</summary>
    internal const int SquareGlyph = 1;

    /// <summary>The glyph of the shape whose untouched points are interpolated.</summary>
    internal const int ShapeGlyph = 2;

    /// <summary>The glyph of the composite.</summary>
    internal const int CompositeGlyph = 3;

    /// <summary>The character of the square.</summary>
    internal const int FirstCharacter = 0x41;

    /// <summary>The width of the square at the default instance.</summary>
    internal const int SquareWidth = 500;

    /// <summary>The height of the square at the default instance.</summary>
    internal const int SquareHeight = 700;

    /// <summary>The advance of the square at the default instance.</summary>
    internal const int SquareAdvance = 600;

    /// <summary>The widening of the square at the heaviest weight.</summary>
    internal const int SquareWidening = 200;

    /// <summary>The thickening of the advance that the HVAR table gives the square at the heaviest weight.</summary>
    internal const int SquareAdvanceChange = 150;

    /// <summary>The offset of the component of the composite.</summary>
    internal const int ComponentOffsetX = 50;

    /// <summary>The vertical offset of the component of the composite.</summary>
    internal const int ComponentOffsetY = 10;

    /// <summary>The move of the component at the heaviest weight.</summary>
    internal const int ComponentMove = 20;

    /// <summary>The x-height of the default instance.</summary>
    internal const int XHeight = 500;

    /// <summary>The change of the x-height at the heaviest weight.</summary>
    internal const int XHeightChange = 50;

    /// <summary>The capital height of the default instance.</summary>
    internal const int CapHeight = 700;

    /// <summary>The underline position of the default instance.</summary>
    internal const int UnderlinePosition = -100;

    /// <summary>The change of the underline position at the heaviest weight.</summary>
    internal const int UnderlineChange = -10;

    /// <summary>The face name of the Light instance.</summary>
    internal const string LightFaceName = "Light";

    /// <summary>The face name of the Regular instance.</summary>
    internal const string RegularFaceName = "Regular";

    /// <summary>The face name of the Semi instance.</summary>
    internal const string SemiFaceName = "Semi";

    /// <summary>The face name of the Heavy instance.</summary>
    internal const string HeavyFaceName = "Heavy";

    /// <summary>The weight of the lightest named instance.</summary>
    internal const int LightWeight = 300;

    /// <summary>The weight of the default instance.</summary>
    internal const int RegularWeight = 400;

    /// <summary>The weight of the instance between regular and heavy.</summary>
    internal const int SemiWeight = 650;

    /// <summary>The weight of the heaviest instance.</summary>
    internal const int HeavyWeight = 900;

    /// <summary>The y coordinate of the top of the shape at the default instance.</summary>
    internal const int ShapeTopY = 300;

    /// <summary>The move of the top of the shape at the heaviest weight.</summary>
    internal const int ShapeTopMove = 200;

    /// <summary>The weight of the lightest instance in the axis range.</summary>
    private const int MinimumWeight = 100;

    /// <summary>The number of glyphs.</summary>
    private const int GlyphCount = 4;

    /// <summary>The name identifier of the Light instance.</summary>
    private const int LightName = 256;

    /// <summary>The name identifier of the Regular instance.</summary>
    private const int RegularName = 257;

    /// <summary>The name identifier of the Semi instance.</summary>
    private const int SemiName = 258;

    /// <summary>The name identifier of the Heavy instance.</summary>
    private const int HeavyName = 259;

    /// <summary>The middle of the upper half of the axis.</summary>
    private const double HalfWay = 0.5;

    /// <summary>The value the segment map gives the middle of the upper half of the axis.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>The number of bits the instance index is shifted by in a face index.</summary>
    private const int InstanceShift = 16;

    /// <summary>The name identifier of the face name.</summary>
    private const int FaceNameId = 2;

    /// <summary>The name identifier of the full name.</summary>
    private const int FullNameId = 4;

    /// <summary>The name identifier of the PostScript name.</summary>
    private const int PostScriptNameId = 6;

    /// <summary>The x coordinate of the second point of the shape.</summary>
    private const int ShapeX1 = 100;

    /// <summary>The y coordinate of the second and fourth points of the shape.</summary>
    private const int ShapeY1 = 200;

    /// <summary>The x coordinate of the top and the bottom point of the shape.</summary>
    private const int ShapeX2 = 200;

    /// <summary>The x coordinate of the fourth point of the shape.</summary>
    private const int ShapeX3 = 300;

    /// <summary>The x coordinate of the fifth point of the shape.</summary>
    private const int ShapeX4 = 400;

    /// <summary>The y coordinate of the bottom point of the shape.</summary>
    private const int ShapeBelow = -100;

    /// <summary>The name identifier of the weight axis name.</summary>
    private const int AxisName = 300;

    /// <summary>The upper bound of the thickening of the square at the lightest weight.</summary>
    private const int SquareShrink = 100;

    /// <summary>The advance of the second glyph.</summary>
    private const int SecondAdvance = 600;

    /// <summary>The advance of the third glyph.</summary>
    private const int ThirdAdvance = 700;

    /// <summary>The advance of the first glyph.</summary>
    private const int FirstAdvance = 500;

    /// <summary>The typographic ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The typographic descent.</summary>
    private const int Descent = -200;

    /// <summary>The thickness of the underline.</summary>
    private const int UnderlineThickness = 50;

    /// <summary>The change of the capital height at the heaviest weight.</summary>
    private const int CapHeightChange = 30;

    /// <summary>The width class of normal text.</summary>
    private const int NormalWidth = 5;

    /// <summary>The number of the last point of the square.</summary>
    private const int SquareLastPoint = 3;

    /// <summary>The number of the last point of the shape.</summary>
    private const int ShapeLastPoint = 5;

    /// <summary>The tag of the capital height value of the MVAR table.</summary>
    private const uint CapHeightTag = 0x63706874;

    /// <summary>The tag of the x-height value of the MVAR table.</summary>
    private const uint XHeightTag = 0x78686774;

    /// <summary>The tag of the underline position value of the MVAR table.</summary>
    private const uint UnderlinePositionTag = 0x756E646F;

    /// <summary>The number of the top right point of the square.</summary>
    private const int SquareTopRight = 2;

    /// <summary>The number of the point at the top of the shape.</summary>
    private const int ShapeTopPoint = 2;

    /// <summary>The number of the phantom point that ends the advance of a square.</summary>
    private const int SquareAdvancePhantom = 5;

    /// <summary>Creates the font.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="withHvar">Whether the font has an HVAR table; otherwise the advances come from the phantom points.</param>
    /// <param name="withAvar">Whether the weight axis has a segment map that moves the middle of the upper half to three quarters.</param>
    /// <returns>The font bytes; the named instances are Light, Regular, Semi and Heavy.</returns>
    internal static byte[] Create(string family, bool withHvar = true, bool withAvar = false)
    {
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)MinimumWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[]
        {
            (LightName, [LightWeight]),
            (RegularName, [RegularWeight]),
            (SemiName, [SemiWeight]),
            (HeavyName, [HeavyWeight]),
        };
        var (glyf, loca) = SyntheticVariations.GlyfAndLoca(CreateGlyphs());
        var region = new[] { (0.0, 1.0, 1.0) };
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticVariations.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(Ascent, Descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticVariations.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(FirstAdvance, SquareAdvance, SecondAdvance, ThirdAdvance)),
            (SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, 1, SyntheticSfnt.CmapFormat6(FirstCharacter, SquareGlyph, ShapeGlyph, CompositeGlyph)))),
            (SyntheticVariations.GlyfTag, glyf),
            (SyntheticVariations.LocaTag, loca),
            (SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)),
            (SyntheticVariations.GvarTag, SyntheticVariations.Gvar(1, CreateTuples())),
            (SyntheticVariations.Os2Tag, SyntheticVariations.Os2(RegularWeight, NormalWidth, XHeight, CapHeight)),
            (SyntheticVariations.PostTag, SyntheticVariations.Post(UnderlinePosition, UnderlineThickness)),
            (SyntheticVariations.NameTag, CreateNames(family)),
            (SyntheticVariations.MvarTag, SyntheticVariations.Mvar(region, [(XHeightTag, [XHeightChange]), (CapHeightTag, [CapHeightChange]), (UnderlinePositionTag, [UnderlineChange])])),
        };
        if (withHvar)
        {
            tables.Add((SyntheticVariations.HvarTag, SyntheticVariations.Hvar(region, [[0], [SquareAdvanceChange], [0], [0]])));
        }

        if (withAvar)
        {
            tables.Add((SyntheticVariations.AvarTag, SyntheticVariations.Avar([[(-1.0, -1.0), (0.0, 0.0), (HalfWay, ThreeQuarters), (1.0, 1.0)]])));
        }

        return SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
    }

    /// <summary>Gets the face index that selects a named instance.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <returns>The index that a font location fragment carries.</returns>
    internal static int InstanceFaceIndex(int instance) => (instance + 1) << InstanceShift;

    /// <summary>Creates the name table.</summary>
    /// <param name="family">The family name.</param>
    /// <returns>The table.</returns>
    private static byte[] CreateNames(string family) => SyntheticVariations.Name(
        (1, family),
        (FaceNameId, RegularFaceName),
        (FullNameId, $"{family} Regular"),
        (PostScriptNameId, family.Replace(" ", string.Empty, StringComparison.Ordinal)),
        (LightName, LightFaceName),
        (RegularName, RegularFaceName),
        (SemiName, SemiFaceName),
        (HeavyName, HeavyFaceName),
        (AxisName, "Weight"));

    /// <summary>Creates the glyph records.</summary>
    /// <returns>The records.</returns>
    private static byte[][] CreateGlyphs() =>
    [
        [],
        SyntheticVariations.SimpleGlyph([(0, 0), (SquareWidth, 0), (SquareWidth, SquareHeight), (0, SquareHeight)], SquareLastPoint),
        SyntheticVariations.SimpleGlyph([(0, 0), (ShapeX1, ShapeY1), (ShapeX2, ShapeTopY), (ShapeX3, ShapeY1), (ShapeX4, 0), (ShapeX2, ShapeBelow)], ShapeLastPoint),
        SyntheticVariations.CompositeGlyph([0, 0, 0, 0], (SquareGlyph, ComponentOffsetX, ComponentOffsetY)),
    ];

    /// <summary>Creates the tuple variations of each glyph.</summary>
    /// <returns>The tuples.</returns>
    private static SyntheticVariations.TupleVariation[][] CreateTuples() =>
    [
        [],
        [
            new([1.0], [0, 1, SquareTopRight, SquareLastPoint, SquareAdvancePhantom], [0, SquareWidening, SquareWidening, 0, SquareWidening], [0, 0, 0, 0, 0]),
            new([-1.0], [0, 1, SquareTopRight, SquareLastPoint], [0, 0, 0, 0], [0, 0, -SquareShrink, -SquareShrink]),
        ],
        [new([1.0], [0, ShapeTopPoint], [0, 0], [0, ShapeTopMove])],
        [new([1.0], [0], [ComponentMove], [-ComponentOffsetY])],
    ];
}
