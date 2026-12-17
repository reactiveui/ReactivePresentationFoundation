// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>
/// The exact, unrounded values of an instance of a variable font. The integer tables of the static font of an instance ('glyf', 'hmtx', 'vmtx') hold
/// values rounded to design units; this private table ('RPFI') keeps what the variations really give: the advances and bearings of both directions, the
/// vertical origins, the bounding boxes and the outline points of TrueType glyphs, and the offsets of their components.
/// </summary>
/// <remarks>
/// The OpenType specification ("OpenType Font Variations Overview") rounds only where a rasterizer hints, so RPF keeps the fractional values for outlines.
/// The design metrics that <see cref="GlyphTypeface"/> reports are rounded half away from zero, as the integer tables hold them, because DirectWrite reports
/// integer design units.
/// The table exists only in the font image that RPF builds for an instance; it is never part of a font file.
/// </remarks>
internal sealed class OpenTypeInstanceData
{
    /// <summary>The tag of the private table, 'RPFI'.</summary>
    internal const uint Tag = 0x52504649;

    /// <summary>The flag of a table that has vertical metrics.</summary>
    internal const uint HasVerticalFlag = 1;

    /// <summary>The flag of a table whose vertical origins come from a 'VORG' table.</summary>
    internal const uint VerticalOriginFlag = 2;

    /// <summary>The flag of a table that has the bounding boxes of the glyphs.</summary>
    internal const uint HasBoundsFlag = 4;

    /// <summary>The index of the advance width in the metrics of a glyph.</summary>
    internal const int AdvanceField = 0;

    /// <summary>The index of the left side bearing in the metrics of a glyph.</summary>
    internal const int LeftBearingField = 1;

    /// <summary>The index of the advance height in the metrics of a glyph.</summary>
    internal const int AdvanceHeightField = 2;

    /// <summary>The index of the top side bearing in the metrics of a glyph.</summary>
    internal const int TopBearingField = 3;

    /// <summary>The index of the vertical origin in the metrics of a glyph.</summary>
    internal const int OriginField = 4;

    /// <summary>The index of the minimum x coordinate in the metrics of a glyph.</summary>
    internal const int MinimumXField = 5;

    /// <summary>The index of the minimum y coordinate in the metrics of a glyph.</summary>
    internal const int MinimumYField = 6;

    /// <summary>The index of the maximum x coordinate in the metrics of a glyph.</summary>
    internal const int MaximumXField = 7;

    /// <summary>The index of the maximum y coordinate in the metrics of a glyph.</summary>
    internal const int MaximumYField = 8;

    /// <summary>The number of values of each glyph.</summary>
    internal const int FieldCount = 9;

    /// <summary>The version of the table.</summary>
    private const uint Version = 1;

    /// <summary>The size of the header: version, glyph count and flags.</summary>
    private const int HeaderSize = 12;

    /// <summary>The offset of the glyph count in the header.</summary>
    private const int GlyphCountField = 4;

    /// <summary>The offset of the flags in the header.</summary>
    private const int FlagsField = 8;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The size of a 64-bit floating-point value.</summary>
    private const int DoubleSize = 8;

    /// <summary>The number of values of a point.</summary>
    private const int WordPair = 2;

    /// <summary>The bytes of the font image.</summary>
    private readonly byte[] _bytes;

    /// <summary>The offset of the table in the font image.</summary>
    private readonly int _start;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeInstanceData"/> class.</summary>
    /// <param name="bytes">The bytes of the font image.</param>
    /// <param name="start">The offset of the table.</param>
    /// <param name="flags">The flags of the table.</param>
    private OpenTypeInstanceData(byte[] bytes, int start, uint flags)
    {
        _bytes = bytes;
        _start = start;
        Flags = flags;
    }

    /// <summary>Gets the flags of the table.</summary>
    internal uint Flags { get; }

    /// <summary>Gets a value indicating whether the table has vertical metrics.</summary>
    internal bool HasVertical => (Flags & HasVerticalFlag) != 0;

    /// <summary>Gets a value indicating whether the vertical origins come from a 'VORG' table, so that the top side bearing follows from the origin.</summary>
    internal bool HasVerticalOrigin => (Flags & VerticalOriginFlag) != 0;

    /// <summary>Gets a value indicating whether the table has the bounding boxes of the glyphs.</summary>
    internal bool HasBounds => (Flags & HasBoundsFlag) != 0;

