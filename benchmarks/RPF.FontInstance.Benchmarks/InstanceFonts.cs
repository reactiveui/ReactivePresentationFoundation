// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using RPF.Media.Tests;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Builds variable fonts with a weight axis whose named instance one is halfway to the heaviest weight.</summary>
internal static class InstanceFonts
{
    /// <summary>The design units per em.</summary>
    internal const int UnitsPerEm = 1000;

    /// <summary>The advance of every glyph.</summary>
    internal const int Advance = 600;

    /// <summary>The face index of the instance halfway to the heaviest weight: the instance index plus one in the high 16 bits.</summary>
    internal const int SemiFaceIndex = (SemiInstance + 1) << InstanceShift;

    /// <summary>The index of the named instance halfway to the heaviest weight.</summary>
    private const int SemiInstance = 1;

    /// <summary>The shift of the named instance in a face index.</summary>
    private const int InstanceShift = 16;

    /// <summary>The typographic ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The typographic descent.</summary>
    private const int Descent = -200;

    /// <summary>The OS/2 width class of a normal width.</summary>
    private const int NormalWidth = 5;

    /// <summary>The underline position.</summary>
    private const int UnderlinePosition = -100;

    /// <summary>The underline thickness.</summary>
    private const int UnderlineThickness = 50;

    /// <summary>The half side of the outline of a simple glyph.</summary>
    private const int HalfSide = Side / 2;

    /// <summary>The width of the box of a composite glyph at the default instance.</summary>
    private const int CompositeWidth = Side * 2;

    /// <summary>The y delta of a point at the heaviest weight.</summary>
    private const int PointYDelta = 3;

    /// <summary>The point of the first component that the second component of an attached composite glyph is attached to.</summary>
    private const int AttachmentPoint = 2;

    /// <summary>The step of the control values.</summary>
    private const int ControlValueStep = 7;

    /// <summary>The first control value.</summary>
    private const int FirstControlValue = -100;

    /// <summary>The number of distinct control value deltas.</summary>
    private const int DeltaPeriod = 9;

    /// <summary>The offset that centres the control value deltas on zero.</summary>
    private const int DeltaOffset = 4;

    /// <summary>The start of the CFF2 square at the default instance.</summary>
    private const int Cff2Start = 100;

    /// <summary>The move of the start of the CFF2 square at the heaviest weight.</summary>
    private const int Cff2StartDelta = 21;

    /// <summary>The side of the CFF2 square.</summary>
    private const int Cff2Side = 200;

    /// <summary>The change of the advance of a CFF2 glyph at the heaviest weight.</summary>
    private const int Cff2AdvanceDelta = 101;

    /// <summary>The CFF2 blend operator.</summary>
    private const byte Blend = 16;

    /// <summary>The CFF2 rmoveto operator.</summary>
    private const byte RelativeMove = 21;

    /// <summary>The CFF2 rlineto operator.</summary>
    private const byte RelativeLine = 5;

    /// <summary>The size of the 'cvar' header.</summary>
    private const int CvarHeaderSize = 8;

    /// <summary>The size of a 'cvar' tuple header with one axis.</summary>
    private const int CvarTupleHeaderSize = 6;

    /// <summary>The size of the packed point numbers and the run header of the deltas.</summary>
    private const int CvarDataPrefix = 2;

    /// <summary>The offset of the tuple count in the 'cvar' header.</summary>
    private const int CvarCountField = 4;

    /// <summary>The offset of the data offset in the 'cvar' header.</summary>
    private const int CvarDataField = 6;

    /// <summary>The flags of a tuple with an embedded peak and its own point numbers.</summary>
    private const int EmbeddedPeak = 0xA000;

    /// <summary>The mask of the padding of a glyph record to four bytes.</summary>
    private const int FourByteMask = 3;

    /// <summary>The 'cvt ' table tag.</summary>
    private const uint ControlValueTag = 0x63767420;

    /// <summary>The 'cvar' table tag.</summary>
    private const uint ControlValueVariationTag = 0x63766172;

    /// <summary>The side of the outline of a simple glyph.</summary>
    private const int Side = 400;

    /// <summary>The number of points of a simple glyph.</summary>
    private const int Points = 8;

    /// <summary>The number of phantom points that follow the points of a glyph in the 'gvar' table.</summary>
    private const int PhantomPoints = 4;

