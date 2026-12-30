// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Creates the static font of an instance of a variable font: the tables of the instance replace those of the default instance and the variation tables are dropped.</summary>
/// <remarks>
/// Outlines of TrueType variable fonts are written to new 'glyf' and 'loca' tables, with the coordinates rounded to design units.
/// The unrounded values go to the private 'RPFI' table (see <see cref="OpenTypeInstanceData"/>), which the outline readers of RPF prefer.
/// The 'CFF2' table is kept as it is: its blend operators are evaluated at the instance by the
/// reader of the CFF2 table. The advances, bearings and font-wide metrics come from 'HVAR', 'VVAR' and 'MVAR', or from the phantom points of 'gvar' when 'HVAR' is absent.
/// The 'cvar' table varies the control values of the 'cvt ' table, which are rounded to design units.
/// </remarks>
internal static class OpenTypeVariationInstancer
{
    /// <summary>The head table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The maxp table tag.</summary>
    private const uint MaxpTag = 0x6D617870;

    /// <summary>The hhea table tag.</summary>
    private const uint HheaTag = 0x68686561;

    /// <summary>The hmtx table tag.</summary>
    private const uint HmtxTag = 0x686D7478;

    /// <summary>The glyf table tag.</summary>
    private const uint GlyfTag = 0x676C7966;

    /// <summary>The loca table tag.</summary>
    private const uint LocaTag = 0x6C6F6361;

    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The post table tag.</summary>
    private const uint PostTag = 0x706F7374;

    /// <summary>The vhea table tag.</summary>
    private const uint VheaTag = 0x76686561;

    /// <summary>The vmtx table tag.</summary>
    private const uint VmtxTag = 0x766D7478;

    /// <summary>The cvar table tag.</summary>
    private const uint CvarTag = 0x63766172;

    /// <summary>The 'cvt ' table tag.</summary>
    private const uint CvtTag = 0x63767420;

    /// <summary>The STAT table tag.</summary>
    private const uint StatTag = 0x53544154;

    /// <summary>The DSIG table tag.</summary>
    private const uint DsigTag = 0x44534947;

    /// <summary>The size of the SFNT header.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of a table directory entry.</summary>
    private const int EntrySize = 16;

    /// <summary>The offset of the table count in the SFNT header.</summary>
    private const int TableCountField = 4;

    /// <summary>The offset of the table offset in a directory entry.</summary>
    private const int TableOffsetField = 8;

    /// <summary>The offset of the table length in a directory entry.</summary>
    private const int TableLengthField = 12;

    /// <summary>The padding mask of four bytes.</summary>
    private const int FourByteMask = 3;

    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The offset of the bounding box in the head table.</summary>
    private const int HeadBoundsField = 36;

    /// <summary>The offset of the mac style in the head table.</summary>
    private const int HeadMacStyleField = 44;

    /// <summary>The offset of the location format in the head table.</summary>
    private const int HeadLocationFormatField = 50;

    /// <summary>The length of the head table.</summary>
    private const int HeadLength = 54;

    /// <summary>The offset of the ascender in the hhea and vhea tables.</summary>
    private const int AscenderField = 4;

    /// <summary>The offset of the descender in the hhea and vhea tables.</summary>
    private const int DescenderField = 6;

    /// <summary>The offset of the line gap in the hhea and vhea tables.</summary>
    private const int LineGapField = 8;

    /// <summary>The offset of the maximum advance in the hhea table.</summary>
    private const int AdvanceMaximumField = 10;

    /// <summary>The offset of the metric count in the hhea and vhea tables.</summary>
    private const int MetricCountField = 34;

    /// <summary>The length of the hhea and vhea tables.</summary>
    private const int HheaLength = 36;

    /// <summary>The offset of the glyph count in the maxp table.</summary>
    private const int GlyphCountField = 4;

    /// <summary>The offset of the weight class in the OS/2 table.</summary>
    private const int WeightClassField = 4;

    /// <summary>The offset of the width class in the OS/2 table.</summary>
    private const int WidthClassField = 6;

    /// <summary>The offset of the selection flags in the OS/2 table.</summary>
    private const int SelectionField = 62;

    /// <summary>The offset of the typographic ascender in the OS/2 table.</summary>
    private const int TypoAscenderField = 68;

    /// <summary>The offset of the typographic descender in the OS/2 table.</summary>
    private const int TypoDescenderField = 70;

    /// <summary>The offset of the typographic line gap in the OS/2 table.</summary>
    private const int TypoLineGapField = 72;

    /// <summary>The offset of the Windows ascent in the OS/2 table.</summary>
    private const int WinAscentField = 74;

    /// <summary>The offset of the Windows descent in the OS/2 table.</summary>
    private const int WinDescentField = 76;

    /// <summary>The offset of the strikeout size in the OS/2 table.</summary>
    private const int StrikeoutSizeField = 26;

    /// <summary>The offset of the strikeout position in the OS/2 table.</summary>
    private const int StrikeoutPositionField = 28;

    /// <summary>The offset of the x-height in the OS/2 table.</summary>
    private const int XHeightField = 86;

    /// <summary>The offset of the capital height in the OS/2 table.</summary>
    private const int CapHeightField = 88;

