// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Builds the tables of small variable fonts: 'fvar', 'avar', 'gvar', 'HVAR', 'MVAR', 'glyf', 'loca', 'OS/2', 'post' and 'name'.</summary>
internal static class SyntheticVariations
{
    /// <summary>The tag of the fvar table.</summary>
    internal const uint FvarTag = 0x66766172;

    /// <summary>The tag of the avar table.</summary>
    internal const uint AvarTag = 0x61766172;

    /// <summary>The tag of the gvar table.</summary>
    internal const uint GvarTag = 0x67766172;

    /// <summary>The tag of the HVAR table.</summary>
    internal const uint HvarTag = 0x48564152;

    /// <summary>The tag of the MVAR table.</summary>
    internal const uint MvarTag = 0x4D564152;

    /// <summary>The tag of the glyf table.</summary>
    internal const uint GlyfTag = 0x676C7966;

    /// <summary>The tag of the loca table.</summary>
    internal const uint LocaTag = 0x6C6F6361;

    /// <summary>The tag of the OS/2 table.</summary>
    internal const uint Os2Tag = 0x4F532F32;

    /// <summary>The tag of the post table.</summary>
    internal const uint PostTag = 0x706F7374;

    /// <summary>The tag of the name table.</summary>
    internal const uint NameTag = 0x6E616D65;

    /// <summary>The tag of the weight axis.</summary>
    internal const uint WeightAxis = 0x77676874;

    /// <summary>The tag of the width axis.</summary>
    internal const uint WidthAxis = 0x77647468;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 16.16 fixed-point number and of a variation instance coordinate.</summary>
    private const int FixedSize = 4;

    /// <summary>The size of the fixed part of an instance record: name identifier and flags.</summary>
    private const int InstanceFixedSize = 4;

    /// <summary>The number of count and size pairs of an fvar header.</summary>
    private const int CountSizePairs = 2;

    /// <summary>The offset of the axes array offset in an fvar header.</summary>
    private const int FvarAxesOffsetField = 4;

    /// <summary>The offset of the count and size pairs field in an fvar header.</summary>
    private const int FvarCountSizePairsField = 6;

    /// <summary>The offset of the axis count in an fvar header.</summary>
    private const int FvarAxisCountField = 8;

    /// <summary>The offset of the axis size in an fvar header.</summary>
    private const int FvarAxisSizeField = 10;

    /// <summary>The offset of the instance count in an fvar header.</summary>
    private const int FvarInstanceCountField = 12;

    /// <summary>The offset of the instance size in an fvar header.</summary>
    private const int FvarInstanceSizeField = 14;

    /// <summary>The offset of the minimum coordinate in an axis record.</summary>
    private const int AxisMinimumField = 4;

    /// <summary>The offset of the default coordinate in an axis record.</summary>
    private const int AxisDefaultField = 8;

    /// <summary>The offset of the maximum coordinate in an axis record.</summary>
    private const int AxisMaximumField = 12;

    /// <summary>The offset of the name identifier in an axis record.</summary>
    private const int AxisNameField = 18;

    /// <summary>The offset of the axis count in a gvar header.</summary>
    private const int GvarAxisCountField = 4;

    /// <summary>The offset of the shared tuples offset in a gvar header.</summary>
    private const int GvarSharedOffsetField = 8;

    /// <summary>The offset of the glyph count in a gvar header.</summary>
    private const int GvarGlyphCountField = 12;

    /// <summary>The offset of the glyph variation data offset in a gvar header.</summary>
    private const int GvarDataOffsetField = 16;

    /// <summary>The index of the low byte of the store offset in an HVAR header.</summary>
    private const int HvarStoreOffsetLowByte = 7;

    /// <summary>The mask of the bits that make a count a multiple of four.</summary>
    private const int FourByteMask = 3;

    /// <summary>The offset of the glyph count in a maxp table.</summary>
    private const int GlyphCountField = 4;

    /// <summary>The version of the OS/2 table.</summary>
    private const int Os2Version = 2;

    /// <summary>The offset of the weight class in an OS/2 table.</summary>
    private const int Os2WeightField = 4;

    /// <summary>The offset of the width class in an OS/2 table.</summary>
    private const int Os2WidthField = 6;