    /// <summary>The number of control values.</summary>
    private const int ControlValues = 64;

    /// <summary>The lightest weight.</summary>
    private const int LightWeight = 100;

    /// <summary>The default weight.</summary>
    private const int RegularWeight = 400;

    /// <summary>The heaviest weight.</summary>
    private const int HeavyWeight = 900;

    /// <summary>The weight of the instance halfway to the heaviest weight.</summary>
    private const int SemiWeight = 650;

    /// <summary>The name identifier of the axis.</summary>
    private const int AxisName = 300;

    /// <summary>The name identifier of the regular instance.</summary>
    private const int RegularName = 256;

    /// <summary>The name identifier of the semi instance.</summary>
    private const int SemiName = 257;

    /// <summary>The component flags of a component with word offsets and a two by two transform.</summary>
    private const int ShearedComponent = 0x0083;

    /// <summary>The component flags of a first component with word offsets that another component follows.</summary>
    private const int OffsetComponent = 0x0023;

    /// <summary>The component flags of a component attached by word point numbers.</summary>
    private const int AttachedComponent = 0x0001;

    /// <summary>The value one in 2.14 fixed point.</summary>
    private const int FixedOne = 0x4000;

    /// <summary>The value one half in 2.14 fixed point.</summary>
    private const int FixedHalf = 0x2000;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Creates a TrueType variable font with simple glyphs whose points vary, composite glyphs that shear or attach them, and varied control values.</summary>
    /// <param name="pairs">The number of simple glyphs, which is also the number of composite glyphs.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] CreateTrueType(int pairs)
    {
        var count = 1 + pairs + pairs;
        var glyphs = new byte[count][];
        var tuples = new SyntheticVariations.TupleVariation[count][];
        glyphs[0] = [];
        tuples[0] = [];
        (int X, int Y)[] outline = [(0, 0), (HalfSide, 0), (Side, 0), (Side, HalfSide), (Side, Side), (HalfSide, Side), (0, Side), (0, HalfSide)];
        var dx = new int[Points + PhantomPoints];
        var dy = new int[Points + PhantomPoints];
        for (var point = 0; point < Points; point++)
        {
            dx[point] = point + 1;
            dy[point] = (point & 1) == 0 ? PointYDelta : -PointYDelta;
        }

        var tuple = new SyntheticVariations.TupleVariation([1.0], null, dx, dy);
        for (var simple = 1; simple <= pairs; simple++)
        {
            glyphs[simple] = SyntheticVariations.SimpleGlyph(outline, Points - 1);
            tuples[simple] = [tuple];
            var composite = pairs + simple;
            glyphs[composite] = (simple & 1) == 0
                ? Composite([0, 0, CompositeWidth, Side], [ShearedComponent, simple, 0, 0, FixedOne, 0, FixedHalf, FixedOne])
                : Composite([0, 0, CompositeWidth, Side], [OffsetComponent, simple, 0, 0], [AttachedComponent, simple, AttachmentPoint, 0]);
            tuples[composite] = [];
        }

        var (glyf, loca) = SyntheticVariations.GlyfAndLoca(glyphs);
        var advances = new int[count];
        Array.Fill(advances, Advance);
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)LightWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[] { (RegularName, [RegularWeight]), (SemiName, [SemiWeight]) };
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticVariations.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(Ascent, Descent, count)),
            (SyntheticSfnt.MaxpTag, SyntheticVariations.Maxp(count)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(advances)),
            (SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, 1, SyntheticSfnt.CmapFormat6('A', 1)))),
            (SyntheticVariations.GlyfTag, glyf),
            (SyntheticVariations.LocaTag, loca),
            (SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)),
            (SyntheticVariations.GvarTag, SyntheticVariations.Gvar(1, tuples)),
            (SyntheticVariations.Os2Tag, SyntheticVariations.Os2(RegularWeight, NormalWidth, Side, Side)),
            (SyntheticVariations.PostTag, SyntheticVariations.Post(UnderlinePosition, UnderlineThickness)),
            (SyntheticVariations.NameTag, SyntheticVariations.Name((1, "Rpf Instance Benchmark"), (RegularName, "Regular"), (SemiName, "Semi"), (AxisName, "Weight"))),
            (ControlValueTag, CreateControlValues()),
            (ControlValueVariationTag, CreateControlValueVariations()),
        };
        return SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
    }

    /// <summary>Creates the static font of <see cref="CreateTrueType"/>: the same glyphs without the 'fvar', 'gvar' and 'cvar' tables.</summary>
    /// <param name="pairs">The number of simple glyphs, which is also the number of composite glyphs.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] CreateStaticTrueType(int pairs)
    {
        var tables = SyntheticSfnt.ReadTables(CreateTrueType(pairs));
        _ = tables.RemoveAll(static table => table.Tag is SyntheticVariations.FvarTag or SyntheticVariations.GvarTag or ControlValueVariationTag);
        return SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
    }

    /// <summary>Creates a CFF2 variable font whose squares have a blended left edge and whose 'HVAR' table changes the advances.</summary>
    /// <param name="glyphCount">The number of glyphs after the empty glyph zero.</param>
    /// <param name="control">An optional program for glyph zero.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] CreateCff2(int glyphCount, byte[]? control = null)
    {
        var program = SyntheticCff2.CharString(Cff2Start, Cff2StartDelta, 1, Blend, Cff2Start, RelativeMove, Cff2Side, 0, 0, Cff2Side, -Cff2Side, 0, RelativeLine);
        var charStrings = new byte[glyphCount + 1][];
        var advances = new int[glyphCount + 1];
        var rows = new int[glyphCount + 1][];
        charStrings[0] = control ?? [];
        rows[0] = [0];
        advances[0] = Advance;
        for (var glyph = 1; glyph <= glyphCount; glyph++)
        {
            charStrings[glyph] = program;
            advances[glyph] = Advance;
            rows[glyph] = [Cff2AdvanceDelta];
        }

        var font = SyntheticCff2.CreateFont(new SyntheticCff2.Spec(charStrings, RegionCounts: [1], Regions: [(0.0, 1.0, 1.0)]), UnitsPerEm, advances);
        var tables = SyntheticSfnt.ReadTables(font);
        var axes = new[] { (SyntheticVariations.WeightAxis, (double)LightWeight, (double)RegularWeight, (double)HeavyWeight, AxisName) };
        var instances = new (int NameId, double[] Coordinates)[] { (RegularName, [RegularWeight]), (SemiName, [SemiWeight]) };
        tables.Add((SyntheticVariations.FvarTag, SyntheticVariations.Fvar(axes, instances)));
        tables.Add((SyntheticVariations.HvarTag, SyntheticVariations.Hvar([(0.0, 1.0, 1.0)], rows)));
        return SyntheticSfnt.Build(SyntheticSfnt.PostScriptVersion, tables);
    }

    /// <summary>Creates the control values.</summary>
    /// <returns>The 'cvt ' table.</returns>
    private static byte[] CreateControlValues()
    {
        var cvt = new byte[ControlValues * sizeof(short)];
        for (var index = 0; index < ControlValues; index++)
        {
            BinaryPrimitives.WriteInt16BigEndian(cvt.AsSpan(index * sizeof(short)), (short)((index * ControlValueStep) + FirstControlValue));
        }

        return cvt;
    }

    /// <summary>Creates a 'cvar' table with one tuple at the heaviest weight that changes every control value.</summary>
    /// <returns>The table.</returns>
    private static byte[] CreateControlValueVariations()
    {
        const int headerSize = CvarHeaderSize;
        const int tupleHeaderSize = CvarTupleHeaderSize;
        const int dataSize = CvarDataPrefix + ControlValues;
        var cvar = new byte[headerSize + tupleHeaderSize + dataSize];
        BinaryPrimitives.WriteUInt16BigEndian(cvar, 1);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(CvarCountField), 1);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(CvarDataField), headerSize + tupleHeaderSize);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(headerSize), dataSize);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(headerSize + sizeof(ushort)), EmbeddedPeak);
        BinaryPrimitives.WriteUInt16BigEndian(cvar.AsSpan(headerSize + sizeof(uint)), FixedOne);

        // All control values, then one run of byte deltas.
        const int data = headerSize + tupleHeaderSize;
        cvar[data + 1] = ControlValues - 1;
        for (var index = 0; index < ControlValues; index++)
        {
            cvar[data + CvarDataPrefix + index] = (byte)(sbyte)((index % DeltaPeriod) - DeltaOffset);
        }

        return cvar;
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
