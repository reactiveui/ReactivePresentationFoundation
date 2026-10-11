// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>
/// Builds a TrueType variable font whose only outline is a square with odd 'gvar' deltas on its points and on all four phantom points, so
/// that an instance halfway to the heaviest weight has results that are not whole numbers.
/// </summary>
internal static class FractionalVariableFont
{
    /// <summary>The design units per em.</summary>
    internal const int UnitsPerEm = 1000;

    /// <summary>The glyph of the square.</summary>
    internal const int SquareGlyph = 1;

    /// <summary>The tag of the control value table.</summary>
    internal const uint ControlValueTag = 0x63767420;

    /// <summary>The index of the named instance at the default weight.</summary>
    internal const int Regular = 0;

    /// <summary>The index of the named instance halfway between the default and the heaviest weight.</summary>
    internal const int Semi = 1;

    /// <summary>The advance of the square at the default instance.</summary>
    internal const int SquareAdvance = 600;

    /// <summary>The advance height of the square at the default instance.</summary>
    internal const int SquareAdvanceHeight = 1000;

    /// <summary>The top side bearing of the square at the default instance.</summary>
    internal const int SquareTopBearing = 100;

    /// <summary>The width of the square at the default instance.</summary>
    internal const int SquareWidth = 500;

    /// <summary>The height of the square at the default instance.</summary>
    internal const int SquareHeight = 700;

    /// <summary>The HVAR advance delta of the square at the heaviest weight.</summary>
    internal const int HvarAdvanceDelta = 10;

    /// <summary>The VVAR advance height delta of the square at the heaviest weight.</summary>
    internal const int VvarAdvanceHeightDelta = 11;

    /// <summary>The VVAR top side bearing delta of the square at the heaviest weight.</summary>
    internal const int VvarTopBearingDelta = 3;

    /// <summary>The delta of the item of the version 2 'avar' table, in 1/16384 units, at its region peak.</summary>
    internal const int AvarDelta = -2048;

    /// <summary>The weight of the lightest value of the axis.</summary>
    private const int MinimumWeight = 100;

    /// <summary>The weight of the default instance.</summary>
    private const int RegularWeight = 400;

    /// <summary>The weight of the middle instance.</summary>
    private const int SemiWeight = 650;

    /// <summary>The weight of the heaviest value of the axis.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The name identifier of the Regular instance.</summary>
    private const int RegularName = 256;

    /// <summary>The name identifier of the Semi instance.</summary>
    private const int SemiName = 257;

    /// <summary>The name identifier of the Heavy instance.</summary>
    private const int HeavyName = 258;

    /// <summary>The name identifier of the axis.</summary>
    private const int AxisName = 300;

    /// <summary>The number of glyphs.</summary>
    private const int GlyphCount = 2;

    /// <summary>The typographic ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The typographic descent.</summary>
    private const int Descent = -200;

    /// <summary>The advance of the first glyph.</summary>
    private const int FirstAdvance = 500;

    /// <summary>The character of the square.</summary>
    private const int Character = 0x41;

    /// <summary>The x-height.</summary>
    private const int XHeight = 500;

    /// <summary>The capital height.</summary>
    private const int CapHeight = 700;

    /// <summary>The width class of normal text.</summary>
    private const int NormalWidth = 5;

    /// <summary>The underline position.</summary>
    private const int UnderlinePosition = -100;

    /// <summary>The underline thickness.</summary>
    private const int UnderlineThickness = 50;

    /// <summary>The number of the last point of the square.</summary>
    private const int LastPoint = 3;

    /// <summary>The name identifier of the face name.</summary>
    private const int FaceNameId = 2;

    /// <summary>The name identifier of the full name.</summary>
    private const int FullNameId = 4;

    /// <summary>The name identifier of the PostScript name.</summary>
    private const int PostScriptNameId = 6;

    /// <summary>The number of bits the instance index is shifted by in a face index.</summary>
    private const int InstanceShift = 16;

