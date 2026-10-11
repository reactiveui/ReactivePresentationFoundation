// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Writes the marker segments that precede a baseline JPEG scan.</summary>
internal static class JpegHeaders
{
    /// <summary>The marker prefix byte.</summary>
    internal const byte Prefix = 0xFF;

    /// <summary>The end-of-image marker code.</summary>
    internal const byte EndOfImage = 0xD9;

    /// <summary>The number of coefficients in a block.</summary>
    internal const int BlockArea = 64;

    /// <summary>The number of color components.</summary>
    private const int Components = 3;

    /// <summary>The start-of-image marker code.</summary>
    private const byte StartOfImage = 0xD8;

    /// <summary>The JFIF application marker code.</summary>
    private const byte Application0 = 0xE0;

    /// <summary>The quantization table marker code.</summary>
    private const byte DefineQuantization = 0xDB;

    /// <summary>The baseline frame marker code.</summary>
    private const byte BaselineFrame = 0xC0;

    /// <summary>The Huffman table marker code.</summary>
    private const byte DefineHuffman = 0xC4;

    /// <summary>The start-of-scan marker code.</summary>
    private const byte StartOfScan = 0xDA;

    /// <summary>The sample precision in bits.</summary>
    private const byte Precision = 8;

    /// <summary>The 1x1 sampling factor byte.</summary>
    private const byte NoSubsampling = 0x11;

    /// <summary>The JFIF version major and minor numbers.</summary>
    private const byte JfifVersion = 1;

    /// <summary>The JFIF density unit meaning dots per inch.</summary>
    private const byte DotsPerInch = 1;

    /// <summary>The Huffman class bit shift.</summary>
    private const int ClassShift = 4;

    /// <summary>The size in bytes of the length field.</summary>
    private const int LengthFieldSize = 2;

    /// <summary>The Huffman table class for AC coefficients.</summary>
    private const byte AcClass = 0x10;

    /// <summary>The chrominance table identifier.</summary>
    private const byte ChrominanceId = 1;

    /// <summary>Writes every segment up to and including the scan header.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="luma">The luminance quantization.</param>
    /// <param name="chroma">The chrominance quantization.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    internal static void Write(Stream output, int width, int height, int[] luma, int[] chroma, double dpiX, double dpiY)
    {
        output.WriteByte(Prefix);
        output.WriteByte(StartOfImage);
        WriteSegment(output, Application0, CreateJfif(dpiX, dpiY));
        WriteSegment(output, DefineQuantization, CreateQuantization(0, luma));
        WriteSegment(output, DefineQuantization, CreateQuantization(ChrominanceId, chroma));
        WriteSegment(output, BaselineFrame, CreateFrame(width, height));
        WriteSegment(output, DefineHuffman, CreateHuffman(0, JpegTables.LuminanceDc));
        WriteSegment(output, DefineHuffman, CreateHuffman(AcClass, JpegTables.LuminanceAc));
        WriteSegment(output, DefineHuffman, CreateHuffman(ChrominanceId, JpegTables.ChrominanceDc));
        WriteSegment(output, DefineHuffman, CreateHuffman(AcClass | ChrominanceId, JpegTables.ChrominanceAc));
        WriteSegment(output, StartOfScan, CreateScan());
    }

    /// <summary>Writes a marker and its length-prefixed payload.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="marker">The marker code.</param>
    /// <param name="payload">The payload.</param>
    private static void WriteSegment(Stream output, byte marker, List<byte> payload)
    {
        output.WriteByte(Prefix);
        output.WriteByte(marker);
        Span<byte> length = stackalloc byte[LengthFieldSize];
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)(payload.Count + LengthFieldSize));
        output.Write(length);
        foreach (var value in payload)
        {
            output.WriteByte(value);
        }
    }

    /// <summary>Appends a big-endian sixteen bit value.</summary>
    /// <param name="payload">The payload.</param>
    /// <param name="value">The value.</param>
    private static void AddUInt16(List<byte> payload, int value)
    {
        payload.Add((byte)(value >> 8));
        payload.Add((byte)value);
    }

    /// <summary>Creates the JFIF application segment.</summary>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The segment payload.</returns>
    private static List<byte> CreateJfif(double dpiX, double dpiY)
    {
        List<byte> payload = [.. "JFIF"u8, 0, JfifVersion, JfifVersion, DotsPerInch];
        AddUInt16(payload, (int)Math.Clamp(Math.Round(dpiX), 1, ushort.MaxValue));
        AddUInt16(payload, (int)Math.Clamp(Math.Round(dpiY), 1, ushort.MaxValue));
        payload.Add(0);
        payload.Add(0);
        return payload;
    }

    /// <summary>Creates a quantization table segment in zigzag order.</summary>
    /// <param name="id">The table identifier.</param>
    /// <param name="table">The natural-order table.</param>
    /// <returns>The segment payload.</returns>
    private static List<byte> CreateQuantization(byte id, int[] table)
    {
        List<byte> payload = [id];
        for (var i = 0; i < BlockArea; i++)
        {
            payload.Add((byte)table[JpegTables.ZigZag[i]]);
        }

        return payload;
    }

    /// <summary>Creates the baseline frame header.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The segment payload.</returns>
    private static List<byte> CreateFrame(int width, int height)
    {
        List<byte> payload = [Precision];
        AddUInt16(payload, height);
        AddUInt16(payload, width);
        payload.Add(Components);
        for (var c = 0; c < Components; c++)
        {
            payload.Add((byte)(c + 1));
            payload.Add(NoSubsampling);
            payload.Add(c == 0 ? (byte)0 : ChrominanceId);
        }

        return payload;
    }

    /// <summary>Creates a Huffman table segment.</summary>
    /// <param name="classAndId">The table class in the high nibble and identifier in the low nibble.</param>
    /// <param name="table">The table.</param>
    /// <returns>The segment payload.</returns>
    private static List<byte> CreateHuffman(int classAndId, JpegHuffmanTable table)
    {
        List<byte> payload = [(byte)classAndId];
        payload.AddRange(table.Counts);
        payload.AddRange(table.Symbols);
        return payload;
    }

    /// <summary>Creates the start-of-scan header covering all three components.</summary>
    /// <returns>The segment payload.</returns>
    private static List<byte> CreateScan()
    {
        List<byte> payload = [Components];
        for (var c = 0; c < Components; c++)
        {
            var table = c == 0 ? 0 : ChrominanceId;
            payload.Add((byte)(c + 1));
            payload.Add((byte)((table << ClassShift) | table));
        }

        payload.Add(0);
        payload.Add(BlockArea - 1);
        payload.Add(0);
        return payload;
    }
}
