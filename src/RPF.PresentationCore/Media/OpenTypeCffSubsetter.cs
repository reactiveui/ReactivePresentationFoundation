// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Creates an OpenType font with CFF outlines that keeps only the requested glyphs.</summary>
/// <remarks>
/// The subset is a new, valid CID-keyed CFF1 font, not a copy of bytes of the source. The charstring of every kept glyph is written afresh
/// from its design-space outline (moves, lines and cubic curves, with the advance as the width), which also holds for a CFF2 source and for
/// composite endchar glyphs, so no subroutine, hint, accent component or variation data is kept. Glyph indices are preserved,
/// trailing unused glyphs are removed and every other unused glyph is an empty charstring. The vertical tables and the character map are not kept.
/// </remarks>
internal static class OpenTypeCffSubsetter
{
    /// <summary>The SFNT version of an OpenType font with PostScript outlines.</summary>
    private const uint OttoVersion = 0x4F54544F;

    /// <summary>The fixed-point factor of Type 2 and design coordinates.</summary>
    private const int FixedScale = 65_536;

    /// <summary>The Type 2 rmoveto operator.</summary>
    private const byte RelativeMove = 21;

    /// <summary>The Type 2 rlineto operator.</summary>
    private const byte RelativeLine = 5;

    /// <summary>The Type 2 rrcurveto operator.</summary>
    private const byte RelativeCurve = 8;

    /// <summary>The Type 2 endchar operator.</summary>
    private const byte EndChar = 14;

    /// <summary>The Type 2 token of a 16.16 number.</summary>
    private const byte FixedToken = 255;

    /// <summary>The Type 2 and DICT token of a 16-bit integer.</summary>
    private const byte ShortToken = 28;

    /// <summary>The DICT token of a 32-bit integer.</summary>
    private const byte LongToken = 29;

    /// <summary>The bias of a one-byte number.</summary>
    private const int SingleByteBias = 139;

    /// <summary>The bias of a two-byte number.</summary>
    private const int TwoByteBias = 108;

    /// <summary>The first token of a two-byte positive number.</summary>
    private const int PositiveTwoByteToken = 247;

    /// <summary>The first token of a two-byte negative number.</summary>
    private const int NegativeTwoByteToken = 251;

    /// <summary>The largest magnitude of a one-byte number.</summary>
    private const int SingleByteLimit = 107;

    /// <summary>The largest magnitude of a two-byte number.</summary>
    private const int TwoByteLimit = 1_131;

    /// <summary>The number of values of one byte.</summary>
    private const int ByteRange = 256;

    /// <summary>The DICT escape byte.</summary>
    private const byte Escape = 12;

    /// <summary>The Top DICT operator that gives the charset offset.</summary>
    private const byte CharsetOperator = 15;

    /// <summary>The Top DICT operator that gives the CharStrings offset.</summary>
    private const byte CharStringsOperator = 17;

    /// <summary>The DICT operator that gives the Private DICT size and offset.</summary>
    private const byte PrivateOperator = 18;

    /// <summary>The Private DICT operator that gives the default width.</summary>
    private const byte DefaultWidthOperator = 20;

    /// <summary>The escaped Top DICT operator of the registry, ordering and supplement.</summary>
    private const byte RosOperator = 30;

    /// <summary>The escaped Top DICT operator of the CID count.</summary>
    private const byte CidCountOperator = 34;

    /// <summary>The escaped Top DICT operator of the Font DICT array offset.</summary>
    private const byte FontDictionaryArrayOperator = 36;

    /// <summary>The escaped Top DICT operator of the Font DICT select offset.</summary>
    private const byte FontDictionarySelectOperator = 37;

    /// <summary>The string identifier of the first custom string, which names the registry.</summary>
    private const int RegistrySid = 391;

    /// <summary>The string identifier of the second custom string, which names the ordering.</summary>
    private const int OrderingSid = 392;

    /// <summary>The length of the Top DICT, in which every operand is a five-byte integer.</summary>
    private const int TopDictionaryLength = 50;

    /// <summary>The number of points of a cubic curve.</summary>
    private const int CubicPoints = 3;

    /// <summary>The largest value that three bytes hold.</summary>
    private const int ThreeByteLimit = 0xFF_FFFF;

    /// <summary>The number of bytes of a three-byte INDEX offset.</summary>
    private const int ThreeByteSize = 3;