    /// <summary>The number of bytes of a malformed 'cvar' table.</summary>
    private const int MalformedCvarLength = 5;

    /// <summary>The x delta of the first and last corner of the square at the heaviest weight.</summary>
    private const int LowDelta = 2;

    /// <summary>The x delta of the right corners of the square at the heaviest weight.</summary>
    private const int HighDelta = 3;

    /// <summary>The x delta of the phantom point that ends the advance at the heaviest weight.</summary>
    private const int AdvanceEndDelta = 4;

    /// <summary>The y delta of the phantom point of the vertical origin at the heaviest weight.</summary>
    private const int OriginDelta = 6;

    /// <summary>The y delta of the phantom point that ends the advance height at the heaviest weight.</summary>
    private const int BaselineDelta = -4;

    /// <summary>The VVAR item of the top side bearing delta of the first glyph.</summary>
    private const int GlyphZeroTopItem = 2;

    /// <summary>The VVAR item of the top side bearing delta of the square.</summary>
    private const int TopBearingItem = 3;

    /// <summary>The kinds of the cvar table of the font.</summary>
    internal enum CvarKind
    {
        /// <summary>The font has no cvar table.</summary>
        None,

        /// <summary>The font has a well-formed cvar table.</summary>
        Valid,

        /// <summary>The font has a cvar table that is cut off in its header.</summary>
        Malformed,
    }

    /// <summary>Creates the font.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="withHvar">Whether the font has an HVAR table that gives the square an advance delta.</param>
    /// <param name="withVvar">Whether the font has a VVAR table that gives the square an advance height delta.</param>
    /// <param name="withTopBearings">Whether the VVAR table has a top side bearing mapping; ignored without VVAR.</param>
    /// <param name="withAvar2">Whether the font has a version 2 'avar' table that moves the normalized coordinate by its item delta.</param>
    /// <param name="cvar">The kind of the 'cvar' table.</param>
    /// <returns>The font bytes; the named instances are Regular, Semi and Heavy.</returns>
    internal static byte[] Create(string family, bool withHvar = false, bool withVvar = false, bool withTopBearings = false, bool withAvar2 = false, CvarKind cvar = CvarKind.None) =>
        Build(family, withHvar, withVvar, withTopBearings, withAvar2, cvar, 1);

    /// <summary>Creates the font with another move of the top of the square.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="topDelta">The y delta of the top corners of the square at the heaviest weight.</param>
    /// <returns>The font bytes; the named instances are Regular, Semi and Heavy.</returns>
    internal static byte[] CreateWithTopDelta(string family, int topDelta) =>
        Build(family, withHvar: false, withVvar: false, withTopBearings: false, withAvar2: false, CvarKind.None, topDelta);

    /// <summary>Gets the face index that selects a named instance.</summary>
    /// <param name="instance">The index of the named instance.</param>
    /// <returns>The index that a font location fragment carries.</returns>
    internal static int InstanceFaceIndex(int instance) => (instance + 1) << InstanceShift;

    /// <summary>Creates a 'cvt ' table.</summary>
    /// <param name="values">The control values.</param>
    /// <returns>The table.</returns>
    internal static byte[] ControlValues(params short[] values)
    {
        var table = new byte[values.Length * sizeof(short)];
        for (var index = 0; index < values.Length; index++)
        {
            BinaryPrimitives.WriteInt16BigEndian(table.AsSpan(index * sizeof(short)), values[index]);
        }

        return table;
    }