    /// <summary>Writes the table.</summary>
    /// <param name="flags">The flags of the table.</param>
    /// <param name="metrics">The values of each glyph, <see cref="FieldCount"/> for each; a missing value is NaN.</param>
    /// <param name="outlines">The coordinates of the points of each glyph, x then y for each point, or null for a glyph without exact points.</param>
    /// <returns>The table.</returns>
    internal static byte[] Write(uint flags, double[] metrics, double[]?[] outlines)
    {
        var glyphCount = outlines.Length;
        var size = HeaderSize + (glyphCount * ((FieldCount * DoubleSize) + DWordSize));
        foreach (var outline in outlines)
        {
            size += outline is null ? 0 : DWordSize + (outline.Length * DoubleSize);
        }

        var table = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(table, Version);
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(GlyphCountField), (uint)glyphCount);
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(FlagsField), flags);
        for (var index = 0; index < metrics.Length; index++)
        {
            BinaryPrimitives.WriteDoubleBigEndian(table.AsSpan(HeaderSize + (index * DoubleSize)), metrics[index]);
        }

        var indexStart = HeaderSize + (glyphCount * FieldCount * DoubleSize);
        var position = indexStart + (glyphCount * DWordSize);
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            if (outlines[glyph] is not { } outline)
            {
                continue;
            }

            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(indexStart + (glyph * DWordSize)), (uint)position);
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(position), (uint)(outline.Length / WordPair));
            position += DWordSize;
            for (var index = 0; index < outline.Length; index++)
            {
                BinaryPrimitives.WriteDoubleBigEndian(table.AsSpan(position), outline[index]);
                position += DoubleSize;
            }
        }

        return table;
    }

    /// <summary>Reads the table of a font image.</summary>
    /// <param name="image">The font image.</param>
    /// <param name="directoryOffset">The offset of the table directory.</param>
    /// <param name="glyphCount">The number of glyphs of the font.</param>
    /// <returns>The data, or null when the image has no such table or the table is malformed.</returns>
    internal static OpenTypeInstanceData? TryRead(byte[] image, int directoryOffset, int glyphCount)
    {
        if (OpenTypeFontMetrics.FindTableRange(image, directoryOffset, Tag) is not { } range || range.Length < HeaderSize)
        {
            return null;
        }

        var table = image.AsSpan(range.Offset, range.Length);
        var count = BinaryPrimitives.ReadUInt32BigEndian(table[GlyphCountField..]);
        var needed = HeaderSize + ((long)count * ((FieldCount * DoubleSize) + DWordSize));
        return BinaryPrimitives.ReadUInt32BigEndian(table) != Version || count != glyphCount || needed > range.Length
            ? null
            : new(image, range.Offset, BinaryPrimitives.ReadUInt32BigEndian(table[FlagsField..]));
    }

    /// <summary>Gets one value of a glyph from the bytes of the table.</summary>
    /// <param name="table">The bytes of the table.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="field">The index of the value.</param>
    /// <returns>The value in design units, or NaN when the table has none.</returns>
    internal static double GetField(ReadOnlySpan<byte> table, int glyph, int field)
    {
        if (table.Length < HeaderSize)
        {
            return double.NaN;
        }

        var end = HeaderSize + ((((long)glyph * FieldCount) + field + 1) * DoubleSize);
        return (uint)glyph >= BinaryPrimitives.ReadUInt32BigEndian(table[GlyphCountField..]) || end > table.Length
            ? double.NaN
            : BinaryPrimitives.ReadDoubleBigEndian(table[(int)(end - DoubleSize)..]);
    }

    /// <summary>Reads the exact coordinates of a glyph from the bytes of the table.</summary>
    /// <param name="table">The bytes of the table.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="count">The number of points or components the glyph record has.</param>
    /// <param name="coordinates">The x and y coordinates of each point, one pair after the other.</param>
    /// <returns>Whether the table has exactly that many points for the glyph.</returns>
    internal static bool TryReadExact(ReadOnlySpan<byte> table, int glyph, int count, out double[] coordinates)
    {
        coordinates = [];
        if (table.Length < HeaderSize)
        {
            return false;
        }

        var glyphCount = BinaryPrimitives.ReadUInt32BigEndian(table[GlyphCountField..]);
        var indexStart = HeaderSize + ((long)glyphCount * FieldCount * DoubleSize);
        if ((uint)glyph >= glyphCount || indexStart + ((long)glyphCount * DWordSize) > table.Length)
        {
            return false;
        }

        var offset = BinaryPrimitives.ReadUInt32BigEndian(table[(int)(indexStart + ((long)glyph * DWordSize))..]);
        if (offset == 0 || offset > (uint)table.Length - DWordSize || BinaryPrimitives.ReadUInt32BigEndian(table[(int)offset..]) != count)
        {
            return false;
        }

        var start = (int)offset + DWordSize;
        if (start + ((long)count * WordPair * DoubleSize) > table.Length)
        {
            return false;
        }

        coordinates = new double[count * WordPair];
        for (var index = 0; index < coordinates.Length; index++)
        {
            coordinates[index] = BinaryPrimitives.ReadDoubleBigEndian(table[(start + (index * DoubleSize))..]);
        }

        return true;
    }

    /// <summary>Gets one value of a glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="field">The index of the value.</param>
    /// <returns>The value in design units, or NaN when the table has none.</returns>
    internal double Get(int glyph, int field) => GetField(_bytes.AsSpan(_start), glyph, field);
}