    /// <summary>The length of an OS/2 table that has the x-height and the capital height.</summary>
    private const int Os2VersionTwoLength = 96;

    /// <summary>The offset of the italic angle in the post table.</summary>
    private const int ItalicAngleField = 4;

    /// <summary>The offset of the underline position in the post table.</summary>
    private const int UnderlinePositionField = 8;

    /// <summary>The offset of the underline thickness in the post table.</summary>
    private const int UnderlineThicknessField = 10;

    /// <summary>The length of the post table header.</summary>
    private const int PostHeaderLength = 12;

    /// <summary>The selection flag of italic text.</summary>
    private const int ItalicSelection = 0x0001;

    /// <summary>The selection flag of bold text.</summary>
    private const int BoldSelection = 0x0020;

    /// <summary>The selection flag of regular text.</summary>
    private const int RegularSelection = 0x0040;

    /// <summary>The selection flag of oblique text.</summary>
    private const int ObliqueSelection = 0x0200;

    /// <summary>The mac style flag of bold text.</summary>
    private const int BoldMacStyle = 0x0001;

    /// <summary>The mac style flag of italic text.</summary>
    private const int ItalicMacStyle = 0x0002;

    /// <summary>The value one in 16.16 fixed point.</summary>
    private const double Fixed16One = 65536.0;

    /// <summary>The largest difference that counts as no change.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The lightest weight that is bold.</summary>
    private const int BoldWeight = 600;

    /// <summary>The largest weight class.</summary>
    private const int MaximumWeight = 1000;

    /// <summary>The tags of the font-wide values of the MVAR table, with the table and offset they change.</summary>
    private static readonly (uint Tag, uint Table, int Offset)[] FontValues =
    [
        (0x68617363, Os2Tag, TypoAscenderField),
        (0x68647363, Os2Tag, TypoDescenderField),
        (0x686C6770, Os2Tag, TypoLineGapField),
        (0x68636C61, Os2Tag, WinAscentField),
        (0x68636C64, Os2Tag, WinDescentField),
        (0x78686774, Os2Tag, XHeightField),
        (0x63706874, Os2Tag, CapHeightField),
        (0x73747273, Os2Tag, StrikeoutSizeField),
        (0x7374726F, Os2Tag, StrikeoutPositionField),
        (0x756E6473, PostTag, UnderlineThicknessField),
        (0x756E646F, PostTag, UnderlinePositionField),
        (0x68617363, HheaTag, AscenderField),
        (0x68647363, HheaTag, DescenderField),
        (0x686C6770, HheaTag, LineGapField),
        (0x76617363, VheaTag, AscenderField),
        (0x76647363, VheaTag, DescenderField),
        (0x766C6770, VheaTag, LineGapField),
    ];

    /// <summary>Gets the tables the static font does not keep.</summary>
    private static ReadOnlySpan<uint> DroppedTables =>
    [
        OpenTypeFontVariations.FvarTag,
        OpenTypeFontVariations.AvarTag,
        OpenTypeGlyphVariations.GvarTag,
        OpenTypeVariationMetrics.HvarTag,
        OpenTypeVariationMetrics.VvarTag,
        OpenTypeVariationMetrics.MvarTag,
        CvarTag,
        StatTag,
        DsigTag,
    ];

    /// <summary>Creates the static font of an instance.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the table directory of the face.</param>
    /// <param name="instance">The index of the named instance.</param>
    /// <param name="rounded">Whether to use integer design points for family selection.</param>
    /// <param name="normalized">The normalized coordinates of the instance.</param>
    /// <returns>A standalone font file, or null when the encoded index selects no named instance.</returns>
    /// <exception cref="InvalidDataException">The variation tables are malformed.</exception>
    internal static byte[]? CreateInstanceImage(ReadOnlySpan<byte> font, int directoryOffset, int instance, bool rounded, out double[]? normalized)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(font, directoryOffset);
        var variations = ReadVariations(font, tables);
        if (variations is null || (uint)instance >= (uint)variations.Instances.Length)
        {
            normalized = null;
            return null;
        }