    /// <summary>Builds the font.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="withHvar">Whether the font has an HVAR table.</param>
    /// <param name="withVvar">Whether the font has a VVAR table.</param>
    /// <param name="withTopBearings">Whether the VVAR table has a top side bearing mapping.</param>
    /// <param name="withAvar2">Whether the font has a version 2 'avar' table.</param>
    /// <param name="cvar">The kind of the 'cvar' table.</param>
    /// <param name="topDelta">The y delta of the top corners of the square at the heaviest weight.</param>
    /// <returns>The font bytes.</returns>
    private static byte[] Build(string family, bool withHvar, bool withVvar, bool withTopBearings, bool withAvar2, CvarKind cvar, int topDelta)
    {
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)MinimumWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[] { (RegularName, [RegularWeight]), (SemiName, [SemiWeight]), (HeavyName, [HeavyWeight]) };
        byte[][] glyphs = [[], SyntheticVariations.SimpleGlyph([(0, 0), (SquareWidth, 0), (SquareWidth, SquareHeight), (0, SquareHeight)], LastPoint)];
        var (glyf, loca) = SyntheticVariations.GlyfAndLoca(glyphs);
        var region = new[] { (0.0, 1.0, 1.0) };

        // Points 0 to 3 are the corners; the phantom points 4 to 7 are the left and right ends of the advance and the top and bottom ends of the advance height.
        int[] dx = [LowDelta, HighDelta, HighDelta, LowDelta, 1, AdvanceEndDelta, 0, 0];
        var square = new SyntheticVariations.TupleVariation([1.0], null, dx, [0, 0, topDelta, topDelta, 0, 0, OriginDelta, BaselineDelta]);
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticVariations.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(Ascent, Descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticVariations.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(FirstAdvance, SquareAdvance)),
            (SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, 1, SyntheticSfnt.CmapFormat6(Character, SquareGlyph)))),
            (SyntheticVariations.GlyfTag, glyf),
            (SyntheticVariations.LocaTag, loca),
            (SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)),
            (SyntheticVariations.GvarTag, SyntheticVariations.Gvar(1, [[], [square]])),
            (SyntheticVariations.Os2Tag, SyntheticVariations.Os2(RegularWeight, NormalWidth, XHeight, CapHeight)),
            (SyntheticVariations.PostTag, SyntheticVariations.Post(UnderlinePosition, UnderlineThickness)),
            (SyntheticVariations.NameTag, CreateNames(family)),
            (SyntheticVerticalTables.VheaTag, SyntheticVerticalTables.Vhea(Ascent, Descent, GlyphCount)),
            (SyntheticVerticalTables.VmtxTag, SyntheticVerticalTables.Vmtx((SquareAdvanceHeight, 0), (SquareAdvanceHeight, SquareTopBearing))),
        };
        if (withHvar)
        {
            tables.Add((SyntheticVariations.HvarTag, SyntheticVariations.Hvar(region, [[0], [HvarAdvanceDelta]])));
        }

        if (withVvar)
        {
            int[]? top = withTopBearings ? [GlyphZeroTopItem, TopBearingItem] : null;
            tables.Add((SyntheticVerticalTables.VvarTag, SyntheticVerticalTables.Vvar(region, [[0], [VvarAdvanceHeightDelta], [0], [VvarTopBearingDelta]], top, null)));
        }

        if (withAvar2)
        {
            tables.Add((SyntheticVariations.AvarTag, SyntheticVerticalTables.Avar2([[(-1.0, -1.0), (0.0, 0.0), (1.0, 1.0)]], region, AvarDelta)));
        }

        if (cvar != CvarKind.None)
        {
            tables.Add((SyntheticVerticalTables.CvarTag, cvar == CvarKind.Valid ? SyntheticVerticalTables.Cvar() : new byte[MalformedCvarLength]));
        }

        return SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
    }

    /// <summary>Creates the name table.</summary>
    /// <param name="family">The family name.</param>
    /// <returns>The table.</returns>
    private static byte[] CreateNames(string family) => SyntheticVariations.Name(
        (1, family),
        (FaceNameId, "Regular"),
        (FullNameId, $"{family} Regular"),
        (PostScriptNameId, family.Replace(" ", string.Empty, StringComparison.Ordinal)),
        (RegularName, "Regular"),
        (SemiName, "Semi"),
        (HeavyName, "Heavy"),
        (AxisName, "Weight"));
}