    /// <summary>The format of the charset, which lists ranges with 16-bit counts.</summary>
    private const int CharsetRangeFormat = 2;

    /// <summary>The format of the Font DICT select table, which lists ranges with 16-bit glyph indices.</summary>
    private const int FontDictionarySelectFormat = 3;

    /// <summary>The CFF header.</summary>
    private static readonly byte[] Header = [1, 0, 4, 4];

    /// <summary>The name of the font in the name INDEX.</summary>
    private static readonly byte[] FontName = "RPFSubset"u8.ToArray();

    /// <summary>The Private DICT, which sets the default width to zero.</summary>
    private static readonly byte[] PrivateDictionary = [SingleByteBias, DefaultWidthOperator];

    /// <summary>The empty charstring of an unused glyph.</summary>
    private static readonly byte[] EmptyCharString = [EndChar];

    /// <summary>Computes a subset of one face.</summary>
    /// <param name="fontBytes">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the face's table directory.</param>
    /// <param name="glyphs">The glyphs to keep.</param>
    /// <param name="metrics">The metrics of the face.</param>
    /// <param name="cff">The CFF or CFF2 outlines of the face.</param>
    /// <returns>The subset font file.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A requested glyph is not in the face.</exception>
    /// <exception cref="InvalidDataException">The font tables are malformed.</exception>
    internal static byte[] Compute(byte[] fontBytes, int directoryOffset, IEnumerable<ushort> glyphs, OpenTypeFontMetrics metrics, OpenTypeCffFont cff)
    {
        var directory = new TrueTypeTableDirectory(fontBytes, directoryOffset);
        var head = directory.Require(TrueTypeTags.Head);
        var hhea = directory.Require(TrueTypeTags.Hhea);
        var maxp = directory.Require(TrueTypeTags.Maxp);
        var hmtx = directory.Require(TrueTypeTags.Hmtx);
        var included = new bool[metrics.GlyphCount];
        included[0] = true;
        foreach (var glyph in glyphs)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyph, included.Length, nameof(glyphs));
            included[glyph] = true;
        }

        var keptCount = Array.LastIndexOf(included, true) + 1;
        var charStrings = new List<byte[]>(keptCount);
        for (var glyph = 0; glyph < keptCount; glyph++)
        {
            charStrings.Add(included[glyph] ? BuildCharString(cff, metrics, glyph) : EmptyCharString);
        }

        var tables = new List<TrueTypeTable>
        {
            new(TrueTypeTags.Head, head),
            new(TrueTypeTags.Hhea, TrueTypeTableEdits.WithWord(hhea, TrueTypeTableEdits.HorizontalMetricCountOffset, keptCount)),
            new(TrueTypeTags.Maxp, TrueTypeTableEdits.WithWord(maxp, TrueTypeTableEdits.GlyphCountOffset, keptCount)),
            new(TrueTypeTags.Hmtx, TrueTypeTableEdits.BuildMetrics(hmtx, TrueTypeTableEdits.ReadWord(hhea, TrueTypeTableEdits.HorizontalMetricCountOffset), keptCount)),
            new(TrueTypeTags.Cff, BuildTable(charStrings)),
        };
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Name);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Os2);
        TrueTypeTableEdits.AddOptional(tables, directory, TrueTypeTags.Post);
        tables.Add(new(TrueTypeTags.Cmap, TrueTypeTableEdits.CreateEmptyCharacterMap()));
        return TrueTypeFontWriter.Build(tables, OttoVersion);
    }

    /// <summary>Writes the Type 2 charstring of a glyph from its design-space outline.</summary>
    /// <param name="cff">The outlines of the face.</param>
    /// <param name="metrics">The metrics of the face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <returns>The charstring.</returns>
    private static byte[] BuildCharString(OpenTypeCffFont cff, OpenTypeFontMetrics metrics, int glyph)
    {
        var advance = cff.ReadGlyphMetrics(glyph, metrics).Advance;
        var outline = PathGeometry.CreateFromGeometry(cff.ReadGlyphGeometry(glyph, metrics.UnitsPerEm, italicSimulation: false));
        using var data = new MemoryStream();
        var pending = advance != 0 ? WriteNumber((long)advance * FixedScale) : [];
        var x = 0L;
        var y = 0L;
        foreach (var figure in outline.Figures)
        {
            var start = ToFixed(figure.StartPoint);
            data.Write(pending);
            pending = [];
            WritePoint(data, start, ref x, ref y);
            data.WriteByte(RelativeMove);
            WriteSegments(data, figure, ref x, ref y);
        }

        data.Write(pending);
        data.WriteByte(EndChar);
        return data.ToArray();
    }

    /// <summary>Writes the lines and curves of a figure.</summary>
    /// <param name="data">The charstring.</param>
    /// <param name="figure">The figure.</param>
    /// <param name="x">The current x coordinate in 16.16 units.</param>
    /// <param name="y">The current y coordinate in 16.16 units.</param>
    private static void WriteSegments(MemoryStream data, PathFigure figure, ref long x, ref long y)
    {
        foreach (var segment in figure.Segments)
        {
            WriteSegment(data, segment, ref x, ref y);
        }
    }

    /// <summary>Writes one segment, ignoring a kind of segment that an outline of lines and cubic curves does not have.</summary>
    /// <param name="data">The charstring.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="x">The current x coordinate in 16.16 units.</param>
    /// <param name="y">The current y coordinate in 16.16 units.</param>
    private static void WriteSegment(MemoryStream data, PathSegment segment, ref long x, ref long y)
    {
        if (segment is LineSegment line)
        {
            WriteLine(data, line.Point, ref x, ref y);
        }
        else if (segment is PolyLineSegment polyLine)
        {
            foreach (var point in polyLine.Points)
            {
                WriteLine(data, point, ref x, ref y);
            }
        }
        else if (segment is BezierSegment bezier)
        {
            WriteCurve(data, bezier.Point1, bezier.Point2, bezier.Point3, ref x, ref y);
        }
        else if (segment is PolyBezierSegment polyBezier)
        {
            for (var i = 0; i + CubicPoints <= polyBezier.Points.Count; i += CubicPoints)
            {
                WriteCurve(data, polyBezier.Points[i], polyBezier.Points[i + 1], polyBezier.Points[i + CubicPoints - 1], ref x, ref y);
            }
        }
    }

    /// <summary>Writes one line.</summary>
    /// <param name="data">The charstring.</param>
    /// <param name="point">The end point in geometry coordinates.</param>
    /// <param name="x">The current x coordinate in 16.16 units.</param>
    /// <param name="y">The current y coordinate in 16.16 units.</param>
    private static void WriteLine(MemoryStream data, Point point, ref long x, ref long y)
    {
        WritePoint(data, ToFixed(point), ref x, ref y);
        data.WriteByte(RelativeLine);
    }

    /// <summary>Writes one cubic curve.</summary>
    /// <param name="data">The charstring.</param>
    /// <param name="first">The first control point in geometry coordinates.</param>
    /// <param name="second">The second control point in geometry coordinates.</param>
    /// <param name="end">The end point in geometry coordinates.</param>
    /// <param name="x">The current x coordinate in 16.16 units.</param>
    /// <param name="y">The current y coordinate in 16.16 units.</param>
    private static void WriteCurve(MemoryStream data, Point first, Point second, Point end, ref long x, ref long y)
    {
        WritePoint(data, ToFixed(first), ref x, ref y);
        WritePoint(data, ToFixed(second), ref x, ref y);
        WritePoint(data, ToFixed(end), ref x, ref y);
        data.WriteByte(RelativeCurve);
    }

    /// <summary>Converts a point of the outline, whose y axis points down, to design units in 16.16 fixed point.</summary>
    /// <param name="point">The point in geometry coordinates.</param>
    /// <returns>The design point.</returns>
    private static (long X, long Y) ToFixed(Point point) =>
        ((long)Math.Round(point.X * FixedScale, MidpointRounding.AwayFromZero), (long)Math.Round(-point.Y * FixedScale, MidpointRounding.AwayFromZero));

    /// <summary>Writes the displacement to a point and moves the current point there.</summary>
    /// <param name="data">The charstring.</param>
    /// <param name="target">The target in 16.16 design units.</param>
    /// <param name="x">The current x coordinate.</param>
    /// <param name="y">The current y coordinate.</param>
    private static void WritePoint(MemoryStream data, (long X, long Y) target, ref long x, ref long y)
    {
        data.Write(WriteNumber(target.X - x));
        data.Write(WriteNumber(target.Y - y));
        x = target.X;
        y = target.Y;
    }

    /// <summary>Encodes a 16.16 value as a Type 2 number.</summary>
    /// <param name="fixedValue">The value in 16.16 units.</param>
    /// <returns>The encoded number.</returns>
    private static byte[] WriteNumber(long fixedValue)
    {
        if (fixedValue % FixedScale != 0)
        {
            var fractional = new byte[sizeof(int) + 1];
            fractional[0] = FixedToken;
            BinaryPrimitives.WriteInt32BigEndian(fractional.AsSpan(1), (int)Math.Clamp(fixedValue, int.MinValue, int.MaxValue));
            return fractional;
        }

        var value = (int)Math.Clamp(fixedValue / FixedScale, short.MinValue, short.MaxValue);
        if (Math.Abs(value) <= SingleByteLimit)
        {
            return [(byte)(value + SingleByteBias)];
        }

        if (Math.Abs(value) <= TwoByteLimit)
        {
            var magnitude = Math.Abs(value) - TwoByteBias;
            return [(byte)((value > 0 ? PositiveTwoByteToken : NegativeTwoByteToken) + (magnitude / ByteRange)), (byte)(magnitude % ByteRange)];
        }

        return [ShortToken, (byte)(value >> 8), (byte)value];
    }

    /// <summary>Builds the CFF table around the charstrings.</summary>
    /// <param name="charStrings">The charstring of every glyph.</param>
    /// <returns>The table.</returns>
    private static byte[] BuildTable(List<byte[]> charStrings)
    {
        var glyphCount = charStrings.Count;
        var names = BuildIndex([FontName]);
        var strings = BuildIndex(["Adobe"u8.ToArray(), "Identity"u8.ToArray()]);
        var globalSubroutines = BuildIndex([]);
        var topIndexLength = BuildIndex([new byte[TopDictionaryLength]]).Length;
        var charset = BuildCharset(glyphCount);
        var select = BuildFontDictionarySelect(glyphCount);
        var charStringIndex = BuildIndex(charStrings);
        var privateOffset = Header.Length + names.Length + topIndexLength + strings.Length + globalSubroutines.Length + charset.Length + select.Length + charStringIndex.Length;
        var fontDictionaryOffset = privateOffset + PrivateDictionary.Length;
        var charsetOffset = Header.Length + names.Length + topIndexLength + strings.Length + globalSubroutines.Length;
        var topDictionary = BuildTopDictionary(glyphCount, charsetOffset, charsetOffset + charset.Length, charsetOffset + charset.Length + select.Length, fontDictionaryOffset);
        using var table = new MemoryStream();
        foreach (var part in new[] { Header, names, BuildIndex([topDictionary]), strings, globalSubroutines, charset, select, charStringIndex, PrivateDictionary })
        {
            table.Write(part);
        }

        table.Write(BuildIndex([BuildFontDictionary(privateOffset)]));
        return table.ToArray();
    }

    /// <summary>Builds the Top DICT of a CID-keyed font.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="charsetOffset">The offset of the charset.</param>
    /// <param name="selectOffset">The offset of the Font DICT select table.</param>
    /// <param name="charStringsOffset">The offset of the CharStrings INDEX.</param>
    /// <param name="fontDictionaryOffset">The offset of the Font DICT INDEX.</param>
    /// <returns>The Top DICT.</returns>
    private static byte[] BuildTopDictionary(int glyphCount, int charsetOffset, int selectOffset, int charStringsOffset, int fontDictionaryOffset)
    {
        using var dictionary = new MemoryStream();
        WriteIntegers(dictionary, RegistrySid, OrderingSid, 0);
        dictionary.Write([Escape, RosOperator]);
        WriteIntegers(dictionary, glyphCount);
        dictionary.Write([Escape, CidCountOperator]);
        WriteIntegers(dictionary, charsetOffset);
        dictionary.WriteByte(CharsetOperator);
        WriteIntegers(dictionary, selectOffset);
        dictionary.Write([Escape, FontDictionarySelectOperator]);
        WriteIntegers(dictionary, charStringsOffset);
        dictionary.WriteByte(CharStringsOperator);
        WriteIntegers(dictionary, fontDictionaryOffset);
        dictionary.Write([Escape, FontDictionaryArrayOperator]);
        return dictionary.ToArray();
    }

    /// <summary>Builds the one Font DICT, which names the Private DICT.</summary>
    /// <param name="privateOffset">The offset of the Private DICT.</param>
    /// <returns>The Font DICT.</returns>
    private static byte[] BuildFontDictionary(int privateOffset)
    {
        using var dictionary = new MemoryStream();
        WriteIntegers(dictionary, PrivateDictionary.Length, privateOffset);
        dictionary.WriteByte(PrivateOperator);
        return dictionary.ToArray();
    }

    /// <summary>Writes DICT integers of five bytes each.</summary>
    /// <param name="dictionary">The DICT.</param>
    /// <param name="values">The values.</param>
    private static void WriteIntegers(MemoryStream dictionary, params int[] values)
    {
        Span<byte> number = stackalloc byte[sizeof(int)];
        foreach (var value in values)
        {
            dictionary.WriteByte(LongToken);
            BinaryPrimitives.WriteInt32BigEndian(number, value);
            dictionary.Write(number);
        }
    }

    /// <summary>Builds a CID charset that maps glyph indices to the same character identifiers.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The charset.</returns>
    private static byte[] BuildCharset(int glyphCount)
    {
        if (glyphCount == 1)
        {
            return [0];
        }

        var charset = new byte[sizeof(byte) + sizeof(ushort) + sizeof(ushort)];
        charset[0] = CharsetRangeFormat;
        BinaryPrimitives.WriteUInt16BigEndian(charset.AsSpan(1), 1);
        BinaryPrimitives.WriteUInt16BigEndian(charset.AsSpan(1 + sizeof(ushort)), (ushort)(glyphCount - CharsetRangeFormat));
        return charset;
    }

    /// <summary>Builds a Font DICT select table that assigns every glyph to the one Font DICT.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The table.</returns>
    private static byte[] BuildFontDictionarySelect(int glyphCount)
    {
        var select = new byte[sizeof(byte) + sizeof(ushort) + sizeof(ushort) + sizeof(byte) + sizeof(ushort)];
        select[0] = FontDictionarySelectFormat;
        BinaryPrimitives.WriteUInt16BigEndian(select.AsSpan(1), 1);
        BinaryPrimitives.WriteUInt16BigEndian(select.AsSpan(1 + sizeof(uint) + sizeof(byte)), (ushort)glyphCount);
        return select;
    }

    /// <summary>Builds a CFF INDEX.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The INDEX.</returns>
    private static byte[] BuildIndex(List<byte[]> objects)
    {
        if (objects.Count == 0)
        {
            return [0, 0];
        }

        var total = 1;
        foreach (var item in objects)
        {
            total += item.Length;
        }

        var offsetSize = GetOffsetSize(total);
        using var index = new MemoryStream();
        Span<byte> number = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt16BigEndian(number, (ushort)objects.Count);
        index.Write(number[..sizeof(ushort)]);
        index.WriteByte((byte)offsetSize);
        var offset = 1U;
        WriteOffset(index, number, offset, offsetSize);
        foreach (var item in objects)
        {
            offset += (uint)item.Length;
            WriteOffset(index, number, offset, offsetSize);
        }

        foreach (var item in objects)
        {
            index.Write(item);
        }

        return index.ToArray();
    }

    /// <summary>Chooses the smallest offset size that holds the largest offset of an INDEX.</summary>
    /// <param name="largestOffset">The largest offset.</param>
    /// <returns>The number of bytes of an offset.</returns>
    private static int GetOffsetSize(int largestOffset)
    {
        if (largestOffset <= byte.MaxValue)
        {
            return 1;
        }

        if (largestOffset <= ushort.MaxValue)
        {
            return sizeof(ushort);
        }

        return largestOffset <= ThreeByteLimit ? ThreeByteSize : sizeof(uint);
    }

    /// <summary>Writes one INDEX offset.</summary>
    /// <param name="index">The INDEX.</param>
    /// <param name="scratch">A buffer of four bytes.</param>
    /// <param name="value">The offset.</param>
    /// <param name="size">The number of bytes of an offset.</param>
    private static void WriteOffset(MemoryStream index, Span<byte> scratch, uint value, int size)
    {
        BinaryPrimitives.WriteUInt32BigEndian(scratch, value);
        index.Write(scratch[(sizeof(uint) - size)..]);
    }
}