    /// <summary>The offset of the selection flags in an OS/2 table.</summary>
    private const int Os2SelectionField = 62;

    /// <summary>The offset of the typographic ascender in an OS/2 table.</summary>
    private const int Os2TypoAscenderField = 68;

    /// <summary>The offset of the typographic descender in an OS/2 table.</summary>
    private const int Os2TypoDescenderField = 70;

    /// <summary>The offset of the Windows ascent in an OS/2 table.</summary>
    private const int Os2WinAscentField = 74;

    /// <summary>The offset of the Windows descent in an OS/2 table.</summary>
    private const int Os2WinDescentField = 76;

    /// <summary>The offset of the x-height in an OS/2 table.</summary>
    private const int Os2XHeightField = 86;

    /// <summary>The offset of the capital height in an OS/2 table.</summary>
    private const int Os2CapHeightField = 88;

    /// <summary>The selection flag of regular text.</summary>
    private const int RegularSelection = 0x40;

    /// <summary>The typographic ascender of the font.</summary>
    private const int TypoAscent = 800;

    /// <summary>The typographic descender of the font.</summary>
    private const int TypoDescent = -200;

    /// <summary>The Windows ascent of the font.</summary>
    private const int WinAscent = 900;

    /// <summary>The Windows descent of the font.</summary>
    private const int WinDescent = 250;

    /// <summary>The version three of the post table.</summary>
    private const uint PostVersionThree = 0x00030000;

    /// <summary>The offset of the underline position in a post table.</summary>
    private const int PostPositionField = 8;

    /// <summary>The offset of the underline thickness in a post table.</summary>
    private const int PostThicknessField = 10;

    /// <summary>The offset of the record count in a name table.</summary>
    private const int NameCountField = 2;

    /// <summary>The offset of the storage offset in a name table.</summary>
    private const int NameStorageField = 4;

    /// <summary>The Windows platform identifier.</summary>
    private const int WindowsPlatform = 3;

    /// <summary>The Unicode BMP encoding identifier of the Windows platform.</summary>
    private const int UnicodeBmpEncoding = 1;

    /// <summary>The offset of the encoding in a name record.</summary>
    private const int NameEncodingField = 2;

    /// <summary>The offset of the language in a name record.</summary>
    private const int NameLanguageField = 4;

    /// <summary>The offset of the name identifier in a name record.</summary>
    private const int NameIdField = 6;

    /// <summary>The offset of the length in a name record.</summary>
    private const int NameLengthField = 8;

    /// <summary>The offset of the storage offset in a name record.</summary>
    private const int NameOffsetField = 10;

    /// <summary>The size of the part of a glyph variation data header before the tuple headers.</summary>
    private const int TupleHeaderSize = 4;

    /// <summary>The number of bits of a 16-bit value.</summary>
    private const int LongShift = 16;

    /// <summary>The 2.14 fixed-point scale.</summary>
    private const double Fixed14 = 16384.0;

    /// <summary>The 16.16 fixed-point scale.</summary>
    private const double Fixed16 = 65536.0;

    /// <summary>The size of an axis record.</summary>
    private const int AxisSize = 20;

    /// <summary>The size of the fvar header.</summary>
    private const int FvarHeader = 16;

    /// <summary>The flag of a tuple that carries its own peak.</summary>
    private const int EmbeddedPeak = 0x8000;

    /// <summary>The flag of a tuple that has an intermediate region.</summary>
    private const int Intermediate = 0x4000;

    /// <summary>The flag of a tuple that has its own point numbers.</summary>
    private const int PrivatePoints = 0x2000;

    /// <summary>The longest run of a packed list.</summary>
    private const int RunLength = 64;

    /// <summary>The flag of a packed run of 16-bit values.</summary>
    private const int WordRun = 0x40;

    /// <summary>The flag of a packed run of 16-bit point numbers.</summary>
    private const int PointWordRun = 0x80;

    /// <summary>The size of a long offset.</summary>
    private const int LongOffset = 4;

    /// <summary>The size of the gvar header.</summary>
    private const int GvarHeader = 20;

    /// <summary>The size of a component record with word arguments and no transform.</summary>
    private const int ComponentFlags = 0x0003;