        var user = variations.Instances[instance].Coordinates;
        normalized = variations.Normalize(user);
        return CreateImage(font, directoryOffset, tables, variations, user, normalized, rounded);
    }

    /// <summary>Reads the variation axes of a font.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <returns>The variations, or null for a static font.</returns>
    private static OpenTypeFontVariations? ReadVariations(ReadOnlySpan<byte> font, Dictionary<uint, OpenTypeFontMetrics.TableRange> tables)
    {
        if (!tables.TryGetValue(OpenTypeFontVariations.FvarTag, out var fvar))
        {
            return null;
        }

        var avar = tables.TryGetValue(OpenTypeFontVariations.AvarTag, out var range) ? font.Slice(range.Offset, range.Length) : default;
        return OpenTypeFontVariations.TryRead(font.Slice(fvar.Offset, fvar.Length), avar) ?? throw new InvalidDataException("The fvar table is malformed.");
    }

    /// <summary>Creates the static font of an instance.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the table directory of the face.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="variations">The variations.</param>
    /// <param name="user">The coordinates of the instance in the units of the axes.</param>
    /// <param name="normalized">The normalized coordinates of the instance.</param>
    /// <param name="rounded">Whether to use integer design points for family selection.</param>
    /// <returns>The font file.</returns>
    private static byte[] CreateImage(
        ReadOnlySpan<byte> font,
        int directoryOffset,
        Dictionary<uint, OpenTypeFontMetrics.TableRange> tables,
        OpenTypeFontVariations variations,
        double[] user,
        double[] normalized,
        bool rounded)
    {
        var output = new SortedDictionary<uint, byte[]>();
        foreach (var (tag, range) in tables)
        {
            if (DroppedTables.IndexOf(tag) < 0)
            {
                output[tag] = font.Slice(range.Offset, range.Length).ToArray();
            }
        }

        if (!output.TryGetValue(HeadTag, out var head) || head.Length < HeadLength || !output.TryGetValue(MaxpTag, out var maxp) || maxp.Length < GlyphCountField + WordSize
            || !output.TryGetValue(HheaTag, out var hhea) || hhea.Length < HheaLength || !output.TryGetValue(HmtxTag, out var hmtx))
        {
            throw new InvalidDataException("The font lacks a table that an instance needs.");
        }

        var glyphCount = BinaryPrimitives.ReadUInt16BigEndian(maxp.AsSpan(GlyphCountField));
        var horizontal = ReadHorizontal(hhea, hmtx, glyphCount);
        var glyphs = InstanceOutlines(font, tables, (normalized, rounded), horizontal, glyphCount, head, output);
        var exact = new double[glyphCount * OpenTypeInstanceData.FieldCount];
        Array.Fill(exact, double.NaN);
        ComputeHorizontal(font, tables, normalized, horizontal, glyphs, exact);
        WriteHorizontal(output, hhea, exact);
        PatchFontValues(font, tables, normalized, output);
        PatchControlValues(font, tables, variations.Axes.Length, normalized, output);
        PatchTraits(variations, user, output, head);
        var signature = BinaryPrimitives.ReadUInt32BigEndian(font[directoryOffset..]);
        var flags = ComputeVertical(font, directoryOffset, tables, normalized, output, glyphs, exact);
        AddInstanceData(output, flags | FillBounds(glyphs, exact), exact, glyphs);
        return Assemble(signature, output);
    }

    /// <summary>Adds the private table with the exact values of the instance to the tables of the new font.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="flags">The flags of the values that are present.</param>
    /// <param name="exact">The exact values of each glyph.</param>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    private static void AddInstanceData(SortedDictionary<uint, byte[]> output, uint flags, double[] exact, OpenTypeTrueTypeInstancer? glyphs) =>
        output[OpenTypeInstanceData.Tag] = OpenTypeInstanceData.Write(flags, exact, glyphs?.ExactCoordinates ?? new double[exact.Length / OpenTypeInstanceData.FieldCount][]);

    /// <summary>Reads the advance and left side bearing of each glyph at the default instance.</summary>
    /// <param name="hhea">The hhea table.</param>
    /// <param name="hmtx">The hmtx table.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <returns>The advance and bearing of each glyph.</returns>
    private static (ushort Advance, short Bearing)[] ReadHorizontal(byte[] hhea, byte[] hmtx, int glyphCount)
    {
        var metricCount = Math.Min((int)BinaryPrimitives.ReadUInt16BigEndian(hhea.AsSpan(MetricCountField)), glyphCount);
        if (metricCount == 0 || hmtx.Length < (DWordSize * metricCount) + (WordSize * (glyphCount - metricCount)))
        {
            throw new InvalidDataException("The hmtx table is truncated.");
        }

        var result = new (ushort Advance, short Bearing)[glyphCount];
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            var advance = BinaryPrimitives.ReadUInt16BigEndian(hmtx.AsSpan(DWordSize * Math.Min(glyph, metricCount - 1)));
            var at = glyph < metricCount ? (DWordSize * glyph) + WordSize : (DWordSize * metricCount) + (WordSize * (glyph - metricCount));
            result[glyph] = (advance, BinaryPrimitives.ReadInt16BigEndian(hmtx.AsSpan(at)));
        }

        return result;
    }

    /// <summary>Writes the outlines of the instance when the font has TrueType outlines and glyph variations.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="instanceAxes">The normalized coordinates and point rounding rule.</param>
    /// <param name="horizontal">The advance and bearing of each glyph.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="head">The head table, which is changed.</param>
    /// <param name="output">The tables of the new font.</param>
    /// <returns>The instanced outlines, or null when the font has none.</returns>
    private static OpenTypeTrueTypeInstancer? InstanceOutlines(
        ReadOnlySpan<byte> font,
        Dictionary<uint, OpenTypeFontMetrics.TableRange> tables,
        (double[] Coordinates, bool Rounded) instanceAxes,
        (ushort Advance, short Bearing)[] horizontal,
        int glyphCount,
        byte[] head,
        SortedDictionary<uint, byte[]> output)
    {
        if (!tables.TryGetValue(OpenTypeGlyphVariations.GvarTag, out var gvarRange) || !tables.TryGetValue(GlyfTag, out var glyf) || !tables.TryGetValue(LocaTag, out var loca)
            || OpenTypeGlyphVariations.TryRead(font.Slice(gvarRange.Offset, gvarRange.Length), instanceAxes.Rounded) is not { } variations)
        {
            return null;
        }

        var longLoca = BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(HeadLocationFormatField)) != 0;
        var instance = OpenTypeTrueTypeInstancer.TryCreate(
            font.Slice(glyf.Offset, glyf.Length),
            font.Slice(loca.Offset, loca.Length),
            longLoca,
            glyphCount,
            variations,
            instanceAxes.Coordinates,
            horizontal)
            ?? throw new InvalidDataException("The glyf or loca table is malformed.");
        output[GlyfTag] = instance.Glyf;
        output[LocaTag] = instance.Loca;
        BinaryPrimitives.WriteInt16BigEndian(head.AsSpan(HeadLocationFormatField), 1);
        for (var index = 0; index < instance.FontBounds.Length; index++)
        {
            BinaryPrimitives.WriteInt16BigEndian(head.AsSpan(HeadBoundsField + (WordSize * index)), (short)instance.FontBounds[index]);
        }

        return instance;
    }

    /// <summary>Computes the advance and left side bearing of each glyph at the instance, unrounded, and the rounded values of the 'hmtx' table.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="normalized">The normalized coordinates.</param>
    /// <param name="horizontal">The advance and bearing of each glyph at the default instance.</param>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="exact">The exact values of each glyph; the advance and left side bearing are set.</param>
    private static void ComputeHorizontal(
        ReadOnlySpan<byte> font,
        Dictionary<uint, OpenTypeFontMetrics.TableRange> tables,
        double[] normalized,
        (ushort Advance, short Bearing)[] horizontal,
        OpenTypeTrueTypeInstancer? glyphs,
        double[] exact)
    {
        var hvar = tables.TryGetValue(OpenTypeVariationMetrics.HvarTag, out var range) ? OpenTypeVariationMetrics.TryRead(font.Slice(range.Offset, range.Length), false) : null;
        var scalars = hvar?.GetScalars(normalized) ?? [];
        for (var glyph = 0; glyph < horizontal.Length; glyph++)
        {
            var (advance, bearing) = GetHorizontal(horizontal[glyph], glyph, hvar, scalars, glyphs);
            exact[(glyph * OpenTypeInstanceData.FieldCount) + OpenTypeInstanceData.AdvanceField] = Math.Max(advance, 0);
            exact[(glyph * OpenTypeInstanceData.FieldCount) + OpenTypeInstanceData.LeftBearingField] = bearing;
        }
    }

    /// <summary>Gets the advance and left side bearing of a glyph at the instance.</summary>
    /// <param name="defaults">The advance and bearing of the glyph at the default instance.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="hvar">The HVAR table, or null.</param>
    /// <param name="scalars">The region scalars of the HVAR table.</param>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <returns>The unrounded advance and bearing.</returns>
    private static (double Advance, double Bearing) GetHorizontal(
        (ushort Advance, short Bearing) defaults,
        int glyph,
        OpenTypeVariationMetrics? hvar,
        double[] scalars,
        OpenTypeTrueTypeInstancer? glyphs)
    {
        var advance = (double)defaults.Advance;
        var bearing = (double)defaults.Bearing;
        if (hvar is not null)
        {
            advance += hvar.GetAdvanceDelta(glyph, scalars);
            bearing += hvar.GetBearingDelta(glyph, scalars);
        }
        else if (glyphs is not null)
        {
            advance += glyphs.AdvanceChanges[glyph];
        }

        if (glyphs is not null && hvar?.HasBearingMapping != true && glyphs.ExactBounds[glyph] is { } bounds)
        {
            // The left side bearing is the distance between the first phantom point and the left edge of the outline.
            bearing = bounds[0] - glyphs.OriginX[glyph];
        }

        return (advance, bearing);
    }

    /// <summary>Copies the exact bounding boxes of the glyphs into the exact values.</summary>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="exact">The exact values of each glyph.</param>
    /// <returns>The flag of the bounds when the glyphs have them, otherwise zero.</returns>
    private static uint FillBounds(OpenTypeTrueTypeInstancer? glyphs, double[] exact)
    {
        if (glyphs is null)
        {
            return 0;
        }

        for (var glyph = 0; glyph < glyphs.ExactBounds.Length; glyph++)
        {
            if (glyphs.ExactBounds[glyph] is not { } bounds)
            {
                continue;
            }

            var at = (glyph * OpenTypeInstanceData.FieldCount) + OpenTypeInstanceData.MinimumXField;
            exact[at] = bounds[0];
            exact[at + 1] = bounds[1];
            exact[at + WordSize] = bounds[WordSize];
            exact[at + WordSize + 1] = bounds[WordSize + 1];
        }

        return OpenTypeInstanceData.HasBoundsFlag;
    }

    /// <summary>Writes the hmtx table of the instance with a metric for each glyph, and patches the hhea table.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="hhea">The hhea table.</param>
    /// <param name="exact">The exact values of each glyph; the advance and left side bearing are rounded.</param>
    private static void WriteHorizontal(SortedDictionary<uint, byte[]> output, byte[] hhea, double[] exact)
    {
        var glyphCount = exact.Length / OpenTypeInstanceData.FieldCount;
        var hmtx = new byte[DWordSize * glyphCount];
        var maximum = 0;
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            var at = glyph * OpenTypeInstanceData.FieldCount;
            var advance = Math.Clamp((int)Math.Round(exact[at + OpenTypeInstanceData.AdvanceField], MidpointRounding.AwayFromZero), 0, ushort.MaxValue);
            var bearing = (int)Math.Round(exact[at + OpenTypeInstanceData.LeftBearingField], MidpointRounding.AwayFromZero);
            BinaryPrimitives.WriteUInt16BigEndian(hmtx.AsSpan(DWordSize * glyph), (ushort)advance);
            BinaryPrimitives.WriteInt16BigEndian(hmtx.AsSpan((DWordSize * glyph) + WordSize), (short)Math.Clamp(bearing, short.MinValue, short.MaxValue));
            maximum = Math.Max(maximum, advance);
        }

        output[HmtxTag] = hmtx;
        BinaryPrimitives.WriteUInt16BigEndian(hhea.AsSpan(MetricCountField), (ushort)glyphCount);
        BinaryPrimitives.WriteUInt16BigEndian(hhea.AsSpan(AdvanceMaximumField), (ushort)maximum);
    }

    /// <summary>Applies the font-wide deltas of the MVAR table.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="normalized">The normalized coordinates.</param>
    /// <param name="output">The tables of the new font.</param>
    private static void PatchFontValues(ReadOnlySpan<byte> font, Dictionary<uint, OpenTypeFontMetrics.TableRange> tables, double[] normalized, SortedDictionary<uint, byte[]> output)
    {
        if (!tables.TryGetValue(OpenTypeVariationMetrics.MvarTag, out var range))
        {
            return;
        }

        var deltas = OpenTypeVariationMetrics.ReadFontDeltas(font.Slice(range.Offset, range.Length), normalized);
        foreach (var (tag, table, offset) in FontValues)
        {
            if (deltas.TryGetValue(tag, out var delta) && output.TryGetValue(table, out var bytes) && Math.Abs(delta) > Tolerance)
            {
                AddSigned(bytes, offset, delta, table == Os2Tag && offset is WinAscentField or WinDescentField);
            }
        }
    }

    /// <summary>Applies the 'cvar' table to the 'cvt ' table of the instance, which a hinted rasterizer and a subset of the instance read.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <param name="normalized">The normalized coordinates.</param>
    /// <param name="output">The tables of the new font.</param>
    private static void PatchControlValues(ReadOnlySpan<byte> font, Dictionary<uint, OpenTypeFontMetrics.TableRange> tables, int axisCount, double[] normalized, SortedDictionary<uint, byte[]> output)
    {
        if (!tables.TryGetValue(CvarTag, out var range) || !output.TryGetValue(CvtTag, out var cvt))
        {
            return;
        }

        // A malformed 'cvar' table leaves the control values of the default instance.
        _ = OpenTypeGlyphVariations.TryApplyControlValues(font.Slice(range.Offset, range.Length), axisCount, normalized, cvt);
    }

    /// <summary>Adds a delta to a 16-bit field.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <param name="delta">The delta.</param>
    /// <param name="unsigned">Whether the field is unsigned.</param>
    private static void AddSigned(byte[] table, int offset, double delta, bool unsigned)
    {
        var length = table.Length;
        var isVersionTwoField = offset is XHeightField or CapHeightField;
        if (offset + WordSize > length || (isVersionTwoField && length < Os2VersionTwoLength))
        {
            return;
        }

        if (unsigned)
        {
            var value = BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(offset)) + delta;
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(offset), (ushort)Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero), 0, ushort.MaxValue));
            return;
        }

        var signed = BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(offset)) + delta;
        BinaryPrimitives.WriteInt16BigEndian(table.AsSpan(offset), (short)Math.Clamp((int)Math.Round(signed, MidpointRounding.AwayFromZero), short.MinValue, short.MaxValue));
    }

    /// <summary>Computes the vertical advances, top side bearings and vertical origins of the instance, unrounded, and patches the 'vmtx' table with the rounded values.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="directoryOffset">The offset of the table directory of the face.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="normalized">The normalized coordinates.</param>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="exact">The exact values of each glyph; the vertical values are set.</param>
    /// <returns>The flags of the vertical values, or zero when nothing varies vertically.</returns>
    private static uint ComputeVertical(
        ReadOnlySpan<byte> font,
        int directoryOffset,
        Dictionary<uint, OpenTypeFontMetrics.TableRange> tables,
        double[] normalized,
        SortedDictionary<uint, byte[]> output,
        OpenTypeTrueTypeInstancer? glyphs,
        double[] exact)
    {
        var glyphCount = exact.Length / OpenTypeInstanceData.FieldCount;
        var hasTable = TryReadVertical(output, glyphCount, out var vhea, out _, out var defaultAdvances, out var defaultTops);
        var variations = hasTable ? ReadVvar(font, tables) : null;
        var signature = BinaryPrimitives.ReadUInt32BigEndian(font[directoryOffset..]);
        if ((variations is null && glyphs is null) || (!hasTable && !TryCreateFallback(output, signature, glyphCount, glyphs, out defaultAdvances, out defaultTops)))
        {
            return 0;
        }

        var origins = glyphs is null && hasTable ? OpenTypeVerticalOrigins.Parse(font, directoryOffset) : null;
        var defaults = new VerticalDefaults(defaultAdvances, defaultTops);
        var rounded = FillVertical(glyphs, variations, origins, normalized, defaults, exact);
        if (hasTable)
        {
            WriteVertical(output, vhea, rounded.Advances, rounded.Tops);
        }

        return GetVerticalFlags(origins);
    }

    /// <summary>Gets the flags of the instance data for a computed vertical layout.</summary>
    /// <param name="origins">The vertical origins of the font, or null.</param>
    /// <returns>The flags.</returns>
    private static uint GetVerticalFlags(OpenTypeVerticalOrigins? origins) =>
        origins is null ? OpenTypeInstanceData.HasVerticalFlag : OpenTypeInstanceData.HasVerticalFlag | OpenTypeInstanceData.VerticalOriginFlag;

    /// <summary>Reads the VVAR table of a font.</summary>
    /// <param name="font">The complete font file.</param>
    /// <param name="tables">The table directory.</param>
    /// <returns>The table, or null when the font has none or it is unreadable.</returns>
    private static OpenTypeVariationMetrics? ReadVvar(ReadOnlySpan<byte> font, Dictionary<uint, OpenTypeFontMetrics.TableRange> tables) =>
        tables.TryGetValue(OpenTypeVariationMetrics.VvarTag, out var range) ? OpenTypeVariationMetrics.TryRead(font.Slice(range.Offset, range.Length), true) : null;

    /// <summary>Computes the vertical values of every glyph.</summary>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="variations">The 'VVAR' table, or null.</param>
    /// <param name="origins">The 'VORG' table, or null.</param>
    /// <param name="normalized">The normalized coordinates.</param>
    /// <param name="defaults">The advance heights and top side bearings of the default instance.</param>
    /// <param name="exact">The exact values of each glyph; the vertical values are set.</param>
    /// <returns>The rounded advance heights and top side bearings.</returns>
    private static VerticalDefaults FillVertical(
        OpenTypeTrueTypeInstancer? glyphs,
        OpenTypeVariationMetrics? variations,
        OpenTypeVerticalOrigins? origins,
        double[] normalized,
        VerticalDefaults defaults,
        double[] exact)
    {
        var glyphCount = defaults.Advances.Length;
        var scalars = variations?.GetScalars(normalized) ?? [];
        var advances = new double[glyphCount];
        var tops = new double[glyphCount];
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            var at = glyph * OpenTypeInstanceData.FieldCount;
            var change = variations is not null ? variations.GetAdvanceDelta(glyph, scalars) : glyphs!.HeightChanges[glyph];
            var advance = Math.Max(defaults.Advances[glyph] + change, 0);
            var bearingDelta = variations?.GetBearingDelta(glyph, scalars) ?? 0;
            exact[at + OpenTypeInstanceData.AdvanceHeightField] = advance;
            advances[glyph] = Math.Round(advance, MidpointRounding.AwayFromZero);
            if (origins is not null)
            {
                var originDelta = variations is not null && variations.HasVerticalOriginMapping ? variations.GetVerticalOriginDelta(glyph, scalars) : 0;
                exact[at + OpenTypeInstanceData.OriginField] = origins.GetOrigin((ushort)glyph) + originDelta;
                tops[glyph] = Math.Round(defaults.Tops[glyph] + bearingDelta, MidpointRounding.AwayFromZero);
                continue;
            }

            var top = GetTopBearing(glyphs, glyph, defaults.Tops[glyph], variations, bearingDelta);
            exact[at + OpenTypeInstanceData.TopBearingField] = top;
            tops[glyph] = Math.Round(top, MidpointRounding.AwayFromZero);
        }

        return new(advances, tops);
    }

    /// <summary>Gets the top side bearing of a glyph that has no vertical origin table.</summary>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="defaultTop">The top side bearing at the default instance.</param>
    /// <param name="variations">The 'VVAR' table, or null.</param>
    /// <param name="bearingDelta">The change of the top side bearing that 'VVAR' gives.</param>
    /// <returns>The bearing in design units.</returns>
    private static double GetTopBearing(OpenTypeTrueTypeInstancer? glyphs, int glyph, double defaultTop, OpenTypeVariationMetrics? variations, double bearingDelta)
    {
        if (variations is not null && variations.HasBearingMapping)
        {
            return defaultTop + bearingDelta;
        }

        if (glyphs is null)
        {
            return defaultTop;
        }

        // The vertical origin moves with the third phantom point; the top bearing is its distance from the top of the outline.
        var maximum = glyphs.ExactBounds[glyph] is { } bounds ? bounds[WordSize + 1] : 0;
        return defaultTop + glyphs.OriginChanges[glyph] + glyphs.DefaultMaximumY[glyph] - maximum;
    }

    /// <summary>Reads the vertical advances and top side bearings of the default instance from the 'vhea' and 'vmtx' tables.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="vhea">The 'vhea' table.</param>
    /// <param name="vmtx">The 'vmtx' table.</param>
    /// <param name="advances">The advance height of each glyph.</param>
    /// <param name="tops">The top side bearing of each glyph.</param>
    /// <returns>Whether the font has complete vertical metrics.</returns>
    private static bool TryReadVertical(SortedDictionary<uint, byte[]> output, int glyphCount, out byte[] vhea, out byte[] vmtx, out double[] advances, out double[] tops)
    {
        advances = [];
        tops = [];
        vmtx = [];
        if (!output.TryGetValue(VheaTag, out var header) || header.Length < HheaLength || !output.TryGetValue(VmtxTag, out var metrics))
        {
            vhea = [];
            return false;
        }

        vhea = header;
        var metricCount = Math.Min((int)BinaryPrimitives.ReadUInt16BigEndian(vhea.AsSpan(MetricCountField)), glyphCount);
        if (metricCount == 0 || metrics.Length < (DWordSize * metricCount) + (WordSize * (glyphCount - metricCount)))
        {
            return false;
        }

        vmtx = metrics;
        advances = new double[glyphCount];
        tops = new double[glyphCount];
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            advances[glyph] = BinaryPrimitives.ReadUInt16BigEndian(vmtx.AsSpan(DWordSize * Math.Min(glyph, metricCount - 1)));
            var at = glyph < metricCount ? (DWordSize * glyph) + WordSize : (DWordSize * metricCount) + (WordSize * (glyph - metricCount));
            tops[glyph] = BinaryPrimitives.ReadInt16BigEndian(vmtx.AsSpan(at));
        }

        return true;
    }

    /// <summary>Synthesizes the vertical metrics of a font without 'vmtx' table the way WPF does, from the ascent and descent.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="signature">The SFNT version of the font.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="glyphs">The instanced outlines, or null.</param>
    /// <param name="advances">The advance height of each glyph.</param>
    /// <param name="tops">The top side bearing of each glyph at the default instance.</param>
    /// <returns>Whether the metrics could be synthesized.</returns>
    private static bool TryCreateFallback(SortedDictionary<uint, byte[]> output, uint signature, int glyphCount, OpenTypeTrueTypeInstancer? glyphs, out double[] advances, out double[] tops)
    {
        advances = [];
        tops = [];
        if (glyphs is null)
        {
            return false;
        }

        OpenTypeFontVerticalFallback fallback;
        try
        {
            fallback = OpenTypeFontVerticalFallback.Parse(Assemble(signature, output));
        }
        catch (InvalidDataException)
        {
            return false;
        }

        advances = new double[glyphCount];
        tops = new double[glyphCount];
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            advances[glyph] = fallback.Ascent + fallback.Descent;
            tops[glyph] = fallback.Ascent - glyphs.DefaultMaximumY[glyph];
        }

        return true;
    }

    /// <summary>Writes the 'vmtx' table of the instance with a metric for each glyph, and patches the 'vhea' table.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="vhea">The 'vhea' table.</param>
    /// <param name="advances">The rounded advance heights.</param>
    /// <param name="tops">The rounded top side bearings.</param>
    private static void WriteVertical(SortedDictionary<uint, byte[]> output, byte[] vhea, double[] advances, double[] tops)
    {
        var result = new byte[DWordSize * advances.Length];
        for (var glyph = 0; glyph < advances.Length; glyph++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(DWordSize * glyph), (ushort)Math.Clamp(advances[glyph], 0, ushort.MaxValue));
            BinaryPrimitives.WriteInt16BigEndian(result.AsSpan((DWordSize * glyph) + WordSize), (short)Math.Clamp(tops[glyph], short.MinValue, short.MaxValue));
        }

        output[VmtxTag] = result;
        BinaryPrimitives.WriteUInt16BigEndian(vhea.AsSpan(MetricCountField), (ushort)advances.Length);
    }

    /// <summary>Changes the weight, width and style fields to the values of the instance.</summary>
    /// <param name="variations">The variations.</param>
    /// <param name="user">The coordinates of the instance in the units of the axes.</param>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="head">The head table.</param>
    private static void PatchTraits(OpenTypeFontVariations variations, double[] user, SortedDictionary<uint, byte[]> output, byte[] head)
    {
        var traits = CreateTraits(variations, user);
        PatchMacStyle(head, traits);
        PatchItalicAngle(output, traits);
        if (!output.TryGetValue(Os2Tag, out var os2) || os2.Length <= SelectionField + WordSize)
        {
            return;
        }

        PatchOs2Traits(os2, traits);
    }

    /// <summary>Derives the traits of an instance from its coordinates on the weight, width, italic and slant axes.</summary>
    /// <param name="variations">The variations.</param>
    /// <param name="user">The coordinates of the instance in the units of the axes.</param>
    /// <returns>The traits.</returns>
    private static InstanceTraits CreateTraits(OpenTypeFontVariations variations, double[] user)
    {
        var weight = variations.FindAxis(OpenTypeFontVariations.WeightAxis);
        var width = variations.FindAxis(OpenTypeFontVariations.WidthAxis);
        var slant = variations.FindAxis(OpenTypeFontVariations.SlantAxis);
        var italic = variations.FindAxis(OpenTypeFontVariations.ItalicAxis);
        return new(
            weight >= 0 ? user[weight] : -1,
            width >= 0 ? user[width] : -1,
            italic >= 0 && user[italic] >= 1,
            slant >= 0 && Math.Abs(user[slant]) > Tolerance,
            italic >= 0 || slant >= 0,
            slant >= 0 ? user[slant] : null);
    }

    /// <summary>Changes the italic angle of the post table to the slant of the instance.</summary>
    /// <param name="output">The tables of the new font.</param>
    /// <param name="traits">The traits of the instance.</param>
    private static void PatchItalicAngle(SortedDictionary<uint, byte[]> output, in InstanceTraits traits)
    {
        if (traits.Slant is not { } slant || !output.TryGetValue(PostTag, out var post) || post.Length < PostHeaderLength)
        {
            return;
        }

        BinaryPrimitives.WriteInt32BigEndian(post.AsSpan(ItalicAngleField), (int)Math.Round(slant * Fixed16One, MidpointRounding.AwayFromZero));
    }

    /// <summary>Changes the bold and italic bits of the mac style field.</summary>
    /// <param name="head">The head table.</param>
    /// <param name="traits">The traits of the instance.</param>
    private static void PatchMacStyle(byte[] head, in InstanceTraits traits)
    {
        var macStyle = (int)BinaryPrimitives.ReadUInt16BigEndian(head.AsSpan(HeadMacStyleField));
        macStyle = traits.Weight >= 0 ? SetFlag(macStyle, BoldMacStyle, traits.Weight >= BoldWeight) : macStyle;
        macStyle = traits.HasStyleAxis ? SetFlag(macStyle, ItalicMacStyle, traits.IsItalic || traits.IsOblique) : macStyle;
        BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(HeadMacStyleField), (ushort)macStyle);
    }

    /// <summary>Changes the weight class, the width class and the selection flags of an OS/2 table.</summary>
    /// <param name="os2">The OS/2 table.</param>
    /// <param name="traits">The traits of the instance.</param>
    private static void PatchOs2Traits(byte[] os2, in InstanceTraits traits)
    {
        var selection = (int)BinaryPrimitives.ReadUInt16BigEndian(os2.AsSpan(SelectionField));
        if (traits.Weight >= 0)
        {
            var rounded = Math.Clamp((int)Math.Round(traits.Weight, MidpointRounding.AwayFromZero), 1, MaximumWeight);
            BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(WeightClassField), (ushort)rounded);
            selection = SetFlag(selection, BoldSelection, rounded >= BoldWeight);
        }

        if (traits.Width >= 0)
        {
            BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(WidthClassField), (ushort)OpenTypeFontVariations.GetWidthClass(traits.Width));
        }

        if (traits.HasStyleAxis)
        {
            selection = SetFlag(selection, ItalicSelection, traits.IsItalic);
            selection = SetFlag(selection, ObliqueSelection, traits.IsOblique && !traits.IsItalic);
        }

        selection = SetFlag(selection, RegularSelection, (selection & (ItalicSelection | BoldSelection | ObliqueSelection)) == 0);
        BinaryPrimitives.WriteUInt16BigEndian(os2.AsSpan(SelectionField), (ushort)selection);
    }

    /// <summary>Sets or clears a flag.</summary>
    /// <param name="value">The flags.</param>
    /// <param name="flag">The flag.</param>
    /// <param name="on">Whether the flag is set.</param>
    /// <returns>The changed flags.</returns>
    private static int SetFlag(int value, int flag, bool on) => on ? value | flag : value & ~flag;

    /// <summary>Writes the tables as a font file.</summary>
    /// <param name="signature">The SFNT version of the font.</param>
    /// <param name="tables">The tables by tag.</param>
    /// <returns>The font file.</returns>
    private static byte[] Assemble(uint signature, SortedDictionary<uint, byte[]> tables)
    {
        var size = HeaderSize + (EntrySize * tables.Count);
        foreach (var table in tables.Values)
        {
            size += (table.Length + FourByteMask) & ~FourByteMask;
        }

        var image = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(image, signature);
        BinaryPrimitives.WriteUInt16BigEndian(image.AsSpan(TableCountField), (ushort)tables.Count);
        var entry = HeaderSize;
        var position = HeaderSize + (EntrySize * tables.Count);
        foreach (var (tag, table) in tables)
        {
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry), tag);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + TableOffsetField), (uint)position);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + TableLengthField), (uint)table.Length);
            table.CopyTo(image, position);
            entry += EntrySize;
            position += (table.Length + FourByteMask) & ~FourByteMask;
        }

        return image;
    }

    /// <summary>The traits an instance changes in the font tables.</summary>
    /// <param name="Weight">The weight, or a negative number when the font has no weight axis.</param>
    /// <param name="Width">The width in percent of normal, or a negative number when the font has no width axis.</param>
    /// <param name="IsItalic">Whether the instance is italic.</param>
    /// <param name="IsOblique">Whether the instance is slanted.</param>
    /// <param name="HasStyleAxis">Whether the font has an italic or slant axis.</param>
    /// <param name="Slant">The slant angle in degrees, or null when the font has no slant axis.</param>
    private readonly record struct InstanceTraits(double Weight, double Width, bool IsItalic, bool IsOblique, bool HasStyleAxis, double? Slant);

    /// <summary>The advance heights and top side bearings of the glyphs.</summary>
    /// <param name="Advances">The advance height of each glyph.</param>
    /// <param name="Tops">The top side bearing of each glyph.</param>
    private readonly record struct VerticalDefaults(double[] Advances, double[] Tops);
}
