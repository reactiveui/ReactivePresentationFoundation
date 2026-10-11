// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds self-authored checksum-correct TrueType fixtures for native outline observations.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The font design scale.</summary>
    internal const int UnitsPerEm = 1000;

    /// <summary>The complete fixture glyph count.</summary>
    internal const int GlyphCount = 7;

    /// <summary>The SFNT table directory record size.</summary>
    private const int DirectoryRecordSize = 16;

    /// <summary>The SFNT offset-table length.</summary>
    private const int DirectoryHeaderSize = 12;

    /// <summary>The table alignment mask.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The head table length.</summary>
    private const int HeadSize = 54;

    /// <summary>The horizontal header length.</summary>
    private const int HheaSize = 36;

    /// <summary>The TrueType maximum-profile length.</summary>
    private const int MaxpSize = 32;

    /// <summary>The OS/2 version-4 table length.</summary>
    private const int Os2Size = 96;

    /// <summary>The common post header length.</summary>
    private const int PostSize = 32;

    /// <summary>The name-table header size.</summary>
    private const int NameHeaderSize = 6;

    /// <summary>The name-record byte length.</summary>
    private const int NameRecordSize = 12;

    /// <summary>The byte length of a word.</summary>
    private const int WordSize = 2;

    /// <summary>The byte length of a double word.</summary>
    private const int DoubleWordSize = 4;

    /// <summary>The fixture baseline ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The fixture baseline descent.</summary>
    private const int Descent = -200;

    /// <summary>The ordinary glyph advance.</summary>
    private const int Advance = 600;

    /// <summary>Builds a complete standalone font with controlled simple/composite outline cases.</summary>
    /// <param name="unitsPerEm">The independent design scale.</param>
    /// <param name="horizontalOffset">The simple polygon x translation.</param>
    /// <param name="verticalOffset">The simple polygon y translation.</param>
    /// <param name="bearing">The simple polygon's independent side bearing.</param>
    /// <param name="accumulatedPointCount">An optional stress glyph with repeated minimum signed-word deltas and deliberately narrow declared bounds.</param>
    /// <param name="polygonVariant">The optional zero-header, singleton, pair or two-contour fixture variant.</param>
    /// <param name="curve">Optional independent naming and glyph-two contour data.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] Create(
        int unitsPerEm = UnitsPerEm,
        int horizontalOffset = 0,
        int verticalOffset = 0,
        int bearing = 0x78,
        int accumulatedPointCount = 0,
        int polygonVariant = 0,
        CurveFixture? curve = null)
    {
        curve ??= new(string.Empty, null, null);
        var curvePoints = curve.Points;
        var curveEnds = curve.Ends;
        byte[][] glyphs =
        [
            [],
            accumulatedPointCount == 0
                ? Simple([new(0x32 + horizontalOffset, verticalOffset, true), new(0x1C2 + horizontalOffset, verticalOffset, true), new(0x32 + horizontalOffset, 0x258 + verticalOffset, true)])
                : AccumulatedCoordinates(accumulatedPointCount),
            Simple([new(0x32, 0, true), new(0xFB, 0x1F5, false), new(0x1C3, 0, true)]),
            Composite(0x080B, true),
            Composite(0x080F, true),
            [],
            Composite(0x0203, false),
        ];
        if (polygonVariant != 0)
        {
            glyphs[1] = PolygonVariant(polygonVariant);
        }

        if (curvePoints is not null)
        {
            glyphs[0x02] = Simple(curvePoints, curveEnds);
        }

        if (curve.PolygonPoints is not null)
        {
            glyphs[1] = Simple(curve.PolygonPoints, narrowBounds: curve.NarrowPolygonBounds);
        }

        var (glyf, loca) = GlyphTables(glyphs);
        var tables = new Dictionary<uint, byte[]>
        {
            [0x68656164] = Head(unitsPerEm, horizontalOffset, verticalOffset, curvePoints),
            [0x68686561] = Hhea(),
            [0x6D617870] = CurveProfile(polygonVariant == 0x04, curve),
            [0x686D7478] = Hmtx(bearing),
            [0x636D6170] = Cmap(),
            [0x6E616D65] = Names(curve.Identity),
            [0x4F532F32] = Os2(),
            [0x706F7374] = Post(),
            [0x676C7966] = glyf,
            [0x6C6F6361] = loca,
        };
        return Wrap(tables);
    }

    /// <summary>Computes the profile for optional independent curve data.</summary>
    /// <param name="multipleContours">Whether the polygon has two contours.</param>
    /// <param name="curve">The optional curve payload and native identity.</param>
    /// <returns>The complete maximum profile.</returns>
    private static byte[] CurveProfile(bool multipleContours, CurveFixture curve) => Maxp(multipleContours, curve.Points?.Length ?? 0x03, curve.Ends?.Length ?? 1);

    /// <summary>Creates the required font header without checksum adjustment.</summary>
    /// <param name="unitsPerEm">The independent design scale.</param>
    /// <param name="horizontalOffset">The simple polygon x translation.</param>
    /// <param name="verticalOffset">The simple polygon y translation.</param>
    /// <param name="curvePoints">Optional glyph-two points covered by the global bounds.</param>
    /// <returns>The head bytes.</returns>
    private static byte[] Head(int unitsPerEm, int horizontalOffset, int verticalOffset, FontPoint[]? curvePoints)
    {
        var bytes = new byte[HeadSize];
        U32(bytes, 0, 0x00010000);
        U32(bytes, 0x04, 0x00010000);
        U32(bytes, 0x0C, 0x5F0F3CF5);
        U16(bytes, 0x12, unitsPerEm);
        U16(bytes, 0x24, Math.Min(0, 0x32 + horizontalOffset));
        U16(bytes, 0x26, Math.Min(0, verticalOffset));
        U16(bytes, 0x28, Math.Max(0x1C3, 0x1C2 + horizontalOffset));
        U16(bytes, 0x2A, Math.Max(Advance, Advance + verticalOffset));
        if (curvePoints is not null)
        {
            foreach (var point in curvePoints)
            {
                U16(bytes, 0x24, Math.Min(BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(0x24)), point.X));
                U16(bytes, 0x26, Math.Min(BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(0x26)), point.Y));
                U16(bytes, 0x28, Math.Max(BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(0x28)), point.X));
                U16(bytes, 0x2A, Math.Max(BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(0x2A)), point.Y));
            }
        }

        U16(bytes, 0x2E, 0x08);
        U16(bytes, 0x30, 0x02);
        U16(bytes, 0x32, 1);
        return bytes;
    }

    /// <summary>Creates complete horizontal layout metrics.</summary>
    /// <returns>The hhea bytes.</returns>
    private static byte[] Hhea()
    {
        var bytes = new byte[HheaSize];
        U32(bytes, 0, 0x00010000);
        U16(bytes, 0x04, Ascent);
        U16(bytes, 0x06, Descent);
        U16(bytes, 0x0A, Advance);
        U16(bytes, 0x0E, 0x50);
        U16(bytes, 0x10, 0x208);
        U16(bytes, 0x12, 1);
        U16(bytes, 0x22, GlyphCount);
        return bytes;
    }

    /// <summary>Creates maximum-profile fields sufficient for all fixture outlines.</summary>
    /// <param name="multipleContours">Whether the polygon has two contours.</param>
    /// <param name="curvePointCount">The independent curve point count.</param>
    /// <param name="curveContourCount">The independent curve contour count.</param>
    /// <returns>The maxp bytes.</returns>
    private static byte[] Maxp(bool multipleContours, int curvePointCount, int curveContourCount)
    {
        var bytes = new byte[MaxpSize];
        U32(bytes, 0, 0x00010000);
        U16(bytes, 0x04, GlyphCount);
        U16(bytes, 0x06, Math.Max(multipleContours ? 0x06 : 0x03, curvePointCount));
        U16(bytes, 0x08, Math.Max(multipleContours ? 0x02 : 1, curveContourCount));
        U16(bytes, 0x0A, multipleContours ? 0x06 : 0x03);
        U16(bytes, 0x0C, multipleContours ? 0x02 : 1);
        U16(bytes, 0x0E, 0x02);
        U16(bytes, 0x1C, 1);
        U16(bytes, 0x1E, 1);
        return bytes;
    }

    /// <summary>Creates a deliberate glyph-one xMin/LSB mismatch and a metric-inheritance case.</summary>
    /// <param name="bearing">The polygon's independent side bearing.</param>
    /// <returns>The hmtx bytes.</returns>
    private static byte[] Hmtx(int bearing)
    {
        int[] bearings = [0, bearing, 0x32, 0x19, 0x19, 0, 0x32];
        var bytes = new byte[GlyphCount * DoubleWordSize];
        for (var i = 0; i < GlyphCount; i++)
        {
            U16(bytes, i * DoubleWordSize, i == 0x05 ? 0x12C : Advance);
            U16(bytes, (i * DoubleWordSize) + WordSize, bearings[i]);
        }

        return bytes;
    }

    /// <summary>Creates ASCII mappings using independently declared individual format-4 segments.</summary>
    /// <returns>The cmap bytes.</returns>
    private static byte[] Cmap()
    {
        ushort[] codes = [0x20, 0x41, 0x42, 0x43, 0x44, 0x45, 0xFFFF];
        ushort[] glyphs = [0x05, 1, 0x02, 0x03, 0x04, 0x06, 0];
        var subtable = new byte[0x10 + (0x08 * codes.Length)];
        U16(subtable, 0, 0x04);
        U16(subtable, 0x02, subtable.Length);
        U16(subtable, 0x06, WordSize * codes.Length);
        U16(subtable, 0x08, 0x08);
        U16(subtable, 0x0A, 0x02);
        U16(subtable, 0x0C, 0x06);
        for (var i = 0; i < codes.Length; i++)
        {
            U16(subtable, 0x0E + (WordSize * i), codes[i]);
            U16(subtable, 0x10 + (WordSize * codes.Length) + (WordSize * i), codes[i]);
            U16(subtable, 0x10 + (DoubleWordSize * codes.Length) + (WordSize * i), glyphs[i] - codes[i]);
        }

        var bytes = new byte[DirectoryHeaderSize + subtable.Length];
        U16(bytes, 0x02, 1);
        U16(bytes, 0x04, 0x03);
        U16(bytes, 0x06, 1);
        U32(bytes, 0x08, DirectoryHeaderSize);
        subtable.CopyTo(bytes, DirectoryHeaderSize);
        return bytes;
    }

    /// <summary>Creates Unicode Windows naming records without any third-party font content.</summary>
    /// <param name="identity">The optional native font-cache identity suffix.</param>
    /// <returns>The name bytes.</returns>
    private static byte[] Names(string identity)
    {
        (int Id, string Text)[] entries =
        [
            (1, $"RPF Controlled Outline{identity}"),
            (0x02, "Regular"),
            (0x03, $"RPF Controlled Outline 1.000{identity}"),
            (0x04, $"RPF Controlled Outline Regular{identity}"),
            (0x05, "Version 1.000"),
            (0x06, $"RpfControlledOutline{identity}"),
            (0x10, $"RPF Controlled Outline{identity}"),
            (0x11, "Regular"),
        ];
        var storageStart = NameHeaderSize + (NameRecordSize * entries.Length);
        using var storage = new MemoryStream();
        var header = new byte[storageStart];
        U16(header, 0x02, entries.Length);
        U16(header, 0x04, storageStart);
        for (var i = 0; i < entries.Length; i++)
        {
            var text = Encoding.BigEndianUnicode.GetBytes(entries[i].Text);
            var record = NameHeaderSize + (NameRecordSize * i);
            U16(header, record, 0x03);
            U16(header, record + WordSize, 1);
            U16(header, record + 0x04, 0x0409);
            U16(header, record + 0x06, entries[i].Id);
            U16(header, record + 0x08, text.Length);
            U16(header, record + 0x0A, checked((int)storage.Length));
            storage.Write(text);
        }

        return [.. header, .. storage.ToArray()];
    }

    /// <summary>Creates OS/2 version-4 classification and global metric fields.</summary>
    /// <returns>The OS/2 bytes.</returns>
    private static byte[] Os2()
    {
        var bytes = new byte[Os2Size];
        U16(bytes, 0, 0x04);
        U16(bytes, 0x02, Advance);
        U16(bytes, 0x04, 0x190);
        U16(bytes, 0x06, 0x05);
        U16(bytes, 0x1A, 0x32);
        U16(bytes, 0x1C, 0x12C);
        U32(bytes, 0x2A, 1);
        U32(bytes, 0x3A, 0x52504630);
        U16(bytes, 0x3E, 0x0040);
        U16(bytes, 0x40, 0x20);
        U16(bytes, 0x42, 0x45);
        U16(bytes, 0x44, Ascent);
        U16(bytes, 0x46, Descent);
        U16(bytes, 0x4A, Ascent);
        U16(bytes, 0x4C, -Descent);
        U32(bytes, 0x4E, 1);
        U16(bytes, 0x56, 0x1F4);
        U16(bytes, 0x58, 0x2BC);
        U16(bytes, 0x5C, 0x20);
        U16(bytes, 0x5E, 1);
        return bytes;
    }

    /// <summary>Creates a version-3 post header with no glyph-name payload.</summary>
    /// <returns>The post bytes.</returns>
    private static byte[] Post()
    {
        var bytes = new byte[PostSize];
        U32(bytes, 0, 0x00030000);
        U16(bytes, 0x08, -0x64);
        U16(bytes, 0x0A, 0x32);
        return bytes;
    }

    /// <summary>Creates one simple contour using full signed-word coordinate deltas.</summary>
    /// <param name="points">The self-authored points.</param>
    /// <param name="ends">Optional independently specified contour endpoints.</param>
    /// <param name="narrowBounds">Whether to retain deliberately inconsistent zero bounds for raw-reader range stress.</param>
    /// <returns>The glyph bytes.</returns>
    private static byte[] Simple(FontPoint[] points, ushort[]? ends = null, bool narrowBounds = false)
    {
        ends ??= [checked((ushort)(points.Length - 1))];
        using var bytes = new MemoryStream();
        WriteWord(bytes, ends.Length);
        var xmin = points[0].X;
        var ymin = points[0].Y;
        var xmax = xmin;
        var ymax = ymin;
        foreach (var point in points)
        {
            xmin = Math.Min(xmin, point.X);
            ymin = Math.Min(ymin, point.Y);
            xmax = Math.Max(xmax, point.X);
            ymax = Math.Max(ymax, point.Y);
        }

        if (narrowBounds)
        {
            xmin = 0;
            ymin = 0;
            xmax = 0;
            ymax = 0;
        }

        WriteWord(bytes, xmin);
        WriteWord(bytes, ymin);
        WriteWord(bytes, xmax);
        WriteWord(bytes, ymax);
        foreach (var end in ends)
        {
            WriteWord(bytes, end);
        }

        WriteWord(bytes, 0);
        foreach (var point in points)
        {
            bytes.WriteByte(point.OnCurve ? (byte)1 : (byte)0);
        }

        var previous = 0;
        foreach (var point in points)
        {
            WriteWord(bytes, point.X - previous);
            previous = point.X;
        }

        previous = 0;
        foreach (var point in points)
        {
            WriteWord(bytes, point.Y - previous);
            previous = point.Y;
        }

        return bytes.ToArray();
    }

    /// <summary>Builds independently specified contour edge cases.</summary>
    /// <param name="variant">The fixture variant identifier.</param>
    /// <returns>The raw glyph bytes.</returns>
    private static byte[] PolygonVariant(int variant) => variant switch
    {
        1 => Convert.FromHexString("00000000000000000000"),
        0x02 => Simple([new(0x32, 0x258, true)]),
        0x03 => Simple([new(0x32, 0, true), new(0x1C2, 0x258, true)]),
        0x04 => Simple(
            [new(0x32, 0, true), new(0x1C2, 0, true), new(0x32, 0x258, true), new(0x64, 0x64, true), new(0x64, 0xC8, true), new(0xC8, 0x64, true)],
            [0x02, 0x05]),
        _ => throw new ArgumentOutOfRangeException(nameof(variant)),
    };

    /// <summary>Creates a controlled scale/rounding or metric-inheritance component.</summary>
    /// <param name="flags">The component flags.</param>
    /// <param name="scaled">Whether this fixture carries a half-scale payload.</param>
    /// <returns>The complete composite glyph.</returns>
    private static byte[] Composite(ushort flags, bool scaled)
    {
        using var bytes = new MemoryStream();
        bytes.Write(Convert.FromHexString(scaled ? "FFFF0019000100E2012E" : "FFFF0032000001C20258"));
        WriteWord(bytes, flags);
        WriteWord(bytes, 1);
        WriteWord(bytes, scaled ? 1 : 0);
        WriteWord(bytes, scaled ? 0x03 : 0);
        if (scaled)
        {
            WriteWord(bytes, 0x2000);
        }

        return bytes.ToArray();
    }

    /// <summary>Creates raw-reader stress data at accumulated integer boundaries, not a native-valid font outline.</summary>
    /// <param name="pointCount">The number of minimum-word-delta points.</param>
    /// <returns>The deliberately inconsistent-bounds stress glyph.</returns>
    private static byte[] AccumulatedCoordinates(int pointCount)
    {
        using var bytes = new MemoryStream();
        bytes.Write(Convert.FromHexString("00010000000000000000"));
        WriteWord(bytes, pointCount - 1);
        WriteWord(bytes, 0);
        for (var index = 0; index < pointCount; index++)
        {
            bytes.WriteByte(1);
        }

        for (var index = 0; index < pointCount * WordSize; index++)
        {
            WriteWord(bytes, short.MinValue);
        }

        return bytes.ToArray();
    }

    /// <summary>Creates word-aligned glyph bodies and their complete long location array.</summary>
    /// <param name="glyphs">The complete glyph bodies.</param>
    /// <returns>The glyf and loca bytes.</returns>
    private static (byte[] Glyf, byte[] Loca) GlyphTables(byte[][] glyphs)
    {
        using var glyf = new MemoryStream();
        var loca = new byte[(glyphs.Length + 1) * DoubleWordSize];
        for (var i = 0; i < glyphs.Length; i++)
        {
            U32(loca, i * DoubleWordSize, checked((uint)glyf.Length));
            glyf.Write(glyphs[i]);
            if ((glyf.Length & 1) != 0)
            {
                glyf.WriteByte(0);
            }
        }

        U32(loca, glyphs.Length * DoubleWordSize, checked((uint)glyf.Length));
        return (glyf.ToArray(), loca);
    }

    /// <summary>Builds a sorted directory, all table checksums and the whole-font checksum adjustment.</summary>
    /// <param name="tables">The exclusively owned source tables.</param>
    /// <returns>The final standalone SFNT.</returns>
    private static byte[] Wrap(Dictionary<uint, byte[]> tables)
    {
        var ordered = new List<KeyValuePair<uint, byte[]>>(tables);
        ordered.Sort(static (left, right) => left.Key.CompareTo(right.Key));
        var size = DirectoryHeaderSize + (DirectoryRecordSize * ordered.Count);
        foreach (var table in ordered)
        {
            size = Align(size) + table.Value.Length;
        }

        var bytes = new byte[Align(size)];
        var selector = System.Numerics.BitOperations.Log2((uint)ordered.Count);
        var searchRange = DirectoryRecordSize * (1 << selector);
        U32(bytes, 0, 0x00010000);
        U16(bytes, 0x04, ordered.Count);
        U16(bytes, 0x06, searchRange);
        U16(bytes, 0x08, selector);
        U16(bytes, 0x0A, (ordered.Count * DirectoryRecordSize) - searchRange);
        var offset = DirectoryHeaderSize + (DirectoryRecordSize * ordered.Count);
        var headOffset = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            offset = Align(offset);
            var table = ordered[i];
            var record = DirectoryHeaderSize + (DirectoryRecordSize * i);
            U32(bytes, record, table.Key);
            U32(bytes, record + 0x04, Checksum(table.Value));
            U32(bytes, record + 0x08, (uint)offset);
            U32(bytes, record + 0x0C, (uint)table.Value.Length);
            table.Value.CopyTo(bytes, offset);
            if (table.Key == 0x68656164)
            {
                headOffset = offset;
            }

            offset += table.Value.Length;
        }

        U32(bytes, headOffset + 0x08, unchecked(0xB1B0AFBA - Checksum(bytes)));
        return bytes;
    }

    /// <summary>Computes the SFNT big-endian checksum with implicit zero padding.</summary>
    /// <param name="bytes">The complete unpadded table or padded font.</param>
    /// <returns>The wrapping 32-bit sum.</returns>
    private static uint Checksum(ReadOnlySpan<byte> bytes)
    {
        uint sum = 0;
        for (var i = 0; i < bytes.Length; i += DoubleWordSize)
        {
            uint word = 0;
            for (var j = 0; j < DoubleWordSize; j++)
            {
                word = (word << 0x08) | (i + j < bytes.Length ? bytes[i + j] : 0U);
            }

            sum = unchecked(sum + word);
        }

        return sum;
    }

    /// <summary>Rounds a byte offset to SFNT alignment.</summary>
    /// <param name="offset">The unaligned offset.</param>
    /// <returns>The aligned offset.</returns>
    private static int Align(int offset) => (offset + AlignmentMask) & ~AlignmentMask;

    /// <summary>Writes one raw signed or unsigned fixture word.</summary>
    /// <param name="bytes">The destination table.</param>
    /// <param name="offset">The field offset.</param>
    /// <param name="value">The raw field value.</param>
    private static void U16(Span<byte> bytes, int offset, int value) => BinaryPrimitives.WriteUInt16BigEndian(bytes[offset..], unchecked((ushort)value));

    /// <summary>Writes one unsigned fixture double word.</summary>
    /// <param name="bytes">The destination table.</param>
    /// <param name="offset">The field offset.</param>
    /// <param name="value">The raw field value.</param>
    private static void U32(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(bytes[offset..], value);

    /// <summary>Appends one signed or unsigned fixture word.</summary>
    /// <param name="stream">The destination glyph.</param>
    /// <param name="value">The raw field value.</param>
    private static void WriteWord(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[WordSize];
        U16(bytes, 0, value);
        stream.Write(bytes);
    }

    /// <summary>Stores one self-authored font point.</summary>
    /// <param name="X">The design-unit x coordinate.</param>
    /// <param name="Y">The design-unit y coordinate.</param>
    /// <param name="OnCurve">Whether the point is on the curve.</param>
    internal readonly record struct FontPoint(int X, int Y, bool OnCurve);

    /// <summary>Groups independently controlled naming and curve payloads.</summary>
    /// <param name="Identity">The optional unique native font-cache suffix.</param>
    /// <param name="Points">The optional glyph-two raw points.</param>
    /// <param name="Ends">The optional glyph-two contour endpoints.</param>
    /// <param name="PolygonPoints">The optional glyph-one raw stress points.</param>
    /// <param name="NarrowPolygonBounds">Whether to retain deliberately inconsistent zero bounds.</param>
    internal sealed record CurveFixture(string Identity, FontPoint[]? Points, ushort[]? Ends, FontPoint[]? PolygonPoints = null, bool NarrowPolygonBounds = false);
}