    /// <summary>The component flag of another component.</summary>
    private const int MoreComponents = 0x0020;

    /// <summary>The size of the OS/2 table of version two.</summary>
    private const int Os2Size = 96;

    /// <summary>The size of the post table header.</summary>
    private const int PostSize = 32;

    /// <summary>The size of a name record.</summary>
    private const int NameRecordSize = 12;

    /// <summary>The size of the name table header.</summary>
    private const int NameHeader = 6;

    /// <summary>The Windows English language identifier.</summary>
    private const int English = 0x0409;

    /// <summary>The size of the MVAR header.</summary>
    private const int MvarHeader = 12;

    /// <summary>The size of the MVAR value record.</summary>
    private const int MvarRecord = 8;

    /// <summary>The size of the HVAR header.</summary>
    private const int HvarHeader = 20;

    /// <summary>The size of the fixed part of an item variation store.</summary>
    private const int StoreHeader = 12;

    /// <summary>The size of an item variation data header.</summary>
    private const int DataHeader = 6;

    /// <summary>The size of a head table.</summary>
    private const int HeadSize = 54;

    /// <summary>The offset of the location format in the head table.</summary>
    private const int LocationFormat = 50;

    /// <summary>The size of the maxp table of version one.</summary>
    private const int MaxpSize = 32;

    /// <summary>The version one of a maxp table.</summary>
    private const uint MaxpVersionOne = 0x00010000;

    /// <summary>Creates an fvar table.</summary>
    /// <param name="axes">The axes: tag, minimum, default, maximum and name identifier.</param>
    /// <param name="instances">The instances: subfamily name identifier and coordinates.</param>
    /// <returns>The table.</returns>
    internal static byte[] Fvar((uint Tag, double Minimum, double Default, double Maximum, int NameId)[] axes, (int NameId, double[] Coordinates)[] instances)
    {
        var instanceSize = InstanceFixedSize + (FixedSize * axes.Length) + WordSize;
        var table = new byte[FvarHeader + (AxisSize * axes.Length) + (instanceSize * instances.Length)];
        BinaryPrimitives.WriteUInt16BigEndian(table, 1);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarAxesOffsetField), FvarHeader);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarCountSizePairsField), CountSizePairs);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarAxisCountField), (ushort)axes.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarAxisSizeField), AxisSize);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarInstanceCountField), (ushort)instances.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(FvarInstanceSizeField), (ushort)instanceSize);
        for (var index = 0; index < axes.Length; index++)
        {
            var at = FvarHeader + (AxisSize * index);
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(at), axes[index].Tag);
            BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(at + AxisMinimumField), (int)(axes[index].Minimum * Fixed16));
            BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(at + AxisDefaultField), (int)(axes[index].Default * Fixed16));
            BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(at + AxisMaximumField), (int)(axes[index].Maximum * Fixed16));
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(at + AxisNameField), (ushort)axes[index].NameId);
        }

        for (var index = 0; index < instances.Length; index++)
        {
            var at = FvarHeader + (AxisSize * axes.Length) + (instanceSize * index);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(at), (ushort)instances[index].NameId);
            for (var axis = 0; axis < axes.Length; axis++)
            {
                BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(at + InstanceFixedSize + (FixedSize * axis)), (int)(instances[index].Coordinates[axis] * Fixed16));
            }

            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(at + instanceSize - WordSize), ushort.MaxValue);
        }

        return table;
    }

    /// <summary>Creates an avar table.</summary>
    /// <param name="maps">The segment map of each axis as pairs of normalized coordinates.</param>
    /// <returns>The table.</returns>
    internal static byte[] Avar((double From, double To)[][] maps)
    {
        var bytes = new List<byte>();
        AddWord(bytes, 1);
        AddWord(bytes, 0);
        AddWord(bytes, 0);
        AddWord(bytes, maps.Length);
        foreach (var map in maps)
        {
            AddWord(bytes, map.Length);
            foreach (var (from, to) in map)
            {
                AddWord(bytes, (int)Math.Round(from * Fixed14));
                AddWord(bytes, (int)Math.Round(to * Fixed14));
            }
        }

        return [.. bytes];
    }

    /// <summary>Creates a gvar table without shared tuples.</summary>
    /// <param name="axisCount">The number of axes.</param>
    /// <param name="glyphs">The tuples of each glyph; a glyph without tuples has none.</param>
    /// <returns>The table.</returns>
    internal static byte[] Gvar(int axisCount, TupleVariation[][] glyphs)
    {
        var data = new List<byte>();
        var offsets = new int[glyphs.Length + 1];
        for (var glyph = 0; glyph < glyphs.Length; glyph++)
        {
            offsets[glyph] = data.Count;
            if (glyphs[glyph].Length != 0)
            {
                data.AddRange(GlyphData(glyphs[glyph], axisCount));
            }
        }

        offsets[glyphs.Length] = data.Count;
        var dataStart = GvarHeader + (WordSize * offsets.Length);
        var table = new byte[dataStart + data.Count];
        BinaryPrimitives.WriteUInt16BigEndian(table, 1);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(GvarAxisCountField), (ushort)axisCount);
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(GvarSharedOffsetField), (uint)dataStart);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(GvarGlyphCountField), (ushort)glyphs.Length);
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(GvarDataOffsetField), (uint)dataStart);
        for (var index = 0; index < offsets.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(GvarHeader + (WordSize * index)), (ushort)(offsets[index] / WordSize));
        }

        data.CopyTo(table, dataStart);
        return table;
    }

    /// <summary>Creates an HVAR table without index maps.</summary>
    /// <param name="regions">The regions of the first axis: start, peak and end.</param>
    /// <param name="rows">The advance delta of each glyph in each region.</param>
    /// <returns>The table.</returns>
    internal static byte[] Hvar((double Start, double Peak, double End)[] regions, int[][] rows)
    {
        var table = new List<byte>(new byte[HvarHeader]);
        table[1] = 1;
        table[HvarStoreOffsetLowByte] = HvarHeader;
        table.AddRange(ItemStore(regions, rows));
        return [.. table];
    }

    /// <summary>Creates an MVAR table.</summary>
    /// <param name="regions">The regions of the first axis.</param>
    /// <param name="values">The tag of each value and its delta in each region.</param>
    /// <returns>The table.</returns>
    internal static byte[] Mvar((double Start, double Peak, double End)[] regions, (uint Tag, int[] Deltas)[] values)
    {
        var rows = new int[values.Length][];
        for (var index = 0; index < values.Length; index++)
        {
            rows[index] = values[index].Deltas;
        }

        var storeOffset = MvarHeader + (MvarRecord * values.Length);
        var table = new List<byte>();
        AddWord(table, 1);
        AddWord(table, 0);
        AddWord(table, 0);
        AddWord(table, MvarRecord);
        AddWord(table, values.Length);
        AddWord(table, storeOffset);
        for (var index = 0; index < values.Length; index++)
        {
            var tag = new byte[FixedSize];
            BinaryPrimitives.WriteUInt32BigEndian(tag, values[index].Tag);
            table.AddRange(tag);
            AddWord(table, 0);
            AddWord(table, index);
        }

        table.AddRange(ItemStore(regions, rows));
        return [.. table];
    }

    /// <summary>Creates a simple glyph with 16-bit coordinates.</summary>
    /// <param name="points">The points; all are on the curve.</param>
    /// <param name="contourEnds">The index of the last point of each contour.</param>
    /// <returns>The glyph record.</returns>
    internal static byte[] SimpleGlyph((int X, int Y)[] points, params int[] contourEnds)
    {
        var bytes = new List<byte>();
        AddWord(bytes, contourEnds.Length);
        AddWord(bytes, MinOf(points, static point => point.X));
        AddWord(bytes, MinOf(points, static point => point.Y));
        AddWord(bytes, -MinOf(points, static point => -point.X));
        AddWord(bytes, -MinOf(points, static point => -point.Y));
        foreach (var end in contourEnds)
        {
            AddWord(bytes, end);
        }

        AddWord(bytes, 0);
        for (var index = 0; index < points.Length; index++)
        {
            bytes.Add(1);
        }

        var previous = 0;
        foreach (var point in points)
        {
            AddWord(bytes, point.X - previous);
            previous = point.X;
        }

        previous = 0;
        foreach (var point in points)
        {
            AddWord(bytes, point.Y - previous);
            previous = point.Y;
        }

        while ((bytes.Count & FourByteMask) != 0)
        {
            bytes.Add(0);
        }

        return [.. bytes];
    }

    /// <summary>Creates a composite glyph whose components have offsets.</summary>
    /// <param name="bounds">The bounding box written to the header.</param>
    /// <param name="components">The glyph index and the offset of each component.</param>
    /// <returns>The glyph record.</returns>
    internal static byte[] CompositeGlyph(int[] bounds, params (int Glyph, int X, int Y)[] components)
    {
        var bytes = new List<byte>();
        AddWord(bytes, -1);
        foreach (var value in bounds)
        {
            AddWord(bytes, value);
        }

        for (var index = 0; index < components.Length; index++)
        {
            AddWord(bytes, ComponentFlags | (index < components.Length - 1 ? MoreComponents : 0));
            AddWord(bytes, components[index].Glyph);
            AddWord(bytes, components[index].X);
            AddWord(bytes, components[index].Y);
        }

        while ((bytes.Count & FourByteMask) != 0)
        {
            bytes.Add(0);
        }

        return [.. bytes];
    }

    /// <summary>Joins glyph records into a glyf table and a long loca table.</summary>
    /// <param name="glyphs">The glyph records.</param>
    /// <returns>The glyf table and the loca table.</returns>
    internal static (byte[] Glyf, byte[] Loca) GlyfAndLoca(byte[][] glyphs)
    {
        var glyf = new List<byte>();
        var loca = new byte[LongOffset * (glyphs.Length + 1)];
        for (var index = 0; index < glyphs.Length; index++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(LongOffset * index), (uint)glyf.Count);
            glyf.AddRange(glyphs[index]);
        }

        BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(LongOffset * glyphs.Length), (uint)glyf.Count);
        return ([.. glyf], loca);
    }

    /// <summary>Creates a head table with 32-bit glyph locations.</summary>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <returns>The table.</returns>
    internal static byte[] Head(int unitsPerEm)
    {
        var head = SyntheticSfnt.Head(unitsPerEm);
        BinaryPrimitives.WriteInt16BigEndian(head.AsSpan(LocationFormat), 1);
        return head.Length == HeadSize ? head : throw new InvalidOperationException("Unexpected head size.");
    }

    /// <summary>Finds the upright face at the requested design weight using public family enumeration.</summary>
    /// <param name="source">The file containing the family.</param>
    /// <param name="weight">The requested OpenType weight.</param>
    /// <returns>The family face.</returns>
    internal static Typeface SelectFace(Uri source, int weight)
    {
        foreach (var face in Fonts.GetTypefaces(source.AbsoluteUri))
        {
            if (face.Weight.ToOpenTypeWeight() == weight && face.Style == FontStyles.Normal)
            {
                return face;
            }
        }

        throw new InvalidOperationException("The family has no upright face at the requested weight.");
    }

    /// <summary>Creates a maxp table of version one.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The table.</returns>
    internal static byte[] Maxp(int glyphCount)
    {
        var maxp = new byte[MaxpSize];
        BinaryPrimitives.WriteUInt32BigEndian(maxp, MaxpVersionOne);
        BinaryPrimitives.WriteUInt16BigEndian(maxp.AsSpan(GlyphCountField), (ushort)glyphCount);

        // DirectWrite needs nonzero limits. The largest fixture joins two eight-point contours.
        const int profileOffset = 6;
        const int maximumPoints = 8;
        const int componentCount = 2;
        const int compositePoints = maximumPoints * componentCount;
        ReadOnlySpan<ushort> profile = [maximumPoints, 1, compositePoints, componentCount, 1, 0, 0, 0, 0, 0, 0, componentCount, 1];
        for (var index = 0; index < profile.Length; index++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(maxp.AsSpan(profileOffset + (index * sizeof(ushort))), profile[index]);
        }

        return maxp;
    }

    /// <summary>Creates an OS/2 table of version two.</summary>
    /// <param name="weight">The weight class.</param>
    /// <param name="width">The width class.</param>
    /// <param name="lowercaseHeight">The x-height.</param>
    /// <param name="capHeight">The capital height.</param>
    /// <returns>The table.</returns>
    internal static byte[] Os2(int weight, int width, int lowercaseHeight, int capHeight)
    {
        var os2 = new byte[Os2Size];
        BinaryPrimitives.WriteUInt16BigEndian(os2, Os2Version);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(Os2WeightField), (ushort)weight);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(Os2WidthField), (ushort)width);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(Os2SelectionField), RegularSelection);
        BinaryPrimitives.WriteInt16BigEndian(os2.AsSpan(Os2TypoAscenderField), TypoAscent);
        BinaryPrimitives.WriteInt16BigEndian(os2.AsSpan(Os2TypoDescenderField), TypoDescent);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(Os2WinAscentField), WinAscent);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(Os2WinDescentField), WinDescent);
        BinaryPrimitives.WriteInt16BigEndian(os2.AsSpan(Os2XHeightField), (short)lowercaseHeight);
        BinaryPrimitives.WriteInt16BigEndian(os2.AsSpan(Os2CapHeightField), (short)capHeight);
        return os2;
    }

    /// <summary>Creates a post table of version three.</summary>
    /// <param name="underlinePosition">The underline position.</param>
    /// <param name="underlineThickness">The underline thickness.</param>
    /// <returns>The table.</returns>
    internal static byte[] Post(int underlinePosition, int underlineThickness)
    {
        var post = new byte[PostSize];
        BinaryPrimitives.WriteUInt32BigEndian(post, PostVersionThree);
        BinaryPrimitives.WriteInt16BigEndian(post.AsSpan(PostPositionField), (short)underlinePosition);
        BinaryPrimitives.WriteInt16BigEndian(post.AsSpan(PostThicknessField), (short)underlineThickness);
        return post;
    }

    /// <summary>Creates a name table of Windows records in English.</summary>
    /// <param name="names">The name identifiers and their texts.</param>
    /// <returns>The table.</returns>
    internal static byte[] Name(params (int Id, string Text)[] names)
    {
        var storage = new List<byte>();
        var table = new byte[NameHeader + (NameRecordSize * names.Length)];
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameCountField), (ushort)names.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameStorageField), (ushort)table.Length);
        for (var index = 0; index < names.Length; index++)
        {
            var text = Encoding.BigEndianUnicode.GetBytes(names[index].Text);
            var record = NameHeader + (NameRecordSize * index);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record), WindowsPlatform);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameEncodingField), UnicodeBmpEncoding);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameLanguageField), English);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameIdField), (ushort)names[index].Id);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameLengthField), (ushort)text.Length);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameOffsetField), (ushort)storage.Count);
            storage.AddRange(text);
        }

        return [.. table, .. storage];
    }

    /// <summary>Creates an item variation store with one axis.</summary>
    /// <param name="regions">The regions: start, peak and end.</param>
    /// <param name="rows">The delta of each item in each region, with 16 bits.</param>
    /// <returns>The store.</returns>
    internal static byte[] ItemStore((double Start, double Peak, double End)[] regions, int[][] rows)
    {
        var list = new List<byte>();
        AddWord(list, 1);
        AddWord(list, regions.Length);
        foreach (var (start, peak, end) in regions)
        {
            AddWord(list, (int)Math.Round(start * Fixed14));
            AddWord(list, (int)Math.Round(peak * Fixed14));
            AddWord(list, (int)Math.Round(end * Fixed14));
        }

        var data = new List<byte>();
        AddWord(data, rows.Length);
        AddWord(data, regions.Length);
        AddWord(data, regions.Length);
        for (var region = 0; region < regions.Length; region++)
        {
            AddWord(data, region);
        }

        foreach (var row in rows)
        {
            foreach (var delta in row)
            {
                AddWord(data, delta);
            }
        }

        var store = new List<byte>();
        AddWord(store, 1);
        AddLong(store, StoreHeader);
        AddWord(store, 1);
        AddLong(store, StoreHeader + list.Count);
        store.AddRange(list);
        store.AddRange(data);
        return [.. store];
    }

    /// <summary>Creates the variation data of a glyph.</summary>
    /// <param name="tuples">The tuples.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <returns>The data, padded to an even length.</returns>
    private static byte[] GlyphData(TupleVariation[] tuples, int axisCount)
    {
        var headers = new List<byte>();
        var body = new List<byte>();
        foreach (var tuple in tuples)
        {
            var serialized = new List<byte>();
            AddPoints(serialized, tuple.Points);
            AddDeltas(serialized, tuple.Dx);
            AddDeltas(serialized, tuple.Dy);
            var flags = EmbeddedPeak | PrivatePoints | (tuple.Start is null ? 0 : Intermediate);
            AddWord(headers, serialized.Count);
            AddWord(headers, flags);
            AddTuple(headers, tuple.Peak, axisCount);
            if (tuple.Start is not null && tuple.End is not null)
            {
                AddTuple(headers, tuple.Start, axisCount);
                AddTuple(headers, tuple.End, axisCount);
            }

            body.AddRange(serialized);
        }

        var data = new List<byte>();
        AddWord(data, tuples.Length);
        AddWord(data, TupleHeaderSize + headers.Count);
        data.AddRange(headers);
        data.AddRange(body);
        if ((data.Count & 1) != 0)
        {
            data.Add(0);
        }

        return [.. data];
    }

    /// <summary>Adds a tuple of 2.14 coordinates.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="values">The coordinates.</param>
    /// <param name="axisCount">The number of axes.</param>
    private static void AddTuple(List<byte> bytes, double[] values, int axisCount)
    {
        for (var axis = 0; axis < axisCount; axis++)
        {
            AddWord(bytes, (int)Math.Round(values[axis] * Fixed14));
        }
    }

    /// <summary>Adds packed point numbers.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="points">The point numbers, or null for all points.</param>
    private static void AddPoints(List<byte> bytes, int[]? points)
    {
        if (points is null)
        {
            bytes.Add(0);
            return;
        }

        bytes.Add((byte)points.Length);
        var previous = 0;
        for (var index = 0; index < points.Length; index += RunLength)
        {
            var run = Math.Min(RunLength, points.Length - index);
            bytes.Add((byte)(PointWordRun | (run - 1)));
            for (var at = index; at < index + run; at++)
            {
                AddWord(bytes, points[at] - previous);
                previous = points[at];
            }
        }
    }

    /// <summary>Adds packed deltas as runs of 16-bit values.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="deltas">The deltas.</param>
    private static void AddDeltas(List<byte> bytes, int[] deltas)
    {
        for (var index = 0; index < deltas.Length; index += RunLength)
        {
            var run = Math.Min(RunLength, deltas.Length - index);
            bytes.Add((byte)(WordRun | (run - 1)));
            for (var at = index; at < index + run; at++)
            {
                AddWord(bytes, deltas[at]);
            }
        }
    }

    /// <summary>Adds a 16-bit value.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The value.</param>
    private static void AddWord(List<byte> bytes, int value)
    {
        bytes.Add((byte)(value >> ByteBits));
        bytes.Add((byte)value);
    }

    /// <summary>Adds a 32-bit value.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The value.</param>
    private static void AddLong(List<byte> bytes, int value)
    {
        AddWord(bytes, value >> LongShift);
        AddWord(bytes, value);
    }

    /// <summary>Gets the smallest value of a projection of the points.</summary>
    /// <param name="points">The points.</param>
    /// <param name="select">The projection.</param>
    /// <returns>The smallest value.</returns>
    private static int MinOf((int X, int Y)[] points, Func<(int X, int Y), int> select)
    {
        var result = int.MaxValue;
        foreach (var point in points)
        {
            result = Math.Min(result, select(point));
        }

        return result;
    }

    /// <summary>Describes one tuple variation of a glyph.</summary>
    /// <param name="Peak">The peak coordinate of each axis.</param>
    /// <param name="Points">The numbers of the points the deltas belong to, or null for all points including the four phantom points.</param>
    /// <param name="Dx">The x deltas.</param>
    /// <param name="Dy">The y deltas.</param>
    /// <param name="Start">The start of an intermediate region, or null.</param>
    /// <param name="End">The end of an intermediate region, or null.</param>
    internal sealed record TupleVariation(double[] Peak, int[]? Points, int[] Dx, int[] Dy, double[]? Start = null, double[]? End = null);
}
